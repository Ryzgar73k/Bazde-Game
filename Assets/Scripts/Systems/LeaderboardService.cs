using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Cloudflare Worker üzerinden PlayFab liderlik tablosuyla konuşan servis.
///
/// ÖNEMLİ: Bu sınıf kendi kronometresini TUTMAZ. Skor gönderilirken oyunun
/// mevcut süre sistemi olan <see cref="LevelGoal.LevelElapsedTime"/> değeri
/// kullanılır. Böylece HUD'da görünen süre ile gönderilen süre aynı kaynaktan gelir.
///
/// Worker adresi: https://parkour-score-api.usaykk73.workers.dev
///   POST /submit?level=N  (X-EntityToken + {"timeMs":..,"score":..,"overallTimeMs":..})
///     Tüm süreler milisaniyedir; Level_*_Time ve Overall_Time istatistikleri ms tutar.
///   GET  /leaderboard?level=N&mode=time|score|overall  (X-EntityToken)
///     mode=overall -> Overall_Time (tüm bölümler tamamlanınca gönderilen toplam süre, ms)
/// </summary>
public static class LeaderboardService
{
    public const string WorkerUrl = "https://parkour-score-api.usaykk73.workers.dev";

    private const float LoginTimeoutSeconds = 12f;
    private const int MaxEntries = 10;

    // Yerel "en iyi gönderilen süre" takibi: daha yavaş bir süre sunucudaki
    // daha iyi derecenin üzerine yazılmasın ve başarısız gönderim tekrar denensin.
    private const string SubmittedKeyPrefix = "LB_SubmittedMs_";
    private const string PendingKeyPrefix = "LB_PendingMs_";

    /// <summary>Liderlik tablosundaki tek bir oyuncu satırı.</summary>
    public class Entry
    {
        public int rank;
        public string displayName;
        public int timeMs;
        public int score;
        public string entityId;
        public bool isLocalPlayer;
        public bool flaggedLocalPlayer;
    }

    /// <summary>Bir liderlik tablosu sorgusunun sonucu.</summary>
    public class Result
    {
        public bool success;
        public string error;
        public List<Entry> entries = new List<Entry>();

        /// <summary>Oyuncunun kendisi ilk 10'da varsa buradadır, yoksa null.</summary>
        public Entry localPlayer;
    }

    private static readonly Dictionary<int, int> inFlightLevels = new Dictionary<int, int>();
    private static LeaderboardServiceRunner runner;

    // PlayFab /Server/GetLeaderboard istek limitine (API usage limits [400]) takılmamak için
    // tüm tablo çekimleri tek kuyruk üzerinden sırayla ve aralıklı gönderilir.
    private class QueuedFetch
    {
        public string url;
        public bool highPriority;
        public readonly List<Action<Result>> callbacks = new List<Action<Result>>();
    }

    private static readonly List<QueuedFetch> fetchQueue = new List<QueuedFetch>();
    private static QueuedFetch activeFetch;
    private static bool fetchWorkerRunning;
    private const float MinDelayBetweenFetches = 0.45f;
    private const float RateLimitRetryDelay = 2.0f;

    private static LeaderboardServiceRunner Runner
    {
        get
        {
            if (runner != null) return runner;

            var go = new GameObject("LeaderboardService");
            UnityEngine.Object.DontDestroyOnLoad(go);
            runner = go.AddComponent<LeaderboardServiceRunner>();
            return runner;
        }
    }

    /// <summary>Bölüm numarası -> PlayFab tablo adı (Level_01_Time ... Level_12_Time).</summary>
    public static string GetLeaderboardName(int level)
    {
        int safeLevel = Mathf.Clamp(level, 1, LevelCatalog.LevelCount);
        return "Level_" + safeLevel.ToString("00") + "_Time";
    }

    /// <summary>Milisaniyeyi okunabilir mm:ss.SS biçimine çevirir.</summary>
    public static string FormatTime(int timeMs)
    {
        if (timeMs <= 0) return "--:--.--";
        int minutes = timeMs / 60000;
        int seconds = (timeMs % 60000) / 1000;
        int hundredths = (timeMs % 1000) / 10;
        return string.Format("{0:00}:{1:00}.{2:00}", minutes, seconds, hundredths);
    }

