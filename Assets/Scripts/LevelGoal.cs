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
        LevelElapsedTime = 0f;
        timerRunning = true;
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

        var victoryFlags = Object.FindObjectsByType<HoistableFlag>();
        for (int i = 0; i < victoryFlags.Length; i++)
        {
            if (victoryFlags[i] != null && victoryFlags[i].triggerOnVictory)
                victoryFlags[i].Raise();
        }

        if (victorySound != null)
            AudioSource.PlayClipAtPoint(victorySound, transform.position, victorySoundVolume);

        if (victoryVFX != null)
        {
            Vector3 spawnPos = vfxSpawnPoint != null ? vfxSpawnPoint.position : transform.position;
            Quaternion spawnRot = vfxSpawnPoint != null ? vfxSpawnPoint.rotation : Quaternion.identity;
            Instantiate(victoryVFX, spawnPos, spawnRot);
        }

        StartCoroutine(ShowVictoryUIRoutine(SaveProgress()));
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
        int sunsCollected = hud != null ? hud.CollectedStars + hud.CollectedDiamonds : 0;
        int totalSuns = hud != null ? hud.TotalStars + hud.TotalDiamonds : 0;
        int deaths = hud != null ? hud.DeathCount : 0;
        if (RespawnManager.Instance != null)
            deaths = Mathf.Max(deaths, RespawnManager.Instance.DeathCount);

        return SaveManager.CompleteLevel(levelIndex, LevelElapsedTime, sunsCollected, totalSuns, deaths);
    }

    private IEnumerator ShowVictoryUIRoutine(LevelCompletionResult completion)
    {
        if (uiDelay > 0f)
            yield return new WaitForSeconds(uiDelay);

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
