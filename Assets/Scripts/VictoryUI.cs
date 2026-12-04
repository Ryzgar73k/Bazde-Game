using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Seviye tamamlandığında dinamik olarak oluşturulan UGUI Zafer Ekranı (Victory Screen).
/// Geçen süre, toplanabilir özeti (varsa LevelHUD), en iyi süre kaydı ve navigasyon butonları sunar.
/// </summary>
public class VictoryUI : MonoBehaviour
{
    public static VictoryUI Instance { get; private set; }
    public static bool IsAnyVictoryVisible => Instance != null && Instance.isVisible;

    [Header("Tema Renkleri")]
    public Color overlayColor = new Color(0.04f, 0.05f, 0.08f, 0.82f);
    public Color panelColor = new Color(0.12f, 0.14f, 0.22f, 0.98f);
    public Color goldColor = new Color(1f, 0.84f, 0.15f, 1f);
    public Color timerColor = new Color(0.2f, 0.95f, 0.5f, 1f);
    public Color nextButtonColor = new Color(0.15f, 0.75f, 0.35f, 1f);
    public Color restartButtonColor = new Color(0.18f, 0.52f, 0.92f, 1f);
    public Color menuButtonColor = new Color(0.4f, 0.45f, 0.55f, 1f);

    public AudioClip buttonClickSound;

    private GameObject canvasGO;
    private CanvasGroup canvasGroup;
    private RectTransform cardTransform;
    private Text titleText;
    private Text subtitleText;
    private Text timerText;
    private Text recordText;
    private Text nextButtonText;
    private GameObject finaleRibbonGO;

    private string cachedNextScene = "";
    private string cachedMenuScene = LevelCatalog.MainMenuSceneName;
    private bool isVisible = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void ShowVictory(float completionTime, string nextScene = "", string menuScene = LevelCatalog.MainMenuSceneName,
        LevelCompletionResult completion = default)
    {
        if (isVisible) return;
        isVisible = true;

        cachedNextScene = nextScene;
        cachedMenuScene = string.IsNullOrEmpty(menuScene) ? LevelCatalog.MainMenuSceneName : menuScene;

        var mobileControls = Object.FindAnyObjectByType<MobileControlsUI>();
        if (mobileControls != null)
            mobileControls.gameObject.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (canvasGO == null)
            BuildUI();

        string activeSceneName = SceneManager.GetActiveScene().name;
        LevelCatalog.TryParseLevelNumber(activeSceneName, out int activeLevel);
        bool isGrandFinale = activeLevel == LevelCatalog.LevelCount;

        if (finaleRibbonGO != null)
            finaleRibbonGO.SetActive(isGrandFinale);

        if (titleText != null)
        {
            titleText.text = isGrandFinale ? "BÜYÜK ZAFER! NEWROZ PÎROZ BE!" : "TEBRİKLER!";
            // Uzun final başlığı 44 punto ile kutuya sığmıyor.
            titleText.fontSize = isGrandFinale ? 32 : 44;
        }

        if (isGrandFinale)
        {
            if (string.IsNullOrEmpty(cachedNextScene)) cachedNextScene = LevelCatalog.FirstLevelSceneName;
            if (nextButtonText != null) nextButtonText.text = "BAŞA DÖN (SEVİYE 1)";
        }
        else if (activeLevel >= 1 && activeLevel < LevelCatalog.LevelCount)
        {
            int nextLvl = activeLevel + 1;
            if (string.IsNullOrEmpty(cachedNextScene)) cachedNextScene = LevelCatalog.GetSceneName(nextLvl);
            if (nextButtonText != null) nextButtonText.text = $"SONRAKİ SEVİYE (SEVİYE {nextLvl})";
        }
        else
        {
            if (nextButtonText != null) nextButtonText.text = "SONRAKİ SEVİYE";
        }

        if (subtitleText != null)
        {
            var hud = LevelHUD.Instance;
            if (hud == null) hud = Object.FindAnyObjectByType<LevelHUD>();
            int deaths = RespawnManager.Instance != null ? RespawnManager.Instance.DeathCount : (hud != null ? hud.DeathCount : 0);
            string deathSummary = deaths == 0 ? "Hatasız!" : $"Düşüş: {deaths}";
            string prefix = isGrandFinale ? $"TÜM {LevelCatalog.LevelCount} BÖLÜM TAMAMLANDI!" : "SEVİYE TAMAMLANDI";

            if (hud != null && hud.TotalSuns > 0)
            {
                subtitleText.text = $"{prefix}  •  Güneş: {hud.CollectedSuns}/{hud.TotalSuns}  •  {deathSummary}";
            }
            else
            {
                subtitleText.text = $"{prefix}  •  {deathSummary}";
            }
        }

        canvasGO.SetActive(true);

        int minutes = Mathf.FloorToInt(completionTime / 60f);
        float seconds = completionTime % 60f;
        string formattedTime = string.Format("{0:00}:{1:00.00}", minutes, seconds);

        if (timerText != null)
            timerText.text = formattedTime;

        string prefKey = "BestTime_" + activeSceneName;
        bool isNewRecord;
        float bestTime;

        if (completion.valid)
        {
            // Kayıt sistemi en iyi süreyi zaten güncelledi.
            isNewRecord = completion.newBestTime;
            bestTime = completion.bestTime > 0f ? completion.bestTime : completionTime;
        }
        else
        {
            // Level numarası çözülemediyse eski davranışı koru.
            bestTime = PlayerPrefs.GetFloat(prefKey, float.MaxValue);
            isNewRecord = completionTime < bestTime;
            if (isNewRecord)
            {
                bestTime = completionTime;
                PlayerPrefs.SetFloat(prefKey, bestTime);
                PlayerPrefs.Save();
            }
        }

        if (recordText != null)
        {
            if (isNewRecord)
            {
                recordText.text = "★ YENİ REKOR! ★";
                recordText.color = goldColor;
            }
            else
            {
                int bMin = Mathf.FloorToInt(bestTime / 60f);
                float bSec = bestTime % 60f;
                recordText.text = string.Format("En İyi Süre: {0:00}:{1:00.00}", bMin, bSec);
                recordText.color = new Color(0.75f, 0.8f, 0.88f, 1f);
            }
        }

        StartCoroutine(AnimateEntrance());
    }

