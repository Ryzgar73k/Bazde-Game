using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// JSON tabanlı kalıcı ilerleme ve ayar yöneticisi.
/// MainMenu açılmadan doğrudan bir Level sahnesi başlatılsa bile
/// [RuntimeInitializeOnLoadMethod] ile kendini otomatik olarak kurar.
/// </summary>
public static class SaveManager
{
    public const int CurrentSaveVersion = 1;
    public const string SaveFileName = "bazde_save.json";
    private const string PlayerPrefsBackupKey = "Bazde_Save_Json_Backup";
    private const string LegacyBestTimePrefix = "BestTime_Level";

    private static BazdeSaveData data;
    private static bool loaded;
    private static bool loggedWriteFailure;

    public static event Action OnProgressChanged;
    public static event Action OnSettingsChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        EnsureLoaded();
        ApplySettings();
    }

    public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    public static BazdeSaveData Data
    {
        get
        {
            EnsureLoaded();
            return data;
        }
    }

    public static GameSettingsData Settings
    {
        get
        {
            EnsureLoaded();
            return data.settings;
        }
    }

    public static int HighestUnlockedLevel
    {
        get
        {
            EnsureLoaded();
            return Mathf.Clamp(data.highestUnlockedLevel, 1, LevelCatalog.LevelCount);
        }
    }

    public static int CompletedLevelCount
    {
        get
        {
            EnsureLoaded();
            int count = 0;
            for (int i = 0; i < LevelCatalog.LevelCount; i++)
                if (data.levels[i].completed) count++;
            return count;
        }
    }

    public static int TotalSunsCollected
    {
        get
        {
            EnsureLoaded();
            int total = 0;
            for (int i = 0; i < LevelCatalog.LevelCount; i++)
                total += Mathf.Max(0, data.levels[i].bestSunsCollected);
            return total;
        }
    }

    /// <summary>En az bir kez tamamlanmış bölümlerin bilinen toplanabilir toplamı.</summary>
    public static int TotalSunsAvailable
    {
        get
        {
            EnsureLoaded();
            int total = 0;
            for (int i = 0; i < LevelCatalog.LevelCount; i++)
                total += Mathf.Max(0, data.levels[i].totalSunsInLevel);
            return total;
        }
    }

    public static int OverallScore
    {
        get
        {
            EnsureLoaded();
            int total = 0;
            for (int i = 0; i < LevelCatalog.LevelCount; i++)
                total += Mathf.Max(0, data.levels[i].bestScore);
            return total;
        }
    }

    public static bool HasCompletedAllLevels => CompletedLevelCount >= LevelCatalog.LevelCount;

    /// <summary>
    /// Genel (overall) sıralama ölçütü: tüm bölümler tamamlandıysa her bölümün
    /// eksik güneş cezası uygulanmış en iyi sürelerinin toplamı (saniye).
    /// Tüm bölümler bitmediyse -1 döner (genel sıralamaya girilmez).
    /// Daha düşük değer daha iyi sıralamadır.
    /// </summary>
    public static float OverallTimeSeconds
    {
        get
        {
            EnsureLoaded();
            if (!HasCompletedAllLevels) return -1f;

            float total = 0f;
            for (int i = 0; i < LevelCatalog.LevelCount; i++)
            {
                LevelSaveData level = data.levels[i];
                if (level == null) return -1f;
                float t = level.HasBestEffectiveTime
                    ? level.bestEffectiveTimeSeconds
                    : (level.HasBestTime ? level.bestTimeSeconds : -1f);
                if (t <= 0f) return -1f;
                total += t;
            }
            return total;
        }
    }

    public static bool IsLevelUnlocked(int levelIndex)
    {
        EnsureLoaded();
        if (levelIndex < 1 || levelIndex > LevelCatalog.LevelCount) return false;
        return data.levels[levelIndex - 1].unlocked || levelIndex == 1;
    }

    public static LevelSaveData GetLevel(int levelIndex)
    {
        EnsureLoaded();
        return GetLevelInternal(levelIndex);
    }

    /// <summary>"DEVAM ET" için açık en son bölüm.</summary>
    public static int GetContinueLevel()
    {
        return HighestUnlockedLevel;
    }

    /// <summary>
    /// Bölüm tamamlandığında kaydı günceller, sonraki bölümü açar ve
    /// VictoryUI'nin "yeni rekor" göstermesi için özet döndürür.
    /// </summary>
    public static LevelCompletionResult CompleteLevel(
        int levelIndex,
        float timeSeconds,
        int sunsCollected,
        int totalSunsInLevel,
        int deaths)
    {
        EnsureLoaded();

        var result = new LevelCompletionResult
        {
            valid = false,
            levelIndex = levelIndex,
            previousBestTime = -1f,
            bestTime = -1f
        };

        if (levelIndex < 1 || levelIndex > LevelCatalog.LevelCount)
            return result;

        LevelSaveData level = GetLevelInternal(levelIndex);
        result.valid = true;
        result.firstCompletion = !level.completed;
        result.previousBestTime = level.bestTimeSeconds;

        if (timeSeconds > 0f && (!level.HasBestTime || timeSeconds < level.bestTimeSeconds - 0.0001f))
        {
            level.bestTimeSeconds = timeSeconds;
            result.newBestTime = true;
        }

        level.completed = true;
        level.unlocked = true;

        int safeTotal = Mathf.Max(0, totalSunsInLevel);
        int safeSuns = Mathf.Clamp(sunsCollected, 0, safeTotal > 0 ? safeTotal : Mathf.Max(0, sunsCollected));

        if (safeTotal > 0)
            level.totalSunsInLevel = Mathf.Max(level.totalSunsInLevel, safeTotal);
        level.bestSunsCollected = Mathf.Max(level.bestSunsCollected, safeSuns);

        // Eksik güneş cezası: her eksik güneş süreye +10 sn ekler.
        float effectiveTime = ScoreCalculator.GetEffectiveTime(timeSeconds, safeSuns, level.totalSunsInLevel);
        result.effectiveTime = effectiveTime;
        if (effectiveTime > 0f && (!level.HasBestEffectiveTime || effectiveTime < level.bestEffectiveTimeSeconds - 0.0001f))
            level.bestEffectiveTimeSeconds = effectiveTime;
        result.bestEffectiveTime = level.bestEffectiveTimeSeconds;

        int score = ComputeLevelScore(timeSeconds, safeSuns, level.totalSunsInLevel, deaths);
        result.score = score;
        result.newBestScore = score > level.bestScore;
        level.bestScore = Mathf.Max(level.bestScore, score);
        result.bestScore = level.bestScore;
        result.bestTime = level.bestTimeSeconds;

        data.highestUnlockedLevel = Mathf.Max(data.highestUnlockedLevel, levelIndex);

        if (levelIndex < LevelCatalog.LevelCount)
        {
            LevelSaveData next = GetLevelInternal(levelIndex + 1);
            next.unlocked = true;
            data.highestUnlockedLevel = Mathf.Max(data.highestUnlockedLevel, levelIndex + 1);
        }

        Sanitize();
        Save();
        OnProgressChanged?.Invoke();
        return result;
    }

    /// <summary>Tamamlanma + hız + normalize güneş + tam güneş/hatasız bonusu - ölüm cezası.</summary>
    public static int ComputeLevelScore(float timeSeconds, int sunsCollected, int totalSunsInLevel, int deaths)
    {
        return ScoreCalculator.Calculate(timeSeconds, sunsCollected, totalSunsInLevel, deaths).totalScore;
    }

    /// <summary>İlerlemeyi sıfırlar, kullanıcı ayarlarını korur.</summary>
    public static void ResetProgress()
    {
        EnsureLoaded();
        GameSettingsData preservedSettings = data.settings ?? new GameSettingsData();
        int preservedCharacter = data.selectedCharacterId;

        data = CreateDefaultData();
        data.settings = preservedSettings;
        data.selectedCharacterId = preservedCharacter;
        TrailRun.ResetAwards();

        for (int i = 1; i <= LevelCatalog.LevelCount; i++)
            PlayerPrefs.DeleteKey(LegacyBestTimePrefix + i);
        PlayerPrefs.Save();

        Sanitize();
        Save();
        OnProgressChanged?.Invoke();
    }

    public static void Save()
    {
        EnsureLoaded();
        Sanitize();

        string json = JsonUtility.ToJson(data, true);

        try
        {
            string directory = Path.GetDirectoryName(SavePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(SavePath, json);
        }
        catch (Exception exception)
        {
            if (!loggedWriteFailure)
            {
                loggedWriteFailure = true;
                Debug.LogWarning("[SaveManager] JSON kayıt yazılamadı, PlayerPrefs yedeği kullanılacak: " + exception.Message);
            }
        }

        // WebGL ve dosya sistemi kısıtlarında güvenli yedek.
        try
        {
            PlayerPrefs.SetString(PlayerPrefsBackupKey, JsonUtility.ToJson(data, false));
            PlayerPrefs.Save();
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[SaveManager] PlayerPrefs yedeği yazılamadı: " + exception.Message);
        }
    }

    // ---------------------------------------------------------------- Ayarlar

    public static void SetMasterVolume(float value, bool saveNow = true)
    {
        EnsureLoaded();
        data.settings.masterVolume = Mathf.Clamp01(value);
        ApplySettingsAndMaybeSave(saveNow);
    }

    public static void SetSfxVolume(float value, bool saveNow = true)
    {
        EnsureLoaded();
        data.settings.sfxVolume = Mathf.Clamp01(value);
        ApplySettingsAndMaybeSave(saveNow);
    }

    public static void SetMusicVolume(float value, bool saveNow = true)
    {
        EnsureLoaded();
        data.settings.musicVolume = Mathf.Clamp01(value);
        ApplySettingsAndMaybeSave(saveNow);
    }

    public static void SetMuted(bool muted, bool saveNow = true)
    {
        EnsureLoaded();
        data.settings.isMuted = muted;
        ApplySettingsAndMaybeSave(saveNow);
    }

    public static void SetCameraSensitivity(float value, bool saveNow = true)
    {
        EnsureLoaded();
        data.settings.cameraSensitivity = Mathf.Clamp(value, 0.4f, 2f);
        ApplySettingsAndMaybeSave(saveNow);
    }

    public static void SetSelectedCharacter(int characterId, bool saveNow = true)
    {
        EnsureLoaded();
        data.selectedCharacterId = characterId == 1 ? 1 : 0;
        if (saveNow) Save();
    }

    /// <summary>Kayıtlı ayarları canlı sistemlere uygular (ses, hassasiyet).</summary>
    public static void ApplySettings()
    {
        EnsureLoaded();

        GameSettingsData settings = data.settings;
        float effectiveMaster = settings.isMuted ? 0f : Mathf.Clamp01(settings.masterVolume);
        AudioListener.volume = effectiveMaster;

        // Prosedürel SFX sistemi GameFeelSettings üzerinden okur.
        GameFeelSettings.SfxVolume = settings.isMuted ? 0f : Mathf.Clamp01(settings.sfxVolume);
        PlayerInputState.LookSensitivity = Mathf.Clamp(settings.cameraSensitivity, 0.4f, 2f);
    }

    private static void ApplySettingsAndMaybeSave(bool saveNow)
    {
        ApplySettings();
        if (saveNow) Save();
        OnSettingsChanged?.Invoke();
    }

    // ---------------------------------------------------------------- Yükleme

    private static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;

        BazdeSaveData loadedData = null;

        try
        {
            if (File.Exists(SavePath))
            {
                string json = File.ReadAllText(SavePath);
                if (!string.IsNullOrWhiteSpace(json))
                    loadedData = JsonUtility.FromJson<BazdeSaveData>(json);
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[SaveManager] Kayıt dosyası okunamadı, yedek deneniyor: " + exception.Message);
        }

        if (loadedData == null)
        {
            try
            {
                string backup = PlayerPrefs.GetString(PlayerPrefsBackupKey, string.Empty);
                if (!string.IsNullOrWhiteSpace(backup))
                    loadedData = JsonUtility.FromJson<BazdeSaveData>(backup);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[SaveManager] PlayerPrefs yedeği okunamadı: " + exception.Message);
            }
        }

        data = loadedData ?? CreateDefaultData();
        Sanitize();
        MigrateLegacyBestTimes();
        Sanitize();
    }

    private static BazdeSaveData CreateDefaultData()
    {
        var fresh = new BazdeSaveData
        {
            version = CurrentSaveVersion,
            highestUnlockedLevel = 1,
            levels = new List<LevelSaveData>(LevelCatalog.LevelCount),
            settings = new GameSettingsData()
        };

        for (int i = 1; i <= LevelCatalog.LevelCount; i++)
        {
            fresh.levels.Add(new LevelSaveData
            {
                levelIndex = i,
                unlocked = i == 1,
                completed = false,
                bestTimeSeconds = -1f,
                bestEffectiveTimeSeconds = -1f,
                bestSunsCollected = 0,
                totalSunsInLevel = 0,
                bestScore = 0
            });
        }

        return fresh;
    }

    /// <summary>Eski VictoryUI PlayerPrefs en iyi sürelerini yeni JSON kaydına taşır.</summary>
    private static void MigrateLegacyBestTimes()
    {
        for (int i = 1; i <= LevelCatalog.LevelCount; i++)
        {
            float legacyBest = PlayerPrefs.GetFloat(LegacyBestTimePrefix + i, 0f);
            if (legacyBest <= 0f) continue;

            LevelSaveData level = GetLevelInternal(i);
            if (level.HasBestTime) continue;

            level.bestTimeSeconds = legacyBest;
            level.bestEffectiveTimeSeconds = legacyBest;
            level.completed = true;
            level.unlocked = true;

            if (i < LevelCatalog.LevelCount)
                GetLevelInternal(i + 1).unlocked = true;

            data.highestUnlockedLevel = Mathf.Max(data.highestUnlockedLevel, Mathf.Min(i + 1, LevelCatalog.LevelCount));
        }
    }

    private static void Sanitize()
    {
        if (data == null)
            data = CreateDefaultData();

        if (data.levels == null)
            data.levels = new List<LevelSaveData>();

        while (data.levels.Count < LevelCatalog.LevelCount)
        {
            data.levels.Add(new LevelSaveData
            {
                levelIndex = data.levels.Count + 1,
                unlocked = data.levels.Count == 0,
                bestTimeSeconds = -1f,
                bestEffectiveTimeSeconds = -1f
            });
        }

        if (data.levels.Count > LevelCatalog.LevelCount)
            data.levels.RemoveRange(LevelCatalog.LevelCount, data.levels.Count - LevelCatalog.LevelCount);

        if (data.settings == null)
            data.settings = new GameSettingsData();

        data.settings.masterVolume = Mathf.Clamp01(data.settings.masterVolume);
        data.settings.sfxVolume = Mathf.Clamp01(data.settings.sfxVolume);
        data.settings.musicVolume = Mathf.Clamp01(data.settings.musicVolume);
        data.settings.cameraSensitivity = Mathf.Clamp(data.settings.cameraSensitivity, 0.4f, 2f);
        data.highestUnlockedLevel = Mathf.Clamp(data.highestUnlockedLevel, 1, LevelCatalog.LevelCount);
        data.selectedCharacterId = data.selectedCharacterId == 1 ? 1 : 0;
        data.version = CurrentSaveVersion;

        for (int i = 0; i < LevelCatalog.LevelCount; i++)
        {
            LevelSaveData level = data.levels[i];
            if (level == null)
            {
                level = new LevelSaveData();
                data.levels[i] = level;
            }

            level.levelIndex = i + 1;
            level.bestSunsCollected = Mathf.Max(0, level.bestSunsCollected);
            level.totalSunsInLevel = Mathf.Max(0, level.totalSunsInLevel);
            level.bestScore = Mathf.Max(0, level.bestScore);

            if (float.IsNaN(level.bestTimeSeconds) || float.IsInfinity(level.bestTimeSeconds))
                level.bestTimeSeconds = -1f;

            if (float.IsNaN(level.bestEffectiveTimeSeconds) || float.IsInfinity(level.bestEffectiveTimeSeconds))
                level.bestEffectiveTimeSeconds = -1f;

            // Eski kayıtlarda cezalı süre yoksa en iyi süre + eksik güneş cezasından türet.
            if (level.completed && level.bestEffectiveTimeSeconds <= 0f && level.HasBestTime)
            {
                float migrated = ScoreCalculator.GetEffectiveTime(
                    level.bestTimeSeconds, level.bestSunsCollected, level.totalSunsInLevel);
                level.bestEffectiveTimeSeconds = migrated > 0f ? migrated : level.bestTimeSeconds;
            }

            bool unlocked = i == 0
                || level.unlocked
                || level.completed
                || i < data.highestUnlockedLevel
                || data.levels[i - 1].completed;

            level.unlocked = unlocked;
            if (unlocked)
                data.highestUnlockedLevel = Mathf.Max(data.highestUnlockedLevel, i + 1);
        }

        data.levels[0].unlocked = true;
    }

    private static LevelSaveData GetLevelInternal(int levelIndex)
    {
        int index = Mathf.Clamp(levelIndex, 1, LevelCatalog.LevelCount) - 1;
        while (data.levels.Count <= index)
            data.levels.Add(new LevelSaveData { levelIndex = data.levels.Count + 1, bestTimeSeconds = -1f });
        return data.levels[index];
    }
}