    /// <summary>
    /// Bölüm bitince çağrılır. Mevcut süre sisteminden gelen saniye değerini
    /// milisaniyeye çevirip yalnızca gerekliyse Worker'a gönderir.
    /// Aynı bitiş alanı birden fazla tetiklense bile tek istek gider.
    /// </summary>
    public static void SubmitLevelTime(int level, float timeSeconds)
    {
        if (level < 1 || level > LevelCatalog.LevelCount) return;
        if (timeSeconds <= 0f || float.IsNaN(timeSeconds) || float.IsInfinity(timeSeconds)) return;

        LevelSaveData saved = SaveManager.GetLevel(level);
        // Bölüm süresi eksik güneş cezası (+10 sn/güneş) uygulanmış haliyle sıralanır.
        float effective = ScoreCalculator.GetEffectiveTime(
            timeSeconds, saved.bestSunsCollected, saved.totalSunsInLevel);
        if (effective <= 0f) effective = timeSeconds;
        int timeMs = Mathf.RoundToInt(effective * 1000f);
        if (timeMs <= 0) return;

        string submittedKey = SubmittedKeyPrefix + level;
        string pendingKey = PendingKeyPrefix + level;

        // Aday = bu koşu, bekleyen gönderim ve kayıtlı en iyi cezalı sürenin en iyisi.
        int candidate = timeMs;

        int pending = PlayerPrefs.GetInt(pendingKey, 0);
        if (pending > 0) candidate = Mathf.Min(candidate, pending);

        if (saved.HasBestEffectiveTime)
            candidate = Mathf.Min(candidate, Mathf.RoundToInt(saved.bestEffectiveTimeSeconds * 1000f));
        else if (saved.HasBestTime)
            candidate = Mathf.Min(candidate, Mathf.RoundToInt(saved.bestTimeSeconds * 1000f));

        int submitted = PlayerPrefs.GetInt(submittedKey, 0);
        if (submitted > 0 && candidate >= submitted)
            return; // Sunucuda zaten daha iyi (veya eşit) bir derece var.

        if (inFlightLevels.ContainsKey(level))
            return; // Aynı bölüm için istek zaten uçuyor.

        PlayerPrefs.SetInt(pendingKey, candidate);
        PlayerPrefs.Save();

        inFlightLevels[level] = candidate;
        Runner.StartCoroutine(SubmitRoutine(level, candidate));
    }

    public static void SubmitLevelResult(
        int level,
        float effectiveTimeSeconds,
        int score,
        int overallTimeMs,
        int suns,
        int totalSuns,
        int deaths)
    {
        if (level < 1 || level > LevelCatalog.LevelCount) return;
        // effectiveTimeSeconds eksik güneş cezası (+10 sn/güneş) uygulanmış süredir.
        int timeMs = effectiveTimeSeconds > 0f && !float.IsNaN(effectiveTimeSeconds) && !float.IsInfinity(effectiveTimeSeconds)
            ? Mathf.RoundToInt(effectiveTimeSeconds * 1000f)
            : 0;
        if (timeMs <= 0 && score <= 0) return;
        // Genel (overall) süre yalnızca 12 bölümün tamamı bitmişse gönderilir.
        if (overallTimeMs < 0 || !SaveManager.HasCompletedAllLevels) overallTimeMs = 0;
        if (overallTimeMs == 0 && SaveManager.HasCompletedAllLevels)
        {
            float overall = SaveManager.OverallTimeSeconds;
            if (overall > 0f) overallTimeMs = Mathf.RoundToInt(overall * 1000f);
        }

        if (inFlightLevels.ContainsKey(level)) return;
        inFlightLevels[level] = timeMs;
        Runner.StartCoroutine(SubmitFullRoutine(level, timeMs, score, overallTimeMs, suns, totalSuns, deaths));
    }

    public static void FetchOverallLeaderboard(Action<Result> onCompleted, bool highPriority = true)
    {
        EnqueueFetch(WorkerUrl + "/leaderboard?mode=overall&limit=20", onCompleted, highPriority);
    }