    private void BuildUI()
    {
        RuntimeUIFactory.EnsureEventSystem();

        Canvas canvas = RuntimeUIFactory.CreateCanvas("VictoryCanvas", transform, 999);
        canvasGO = canvas.gameObject;
        canvasGroup = canvasGO.AddComponent<CanvasGroup>();

        var bg = RuntimeUIFactory.CreateRect("DarkOverlay", canvasGO.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RuntimeUIFactory.CreateImage(bg, overlayColor, false, true);

        cardTransform = RuntimeUIFactory.CreateRect("VictoryCard", canvasGO.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(760, 680), Vector2.zero);
        RuntimeUIFactory.CreateImage(cardTransform, panelColor, true, true);

        // Level 10 Büyük Finali için Kürdistan bayrağı üç renkli üst şerit (Kırmızı-Beyaz-Yeşil)
        var ribbonRT = RuntimeUIFactory.CreateRect("FinaleTricolorRibbon", cardTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(680, 18), new Vector2(0, -16));
        finaleRibbonGO = ribbonRT.gameObject;
        Color[] bandColors = { new Color(0.88f, 0.14f, 0.18f, 1f), Color.white, new Color(0.14f, 0.68f, 0.28f, 1f) };
        for (int b = 0; b < 3; b++)
        {
            var band = RuntimeUIFactory.CreateRect($"Band_{b}", ribbonRT, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(680, 6), new Vector2(0, -3 - b * 6));
            RuntimeUIFactory.CreateImage(band, bandColors[b], false, false);
        }
        finaleRibbonGO.SetActive(false);

        RuntimeUIFactory.CreateLabel("Stars", cardTransform, "★  ★  ★", 40, goldColor, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(600, 50), new Vector2(0, -54));

        titleText = RuntimeUIFactory.CreateLabel("Title", cardTransform, "TEBRİKLER!", 44, goldColor, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(700, 65), new Vector2(0, -112));

        subtitleText = RuntimeUIFactory.CreateLabel("SubTitle", cardTransform, "SEVİYE BAŞARIYLA TAMAMLANDI", 22,
            new Color(0.85f, 0.9f, 0.98f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(680, 40), new Vector2(0, -165));

        var timeBoxRT = RuntimeUIFactory.CreateRect("TimeBox", cardTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(560, 120), new Vector2(0, -255));
        RuntimeUIFactory.CreateImage(timeBoxRT, new Color(0.08f, 0.1f, 0.15f, 0.95f), true, true);

        RuntimeUIFactory.CreateLabel("TimeLabel", timeBoxRT, "TAMAMLANMA SÜRESİ", 18,
            new Color(0.6f, 0.65f, 0.75f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(500, 30), new Vector2(0, -18));

        timerText = RuntimeUIFactory.CreateLabel("TimeValue", timeBoxRT, "00:00.00", 44, timerColor, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(500, 50), new Vector2(0, -6));

        recordText = RuntimeUIFactory.CreateLabel("RecordLabel", timeBoxRT, "En İyi: --:--.--", 18, goldColor, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(500, 25), new Vector2(0, 15));

        float btnStartY = -395f;
        float btnSpacing = 80f;

        var nextBtnRT = CreateActionButton("NextButton", cardTransform, "SONRAKİ SEVİYE", new Vector2(0, btnStartY), nextButtonColor, OnNextLevelClicked);
        nextButtonText = nextBtnRT.GetComponentInChildren<Text>();

        CreateActionButton("RestartButton", cardTransform, "TEKRAR OYNA", new Vector2(0, btnStartY - btnSpacing), restartButtonColor, OnRestartClicked);
        CreateActionButton("MenuButton", cardTransform, "ANA MENÜ", new Vector2(0, btnStartY - btnSpacing * 2f), menuButtonColor, OnMainMenuClicked);
    }

    private RectTransform CreateActionButton(string name, Transform parent, string label, Vector2 pos, Color btnColor, UnityEngine.Events.UnityAction action)
    {
        Button btn = RuntimeUIFactory.CreateButton(
            name, parent, label, new Vector2(0.5f, 1f), new Vector2(480, 68), pos, btnColor,
            () =>
            {
                if (buttonClickSound != null)
                    AudioSource.PlayClipAtPoint(buttonClickSound, Camera.main != null ? Camera.main.transform.position : Vector3.zero);
                action?.Invoke();
            }, 26);

        var text = btn.GetComponentInChildren<Text>();
        if (text != null) text.color = Color.white;
        return btn.GetComponent<RectTransform>();
    }

    private void OnRestartClicked()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnNextLevelClicked()
    {
        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(cachedNextScene) && Application.CanStreamedLevelBeLoaded(cachedNextScene))
        {
            SceneManager.LoadScene(cachedNextScene);
            return;
        }

        // Yedek: mevcut bölümün bir sonrasına git, son bölümdeyse ana menüye dön.
        if (LevelCatalog.TryParseLevelNumber(SceneManager.GetActiveScene().name, out int currentLevel)
            && currentLevel < LevelCatalog.LevelCount)
        {
            SceneManager.LoadScene(LevelCatalog.GetSceneName(currentLevel + 1));
            return;
        }

        LoadMainMenuOrFallback();
    }

    private void OnMainMenuClicked()
    {
        Time.timeScale = 1f;
        LoadMainMenuOrFallback();
    }

    private void LoadMainMenuOrFallback()
    {
        // Eski sahnelerde mainMenuSceneName "Level1" olarak kayıtlı olabilir; asla seviyeye dönme.
        string target = cachedMenuScene;
        if (string.IsNullOrEmpty(target) || LevelCatalog.TryParseLevelNumber(target, out _))
            target = LevelCatalog.MainMenuSceneName;

        if (Application.CanStreamedLevelBeLoaded(target))
        {
            SceneManager.LoadScene(target);
            return;
        }

        if (Application.CanStreamedLevelBeLoaded(LevelCatalog.MainMenuSceneName))
        {
            SceneManager.LoadScene(LevelCatalog.MainMenuSceneName);
            return;
        }

        if (Application.CanStreamedLevelBeLoaded(LevelCatalog.FirstLevelSceneName))
        {
            SceneManager.LoadScene(LevelCatalog.FirstLevelSceneName);
            return;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private IEnumerator AnimateEntrance()
    {
        canvasGroup.alpha = 0f;
        cardTransform.localScale = Vector3.one * 0.75f;

        float duration = 0.35f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);

            canvasGroup.alpha = ease;
            cardTransform.localScale = Vector3.LerpUnclamped(Vector3.one * 0.75f, Vector3.one, ease);

            yield return null;
        }

        canvasGroup.alpha = 1f;
        cardTransform.localScale = Vector3.one;
    }
}
