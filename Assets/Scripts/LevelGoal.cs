using System.Collections;
using UnityEngine;

/// <summary>
/// Seviye bitiş çizgisi, bayrağı veya kapısına eklenen bileşen.
/// Oyuncu hedefe ulaştığında süreyi durdurur, oyuncuyu durdurur ve VictoryUI ekranını açar.
/// </summary>
[RequireComponent(typeof(Collider))]
public class LevelGoal : MonoBehaviour
{
    public string playerTag = "Player";
    public bool stopPlayerOnFinish = true;
    public float uiDelay = 0.5f;

    [Header("Görsel ve Ses Efektleri")]
    public AudioClip victorySound;
    [Range(0f, 1f)]
    public float victorySoundVolume = 0.9f;
    public GameObject victoryVFX;
    public Transform vfxSpawnPoint;

    [Header("Sonraki Seviye Bilgileri")]
    public string nextSceneName = "";
    public string mainMenuSceneName = LevelCatalog.MainMenuSceneName;

    public bool IsFinished { get; private set; }
    public float LevelElapsedTime { get; private set; }

    private bool timerRunning = true;
    private bool isTutorialScene;
    private Collider goalCollider;

    void Awake()
    {
        goalCollider = GetComponent<Collider>();
        if (goalCollider != null)
            goalCollider.isTrigger = true;

        // Eski sahnelerde menü hedefi Level1 olarak serialize edilmişti; runtime'da düzelt.
        if (string.IsNullOrEmpty(mainMenuSceneName) || LevelCatalog.IsGameplayScene(mainMenuSceneName))
            mainMenuSceneName = LevelCatalog.MainMenuSceneName;
    }

    void Start()
    {
        isTutorialScene = LevelCatalog.IsTutorialScene(gameObject.scene.name);
        LevelElapsedTime = 0f;
        timerRunning = !isTutorialScene;
        if(!isTutorialScene) gameObject.AddComponent<TrailRun>();
        IsFinished = false;
    }

    void Update()
    {
        if (timerRunning)
            LevelElapsedTime += Time.deltaTime;
    }

    void OnTriggerEnter(Collider other)
    {
        if (IsFinished) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null && other.CompareTag(playerTag))
            player = Object.FindAnyObjectByType<PlayerController>();