    /// <summary>İlk 10 listesini (ve varsa oyuncunun kendi satırını) çeker.</summary>
    public static void FetchLeaderboard(int level, Action<Result> onCompleted, bool highPriority = false)
    {
        if (level < 1 || level > LevelCatalog.LevelCount)
        {
            onCompleted?.Invoke(new Result { success = false, error = Loc.T("Geçersiz bölüm numarası.") });
            return;
        }

        EnqueueFetch(WorkerUrl + "/leaderboard?level=" + level, onCompleted, highPriority);
    }

    /// <summary>
    /// Henüz başlamamış arka plan (düşük öncelikli) kart isteklerini kuyruktan çıkarır.
    /// Panel kapatıldığında veya belirli bir seviyeye girildiğinde gereksiz PlayFab isteğini önler.
    /// </summary>
    public static void CancelPendingBackgroundFetches()
    {
        for (int i = fetchQueue.Count - 1; i >= 0; i--)
        {
            if (!fetchQueue[i].highPriority)
                fetchQueue.RemoveAt(i);
        }
    }

    private static void EnqueueFetch(string url, Action<Result> onCompleted, bool highPriority)
    {
        // Aynı URL zaten işleniyorsa veya kuyruktaysa ikinci HTTP isteği atma; callback'i ekle.
        if (activeFetch != null && activeFetch.url == url)
        {
            if (onCompleted != null) activeFetch.callbacks.Add(onCompleted);
            return;
        }

        for (int i = 0; i < fetchQueue.Count; i++)
        {
            if (fetchQueue[i].url == url)
            {
                if (onCompleted != null) fetchQueue[i].callbacks.Add(onCompleted);
                if (highPriority && !fetchQueue[i].highPriority)
                {
                    QueuedFetch existing = fetchQueue[i];
                    existing.highPriority = true;
                    fetchQueue.RemoveAt(i);
                    fetchQueue.Insert(0, existing);
                }
                return;
            }
        }

        var item = new QueuedFetch { url = url, highPriority = highPriority };
        if (onCompleted != null) item.callbacks.Add(onCompleted);

        if (highPriority)
            fetchQueue.Insert(0, item);
        else
            fetchQueue.Add(item);

        if (!fetchWorkerRunning)
        {
            fetchWorkerRunning = true;
            Runner.StartCoroutine(ProcessFetchQueue());
        }
    }

    private static IEnumerator ProcessFetchQueue()
    {
        while (fetchQueue.Count > 0)
        {
            QueuedFetch item = fetchQueue[0];
            fetchQueue.RemoveAt(0);
            activeFetch = item;

            Result result = null;
            yield return ExecuteFetchOnce(item.url, r => result = r);

            // PlayFab anlık limitine (API usage limits) takıldıysa kısa süre bekleyip 1 kez daha dene.
            if (result != null && !result.success && IsRateLimitError(result.error))
            {
                yield return new WaitForSecondsRealtime(RateLimitRetryDelay);
                yield return ExecuteFetchOnce(item.url, r => result = r);
            }

            activeFetch = null;

            for (int i = 0; i < item.callbacks.Count; i++)
            {
                try { item.callbacks[i]?.Invoke(result); }
                catch (Exception ex) { Debug.LogException(ex); }
            }

            if (fetchQueue.Count > 0)
                yield return new WaitForSecondsRealtime(MinDelayBetweenFetches);
        }

        fetchWorkerRunning = false;
    }

    private static bool IsRateLimitError(string error)
    {
        if (string.IsNullOrEmpty(error)) return false;
        return error.IndexOf("API usage limits", StringComparison.OrdinalIgnoreCase) >= 0
            || error.IndexOf("istek limiti", StringComparison.OrdinalIgnoreCase) >= 0
            || error.IndexOf("HTTP 429", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // ------------------------------------------------------------ İç işleyiş

    /// <summary>
    /// PlayFab girişi hazır değilse sahnede giriş yöneticisi yoksa geçici bir
    /// tane oluşturur ve girişi bekler. PlayFabLoginManager'ın kendi koduna dokunmaz.
    /// </summary>
    private static IEnumerator EnsureLogin()
    {
        if (PlayFabLoginManager.IsLoggedIn && !string.IsNullOrEmpty(PlayFabLoginManager.EntityToken))
            yield break;

        if (UnityEngine.Object.FindAnyObjectByType<PlayFabLoginManager>() == null)
        {
            var go = new GameObject("PlayFabLoginManager (auto)");
            go.AddComponent<PlayFabLoginManager>();
        }

        float waited = 0f;
        while (!PlayFabLoginManager.IsLoggedIn && waited < LoginTimeoutSeconds)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private static IEnumerator SubmitRoutine(int level, int timeMs)
    {
        yield return EnsureLogin();

        bool success = false;

        if (PlayFabLoginManager.IsLoggedIn && !string.IsNullOrEmpty(PlayFabLoginManager.EntityToken))
        {
            string url = WorkerUrl + "/submit?level=" + level;
            string json = "{\"timeMs\":" + timeMs + "}";

            using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("X-EntityToken", PlayFabLoginManager.EntityToken);
                request.timeout = 20;

                yield return request.SendWebRequest();

                success = request.result == UnityWebRequest.Result.Success;
                if (success)
                    Debug.Log($"[Liderlik] Seviye {level} süresi gönderildi: {FormatTime(timeMs)} ({timeMs} ms) -> {request.downloadHandler.text}");
                else
                    Debug.LogWarning($"[Liderlik] Seviye {level} süresi gönderilemedi (HTTP {request.responseCode}): {request.downloadHandler.text}");
            }
        }
        else
        {
            Debug.LogWarning("[Liderlik] PlayFab girişi yapılamadı; skor daha sonra tekrar denenecek.");
        }

        inFlightLevels.Remove(level);

        if (success)
        {
            int submitted = PlayerPrefs.GetInt(SubmittedKeyPrefix + level, 0);
            int best = submitted > 0 ? Mathf.Min(submitted, timeMs) : timeMs;
            PlayerPrefs.SetInt(SubmittedKeyPrefix + level, best);
            PlayerPrefs.DeleteKey(PendingKeyPrefix + level);
        }

        PlayerPrefs.Save();
    }

    private static IEnumerator SubmitFullRoutine(
        int level, int timeMs, int score, int overallTimeMs, int suns, int totalSuns, int deaths)
    {
        yield return EnsureLogin();

        if (PlayFabLoginManager.IsLoggedIn && !string.IsNullOrEmpty(PlayFabLoginManager.EntityToken))
        {
            string url = WorkerUrl + "/submit?level=" + level;
            string json = $"{{\"timeMs\":{timeMs},\"score\":{score},\"overallTimeMs\":{overallTimeMs},\"suns\":{suns},\"totalSuns\":{totalSuns},\"deaths\":{deaths}}}";

            using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("X-EntityToken", PlayFabLoginManager.EntityToken);
                request.timeout = 20;

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    int submitted = PlayerPrefs.GetInt(SubmittedKeyPrefix + level, 0);
                    if (timeMs > 0)
                    {
                        int best = submitted > 0 ? Mathf.Min(submitted, timeMs) : timeMs;
                        PlayerPrefs.SetInt(SubmittedKeyPrefix + level, best);
                    }
                    PlayerPrefs.DeleteKey(PendingKeyPrefix + level);
                    PlayerPrefs.Save();
                }
                else
                {
                    Debug.LogWarning($"[Liderlik] Seviye {level} tam skor gönderilemedi (HTTP {request.responseCode}): {request.downloadHandler.text}");
                }
            }
        }

        inFlightLevels.Remove(level);
    }