        if (player != null)
            CompleteLevel(player);
    }

    public void CompleteLevel(PlayerController player)
    {
        if (IsFinished) return;
        IsFinished = true;
        timerRunning = false;

        if (stopPlayerOnFinish && player != null)
        {
            player.canControl = false;
            player.ResetVelocity();
        }

        bool isGrandFinale = LevelCatalog.TryParseLevelNumber(gameObject.scene.name, out int activeLevel)
            && activeLevel == LevelCatalog.LevelCount;

        var victoryFlags = Object.FindObjectsByType<HoistableFlag>();
        Transform summitFlagTransform = null;
        float closestDistSq = float.MaxValue;
        for (int i = 0; i < victoryFlags.Length; i++)
        {
            var flag = victoryFlags[i];
            if (flag == null) continue;
            if (flag.triggerOnVictory || flag.wavingFlag != null)
                flag.Raise();

            if (flag.wavingFlag != null)
            {
                if (flag.gameObject.name == "KurdistanSummitFlag")
                {
                    summitFlagTransform = flag.transform;
                }
                else if (summitFlagTransform == null)
                {
                    float dSq = (flag.transform.position - transform.position).sqrMagnitude;
                    if (dSq < closestDistSq)
                    {
                        closestDistSq = dSq;
                        summitFlagTransform = flag.transform;
                    }
                }
            }
        }

        if (summitFlagTransform == null)
        {
            var wavingFlags = Object.FindObjectsByType<WavingFlagMesh>();
            for (int i = 0; i < wavingFlags.Length; i++)
            {
                var wf = wavingFlags[i];
                if (wf == null) continue;
                float dSq = (wf.transform.position - transform.position).sqrMagnitude;
                if (dSq < closestDistSq)
                {
                    closestDistSq = dSq;
                    summitFlagTransform = wf.transform;
                }
            }
        }

        var mobileControls = Object.FindAnyObjectByType<MobileControlsUI>();
        if (mobileControls != null)
            mobileControls.gameObject.SetActive(false);

        if (isGrandFinale)
        {
            var hud = LevelHUD.Instance != null ? LevelHUD.Instance : Object.FindAnyObjectByType<LevelHUD>();
            if (hud != null)
                hud.SetHudVisible(false);
        }

        if (summitFlagTransform != null)
        {
            var cam = Object.FindAnyObjectByType<ThirdPersonCamera>();
            if (cam != null)
                cam.StartVictoryFlagShowcase(summitFlagTransform, isGrandFinale);
        }

        GameAudioManager.SetMusicDuck(true);
        if (victorySound != null)
            GameAudioManager.PlaySfxClip(victorySound, victorySoundVolume, 0f);
        else
            GameAudioManager.PlaySfx(isGrandFinale ? SoundId.FinaleVictory : SoundId.LevelVictory, 1f);

        if (victoryVFX != null)
        {
            Vector3 spawnPos = vfxSpawnPoint != null ? vfxSpawnPoint.position : transform.position;
            Quaternion spawnRot = vfxSpawnPoint != null ? vfxSpawnPoint.rotation : Quaternion.identity;
            Instantiate(victoryVFX, spawnPos, spawnRot);
        }

        StartCoroutine(ShowVictoryUIRoutine(SaveProgress(), isGrandFinale));
    }

    /// <summary>
    /// Bölüm sonucunu kalıcı kayda yazar; VictoryUI'ye gösterilecek özeti döndürür.
    /// Sahne adı "LevelN" değilse kayıt atlanır, oyun yine de tamamlanmış sayılır.
    /// </summary>
    private LevelCompletionResult SaveProgress()
    {
        if (!LevelCatalog.TryParseLevelNumber(gameObject.scene.name, out int levelIndex))
            return default;

        var hud = LevelHUD.Instance;
        if (hud == null) hud = Object.FindAnyObjectByType<LevelHUD>();
        int sunsCollected = hud != null ? hud.CollectedSuns : 0;
        int totalSuns = hud != null ? hud.TotalSuns : 0;
        int deaths = hud != null ? hud.DeathCount : 0;
        if (RespawnManager.Instance != null)
            deaths = Mathf.Max(deaths, RespawnManager.Instance.DeathCount);

        var completion = SaveManager.CompleteLevel(levelIndex, LevelElapsedTime, sunsCollected, totalSuns, deaths);
        if(completion.valid && TryGetComponent<TrailRun>(out var run)) run.Finish(sunsCollected,totalSuns,deaths,completion.newBestTime);
        if (completion.valid)
        {
            // Bölüm liderlik tablosuna eksik güneş cezası uygulanmış süre gönderilir.
            // Genel (overall) süre yalnızca tüm bölümler bittiğinde gönderilir.
            float overallTime = SaveManager.OverallTimeSeconds;
            int overallTimeMs = overallTime > 0f ? Mathf.RoundToInt(overallTime * 1000f) : 0;

            LeaderboardService.SubmitLevelResult(
                levelIndex,
                completion.bestEffectiveTime > 0f ? completion.bestEffectiveTime : completion.effectiveTime,
                completion.score,
                overallTimeMs,
                sunsCollected,
                totalSuns,
                deaths);
        }
        return completion;
    }

    private IEnumerator ShowVictoryUIRoutine(LevelCompletionResult completion, bool isGrandFinale)
    {
        float waitDuration = isGrandFinale ? 3.5f : Mathf.Max(uiDelay, 1.4f);
        if (waitDuration > 0f)
            yield return new WaitForSecondsRealtime(waitDuration);

        VictoryUI ui = VictoryUI.Instance;
        if (ui == null)
        {
            var uiGO = new GameObject("VictoryUI");
            ui = uiGO.AddComponent<VictoryUI>();
        }

        ui.ShowVictory(LevelElapsedTime, nextSceneName, mainMenuSceneName, completion);
    }

    void OnDrawGizmos()
    {
        if (goalCollider == null) goalCollider = GetComponent<Collider>();
        if (goalCollider == null) return;

        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.4f);
        Gizmos.matrix = transform.localToWorldMatrix;

        if (goalCollider is BoxCollider box)
        {
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(box.center, box.size);
        }
        else if (goalCollider is SphereCollider sphere)
        {
            Gizmos.DrawSphere(sphere.center, sphere.radius);
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(sphere.center, sphere.radius);
        }
    }
}