    private static IEnumerator ExecuteFetchOnce(string url, Action<Result> onCompleted)
    {
        Result final = new Result();
        yield return EnsureLogin();

        if (!PlayFabLoginManager.IsLoggedIn || string.IsNullOrEmpty(PlayFabLoginManager.EntityToken))
        {
            final.error = Loc.T("PlayFab girişi yapılamadı.");
            onCompleted?.Invoke(final);
            yield break;
        }

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader("X-EntityToken", PlayFabLoginManager.EntityToken);
            request.timeout = 20;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                try { final = ParseLeaderboard(request.downloadHandler.text); }
                catch (Exception ex) { final = new Result { success = false, error = Loc.F("Sunucu yanıtı okunamadı: {0}", ex.Message) }; }
            }
            else
            {
                final.success = false;
                final.error = BuildHttpError(request);
                Debug.LogWarning("[Liderlik] Tablo alınamadı: " + request.downloadHandler.text);
            }
        }

        onCompleted?.Invoke(final);
    }

    private static string BuildHttpError(UnityWebRequest request)
    {
        string detail = null;
        try
        {
            string text = request.downloadHandler != null ? request.downloadHandler.text : null;
            if (!string.IsNullOrEmpty(text))
            {
                JToken root = JToken.Parse(text);
                JToken err = FindInObject(root as JObject, "error", "message");
                if (err != null) detail = err.ToString();
            }
        }
        catch { /* gövde JSON değilse yalnızca HTTP kodu gösterilir */ }

        if (!string.IsNullOrEmpty(detail) && detail.IndexOf("env vars missing", StringComparison.OrdinalIgnoreCase) >= 0)
            return Loc.T("Sunucu yapılandırması eksik: Worker'da PLAYFAB_TITLE_ID / PLAYFAB_SECRET_KEY tanımlı değil.");

        if (!string.IsNullOrEmpty(detail) && detail.IndexOf("API usage limits", StringComparison.OrdinalIgnoreCase) >= 0)
            return Loc.T("Sunucu istek limiti geçici olarak doldu. Birkaç saniye sonra Yenile'ye bas.");

        return string.IsNullOrEmpty(detail)
            ? Loc.F("Bağlantı hatası (HTTP {0})", request.responseCode)
            : Loc.F("Sunucu hatası (HTTP {0}): {1}", request.responseCode, detail);
    }

    /// <summary>
    /// Worker'ın döndürdüğü JSON'u esnek biçimde okur. Örnek gerçek yanıt:
    /// {"Rankings":[{"Entity":{"Id":"...","Type":"title_player_account"},
    ///   "DisplayName":"Runner_9c33ac","Scores":["33540"],"Rank":1}]}
    /// Alan adları büyük/küçük harf farklı olsa da (name/displayName, timeMs/score,
    /// rank/position ...) çalışır.
    /// </summary>
    private static Result ParseLeaderboard(string json)
    {
        var result = new Result();
        JToken root = JToken.Parse(json);

        JToken successToken = FindInObject(root as JObject, "success");
        if (successToken != null && successToken.Type == JTokenType.Boolean && !successToken.Value<bool>())
        {
            JToken message = FindInObject(root as JObject, "message", "error");
            result.error = message != null ? message.ToString() : Loc.T("Bilinmeyen sunucu hatası.");
            return result;
        }

        var entries = new List<Entry>();
        CollectEntries(root, entries, new HashSet<string>());

        entries.Sort((a, b) => a.timeMs.CompareTo(b.timeMs));
        if (entries.Count > MaxEntries)
            entries.RemoveRange(MaxEntries, entries.Count - MaxEntries);

        string localId = PlayFabLoginManager.EntityId;
        string localPlayFabId = PlayFabLoginManager.PlayFabId;
        for (int i = 0; i < entries.Count; i++)
        {
            Entry entry = entries[i];
            if (entry.rank <= 0) entry.rank = i + 1;
            bool matchesId = (!string.IsNullOrEmpty(localId) && entry.entityId == localId)
                || (!string.IsNullOrEmpty(localPlayFabId) && entry.entityId == localPlayFabId);
            if (matchesId || entry.flaggedLocalPlayer) entry.isLocalPlayer = true;
            if (entry.isLocalPlayer && result.localPlayer == null) result.localPlayer = entry;
        }

        result.entries = entries;
        result.success = true;
        return result;
    }

    /// <summary>JSON ağacındaki tüm nesneleri gezer ve skor satırı gibi görünenleri toplar.</summary>
    private static void CollectEntries(JToken token, List<Entry> entries, HashSet<string> seen)
    {
        if (token is JObject obj)
        {
            if (TryReadEntry(obj, out Entry entry))
            {
                string key = entry.displayName + "|" + entry.timeMs + "|" + entry.entityId;
                if (seen.Add(key)) entries.Add(entry);
            }

            foreach (JProperty property in obj.Properties())
                CollectEntries(property.Value, entries, seen);
        }
        else if (token is JArray array)
        {
            foreach (JToken item in array)
                CollectEntries(item, entries, seen);
        }
    }

    private static bool TryReadEntry(JObject obj, out Entry entry)
    {
        entry = null;

        int parsedScore = 0;
        JToken scoreToken = FindInObject(obj, "score");
        if (scoreToken != null && TryGetDouble(scoreToken, out double scoreRaw) && scoreRaw > 0)
            parsedScore = Mathf.RoundToInt((float)scoreRaw);

        JToken timeToken = null;
        string timeField = null;
        string[] timeNames = { "timeMs", "time", "scores", "score", "statValue", "duration", "value" };

        foreach (string name in timeNames)
        {
            JToken token = FindInObject(obj, name);
            if (token is JArray array && array.Count > 0) token = array[0];
            if (token != null && TryGetDouble(token, out double val) && val > 0)
            {
                timeToken = token;
                timeField = name;
                break;
            }
        }

        if (timeToken == null && parsedScore <= 0) return false;
        int timeMs = 0;
        if (timeToken != null && TryGetDouble(timeToken, out double raw))
            timeMs = NormalizeToMs(raw, timeField);
        if (timeMs <= 0 && parsedScore <= 0) return false;

        string displayName = ReadString(obj, "displayName", "playerName", "username", "nickname", "name");
        if (string.IsNullOrEmpty(displayName))
        {
            JToken profileToken = FindInObject(obj, "Profile", "profile");
            if (profileToken is JObject profile)
                displayName = ReadString(profile, "DisplayName", "displayName", "name");
        }
        if (string.IsNullOrEmpty(displayName)) displayName = Loc.T("Oyuncu");

        string entityId = ReadString(obj, "Id", "EntityId", "entityId");
        if (string.IsNullOrEmpty(entityId))
        {
            JToken entityToken = FindInObject(obj, "Entity", "entity");
            if (entityToken is JObject entity)
                entityId = ReadString(entity, "Id", "id");
        }

        int rank = 0;
        JToken rankToken = FindInObject(obj, "rank", "position", "place");
        if (rankToken != null && TryGetDouble(rankToken, out double rankValue))
            rank = Mathf.RoundToInt((float)rankValue);

        bool flaggedLocal = false;
        JToken localToken = FindInObject(obj, "isLocalPlayer");
        if (localToken != null && localToken.Type == JTokenType.Boolean)
            flaggedLocal = localToken.Value<bool>();

        entry = new Entry
        {
            rank = rank,
            displayName = displayName,
            timeMs = timeMs,
            score = parsedScore,
            entityId = entityId,
            flaggedLocalPlayer = flaggedLocal
        };
        return true;
    }

    private static int NormalizeToMs(double raw, string fieldName)
    {
        if (raw <= 0 || double.IsNaN(raw) || double.IsInfinity(raw)) return 0;

        bool fieldSaysMs = fieldName != null && fieldName.IndexOf("ms", StringComparison.OrdinalIgnoreCase) >= 0;
        if (!fieldSaysMs && raw < 600.0)
            raw *= 1000.0; // Saniye olarak gelmiş olabilir (parkur süreleri 10 dakikadan kısa).

        if (raw > int.MaxValue) return 0;
        return Mathf.RoundToInt((float)raw);
    }

    private static bool TryGetDouble(JToken token, out double value)
    {
        value = 0;
        if (token == null) return false;

        if (token.Type == JTokenType.Integer || token.Type == JTokenType.Float)
        {
            value = token.Value<double>();
            return true;
        }

        if (token.Type == JTokenType.String)
            return double.TryParse(token.Value<string>(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out value);

        return false;
    }

    private static string ReadString(JObject obj, params string[] names)
    {
        JToken token = FindInObject(obj, names);
        if (token is JArray array)
            token = array.Count > 0 ? array[0] : null;
        return token != null ? token.ToString() : null;
    }

    /// <summary>Yalnızca nesnenin doğrudan alanlarına bakar (büyük/küçük harf duyarsız).</summary>
    private static JToken FindInObject(JObject obj, params string[] names)
    {
        if (obj == null) return null;

        foreach (JProperty property in obj.Properties())
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (string.Equals(property.Name, names[i], StringComparison.OrdinalIgnoreCase))
                    return property.Value;
            }
        }

        return null;
    }
}

/// <summary>Coroutine çalıştırmak için sahneye bağlı olmayan yardımcı bileşen.</summary>
public class LeaderboardServiceRunner : MonoBehaviour
{
}
