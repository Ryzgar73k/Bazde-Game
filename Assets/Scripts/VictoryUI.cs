using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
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
    public Color overlayColor = new Color(0.04f, 0.05f, 0.08f, 0.62f);
    public Color panelColor = new Color(0.12f, 0.14f, 0.22f, 0.98f);
    public Color goldColor = new Color(1f, 0.84f, 0.15f, 1f);
    public Color timerColor = new Color(0.2f, 0.95f, 0.5f, 1f);
    public Color nextButtonColor = new Color(0.15f, 0.75f, 0.35f, 1f);
    public Color restartButtonColor = new Color(0.18f, 0.52f, 0.92f, 1f);
    public Color menuButtonColor = new Color(0.4f, 0.45f, 0.55f, 1f);

    public AudioClip buttonClickSound;

    private GameObject canvasGO;
    private CanvasGroup canvasGroup;
    private GameObject darkOverlayGO;
    private RectTransform cardTransform;
    private GameObject scoreBoxGO;
    private GameObject timeBoxGO;
    private Text titleText;
    private Text subtitleText;
    private Text timerText;
    private Text recordText;
    private Text nextButtonText;
    private Button standardNextButton;
    private GameObject finaleRibbonGO;

    private RectTransform safeAreaTransform;
    private GameObject finaleBarGO;
    private RectTransform finaleBarTransform;
    private Text finaleTitleText;
    private Text finaleSummaryText;
    private Button finaleNextButton;
    private GameObject finaleShowButtonGO;
    private Button finaleShowButton;
    private bool currentIsGrandFinale;
    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;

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
        bool isTutorial = LevelCatalog.IsTutorialScene(activeSceneName);
        bool isGrandFinale = activeLevel == LevelCatalog.LevelCount;
        currentIsGrandFinale = isGrandFinale;

        ApplySafeArea();

        if (darkOverlayGO != null) darkOverlayGO.SetActive(!isGrandFinale);
        if (cardTransform != null) cardTransform.gameObject.SetActive(!isGrandFinale);
        if (finaleBarGO != null) finaleBarGO.SetActive(isGrandFinale);
        if (finaleShowButtonGO != null) finaleShowButtonGO.SetActive(false);

        if (finaleRibbonGO != null)
            finaleRibbonGO.SetActive(isGrandFinale);

        if (timeBoxGO != null) timeBoxGO.SetActive(!isTutorial);
        if (scoreBoxGO != null)
        {
            scoreBoxGO.SetActive(true);
            // Eğitimde süre kutusu gizlenince mesaj kutusunu yatayda ortala.
            var scoreBoxRT = scoreBoxGO.GetComponent<RectTransform>();
            if (scoreBoxRT != null && isTutorial)
                scoreBoxRT.anchoredPosition = new Vector2(0f, scoreBoxRT.anchoredPosition.y);
        }

        if (titleText != null)
        {
            titleText.text = isTutorial
                ? Loc.T("EĞİTİM TAMAMLANDI!")
                : (isGrandFinale ? Loc.T("BÜYÜK ZAFER! NEWROZ PÎROZ BE!") : Loc.T("TEBRİKLER!"));
            // Uzun final başlığı 44 punto ile kutuya sığmıyor.
            titleText.fontSize = isGrandFinale ? 32 : 44;
            if(!isGrandFinale && !isTutorial && !string.IsNullOrEmpty(TrailRun.Award)){
                titleText.text=TrailRun.Award;
                titleText.resizeTextForBestFit=true;titleText.resizeTextMinSize=22;titleText.resizeTextMaxSize=42;
                titleText.gameObject.AddComponent<UIPanelPopIn>();
            }
        }

        if (isTutorial)
        {
            if (string.IsNullOrEmpty(cachedNextScene)) cachedNextScene = LevelCatalog.FirstLevelSceneName;
            if (nextButtonText != null) nextButtonText.text = Loc.T("1. SEVİYE'YE BAŞLA");
        }
        else if (isGrandFinale)
        {
            if (string.IsNullOrEmpty(cachedNextScene)) cachedNextScene = LevelCatalog.FirstLevelSceneName;
            if (nextButtonText != null) nextButtonText.text = Loc.T("BAŞA DÖN (SEVİYE 1)");
        }
        else if (activeLevel >= 1 && activeLevel < LevelCatalog.LevelCount)
        {
            int nextLvl = activeLevel + 1;
            if (string.IsNullOrEmpty(cachedNextScene)) cachedNextScene = LevelCatalog.GetSceneName(nextLvl);
            if (nextButtonText != null) nextButtonText.text = Loc.F("SONRAKİ SEVİYE (SEVİYE {0})", nextLvl);
        }
        else
        {
            if (nextButtonText != null) nextButtonText.text = Loc.T("SONRAKİ SEVİYE");
        }

        if (subtitleText != null && isTutorial)
        {
            // Eğitimde süre/skor/ölüm özeti yok; sadece teşvik edici mesaj.
            subtitleText.text = Loc.T("Artık oyunu biliyorsun!\nMacera 1. Seviyede başlıyor.");
        }
        else if (subtitleText != null)
        {
            var hud = LevelHUD.Instance;
            if (hud == null) hud = Object.FindAnyObjectByType<LevelHUD>();
            int deaths = RespawnManager.Instance != null ? RespawnManager.Instance.DeathCount : (hud != null ? hud.DeathCount : 0);
            int suns = hud != null ? hud.CollectedSuns : 0;
            int totalSuns = hud != null ? hud.TotalSuns : 0;
            var breakdown = ScoreCalculator.Calculate(completionTime, suns, totalSuns, deaths);
            string deathSummary = deaths == 0 ? Loc.T("Hatasız!") : Loc.F("Düşüş: {0}", deaths);
            string sunSummary = totalSuns > 0 ? Loc.F("Güneş: {0}/{1}  •  ", suns, totalSuns) : "";

            float overallTime = SaveManager.OverallTimeSeconds;
            string overallSummary = SaveManager.HasCompletedAllLevels && overallTime > 0f
                ? LevelCatalog.FormatTime(overallTime)
                : Loc.T("Tüm levelleri bitir!");

            var counter = GetComponent<UIScoreCounter>();
            if (counter == null) counter = gameObject.AddComponent<UIScoreCounter>();
            counter.AnimateTo(
                subtitleText,
                breakdown.totalScore,
                Loc.T("★ SKOR: "),
                Loc.F("  •  GENEL SÜRE: {0}\n{1}{2}  •  {3}",
                    overallSummary, sunSummary, deathSummary, ScoreCalculator.FormatBreakdownSummary(breakdown)),
                0.90f);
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

        if (isTutorial)
        {
            // Eğitimde rekor/süre tutulmaz.
            isNewRecord = false;
            bestTime = 0f;
        }
        else if (completion.valid)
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

        if (recordText != null && !isTutorial)
        {
            if (isNewRecord)
            {
                recordText.text = Loc.T("★ YENİ REKOR! ★");
                recordText.color = goldColor;
            }
            else
            {
                int bMin = Mathf.FloorToInt(bestTime / 60f);
                float bSec = bestTime % 60f;
                recordText.text = string.Format(Loc.T("En İyi Süre: {0:00}:{1:00.00}"), bMin, bSec);
                recordText.color = new Color(0.75f, 0.8f, 0.88f, 1f);
            }
        }

        if (isGrandFinale)
        {
            var hud = LevelHUD.Instance;
            if (hud == null) hud = Object.FindAnyObjectByType<LevelHUD>();
            int deaths = RespawnManager.Instance != null ? RespawnManager.Instance.DeathCount : (hud != null ? hud.DeathCount : 0);
            string deathSummary = deaths == 0 ? Loc.T("Hatasız!") : Loc.F("Düşüş: {0}", deaths);
            string sunPart = (hud != null && hud.TotalSuns > 0) ? Loc.F("Güneş: {0}/{1}  •  ", hud.CollectedSuns, hud.TotalSuns) : "";
            string recPart = isNewRecord ? Loc.T("★ YENİ REKOR!") : (recordText != null ? recordText.text : "");
            if (finaleTitleText != null)
                finaleTitleText.text = Loc.T("BÜYÜK ZAFER! NEWROZ PÎROZ BE!");
            if (finaleSummaryText != null)
                finaleSummaryText.text = $"{formattedTime}  •  {recPart}  •  {sunPart}{deathSummary}";
        }

        if (EventSystem.current != null)
        {
            Button focusTarget = isGrandFinale ? finaleNextButton : standardNextButton;
            if (focusTarget != null)
                EventSystem.current.SetSelectedGameObject(focusTarget.gameObject);
        }

        StartCoroutine(AnimateEntrance());
    }

    void Update()
    {
        if (!isVisible || !currentIsGrandFinale) return;
        if (Screen.safeArea != lastSafeArea || Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y)
            ApplySafeArea();
    }

    private void BuildUI()
    {
        RuntimeUIFactory.EnsureEventSystem();

        Canvas canvas = RuntimeUIFactory.CreateCanvas("VictoryCanvas", transform, 999);
        canvasGO = canvas.gameObject;
        canvasGroup = canvasGO.AddComponent<CanvasGroup>();

        var bg = RuntimeUIFactory.CreateRect("DarkOverlay", canvasGO.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        darkOverlayGO = bg.gameObject;
        RuntimeUIFactory.CreateImage(bg, overlayColor, false, true);

        cardTransform = RuntimeUIFactory.CreateRect("VictoryCard", canvasGO.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(960, 520), Vector2.zero);
        RuntimeUIFactory.CreateImage(cardTransform, RuntimeUIFactory.PanelColor, true, true);

        // Level 10/12 Büyük Finali için Kürdistan bayrağı üç renkli üst şerit (Kırmızı-Beyaz-Yeşil)
        var ribbonRT = RuntimeUIFactory.CreateRect("FinaleTricolorRibbon", cardTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(840, 15), new Vector2(0, -18));
        finaleRibbonGO = ribbonRT.gameObject;
        Color[] bandColors = { new Color(0.88f, 0.14f, 0.18f, 1f), Color.white, new Color(0.14f, 0.68f, 0.28f, 1f) };
        for (int b = 0; b < 3; b++)
        {
            var band = RuntimeUIFactory.CreateRect($"Band_{b}", ribbonRT, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(840, 5), new Vector2(0, -2.5f - b * 5));
            RuntimeUIFactory.CreateImage(band, bandColors[b], false, false);
        }
        finaleRibbonGO.SetActive(false);

        // Üst başlık: Yıldızlar + TEBRİKLER!
        RuntimeUIFactory.CreateLabel("Stars", cardTransform, "★  ★  ★", 34, goldColor, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(600, 40), new Vector2(0, -48));

        titleText = RuntimeUIFactory.CreateLabel("Title", cardTransform, Loc.T("TEBRİKLER!"), 44, goldColor, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(820, 54), new Vector2(0, -98));

        // Orta yatay 2-sütun alanı: Sol = Skor & Detay, Sağ = Süre & Rekor
        var scoreBoxRT = RuntimeUIFactory.CreateRect("ScoreBox", cardTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(430, 178), new Vector2(-225, -242));
        RuntimeUIFactory.CreateSubCard(scoreBoxRT, 0.96f, false);
        scoreBoxGO = scoreBoxRT.gameObject;

        subtitleText = RuntimeUIFactory.CreateLabel("SubTitle", scoreBoxRT, Loc.T("SEVİYE BAŞARIYLA TAMAMLANDI"), 20,
            RuntimeUIFactory.TextLight, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(390, 146), Vector2.zero);
        subtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
        subtitleText.verticalOverflow = VerticalWrapMode.Truncate;
        subtitleText.resizeTextForBestFit = true;
        subtitleText.resizeTextMinSize = 14;
        subtitleText.resizeTextMaxSize = 20;
        subtitleText.lineSpacing = 1.15f;

        var timeBoxRT = RuntimeUIFactory.CreateRect("TimeBox", cardTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(410, 178), new Vector2(215, -242));
        RuntimeUIFactory.CreateSubCard(timeBoxRT, 0.96f, false);
        timeBoxGO = timeBoxRT.gameObject;

        RuntimeUIFactory.CreateLabel("TimeLabel", timeBoxRT, Loc.T("TAMAMLANMA SÜRESİ"), 16,
            RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(360, 26), new Vector2(0, -28));

        timerText = RuntimeUIFactory.CreateLabel("TimeValue", timeBoxRT, "00:00.00", 46, timerColor, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(360, 56), new Vector2(0, 0));

        recordText = RuntimeUIFactory.CreateLabel("RecordLabel", timeBoxRT, Loc.T("En İyi: --:--.--"), 18, goldColor, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(360, 26), new Vector2(0, 28));

        // Alt yatay buton satırı (3 buton ferah yan yana)
        var nextBtnRT = CreateActionButton("NextButton", cardTransform, Loc.T("SONRAKİ SEVİYE"), new Vector2(-276, -412), UIButtonStyle.Primary, OnNextLevelClicked, 320f);
        standardNextButton = nextBtnRT.GetComponent<Button>();
        nextButtonText = nextBtnRT.GetComponentInChildren<Text>();

        CreateActionButton("RestartButton", cardTransform, Loc.T("TEKRAR OYNA"), new Vector2(48, -412), UIButtonStyle.Secondary, OnRestartClicked, 276f);
        CreateActionButton("MenuButton", cardTransform, Loc.T("ANA MENÜ"), new Vector2(326, -412), UIButtonStyle.Secondary, OnMainMenuClicked, 232f);

        BuildFinaleBottomBar();
    }

    private void BuildFinaleBottomBar()
    {
        safeAreaTransform = RuntimeUIFactory.CreateRect("SafeArea", canvasGO.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        ApplySafeArea();

        finaleBarTransform = RuntimeUIFactory.CreateRect(
            "FinaleBottomBar",
            safeAreaTransform,
            new Vector2(0.03f, 0.02f),
            new Vector2(0.97f, 0.02f),
            new Vector2(0f, 178f),
            Vector2.zero);
        finaleBarTransform.pivot = new Vector2(0.5f, 0f);
        finaleBarGO = finaleBarTransform.gameObject;
        RuntimeUIFactory.CreateSubCard(finaleBarTransform, 0.94f, true);

        // İnce Kürdistan üç renkli üst şerit (Kırmızı-Beyaz-Yeşil)
        var ribbonRT = RuntimeUIFactory.CreateRect("FinaleBarRibbon", finaleBarTransform,
            new Vector2(0.02f, 1f), new Vector2(0.98f, 1f), new Vector2(0f, 6f), new Vector2(0f, -6f));
        ribbonRT.pivot = new Vector2(0.5f, 1f);
        Color[] bandColors = { new Color(0.88f, 0.14f, 0.18f, 1f), Color.white, new Color(0.14f, 0.68f, 0.28f, 1f) };
        for (int b = 0; b < 3; b++)
        {
            var band = RuntimeUIFactory.CreateRect($"Band_{b}", ribbonRT,
                new Vector2(0f, 1f - (b + 1) / 3f), new Vector2(1f, 1f - b / 3f), Vector2.zero, Vector2.zero);
            RuntimeUIFactory.CreateImage(band, bandColors[b], false, false);
        }

        // Üst bilgi satırı: sol başlık, sağ süre/özet
        var headerRow = RuntimeUIFactory.CreateRect("HeaderRow", finaleBarTransform,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-48f, 52f), new Vector2(0f, -18f));
        headerRow.pivot = new Vector2(0.5f, 1f);

        var titleRT = RuntimeUIFactory.CreateRect("FinaleTitle", headerRow,
            new Vector2(0f, 0f), new Vector2(0.46f, 1f), Vector2.zero, Vector2.zero);
        finaleTitleText = RuntimeUIFactory.CreateText(titleRT, Loc.T("BÜYÜK ZAFER! NEWROZ PÎROZ BE!"), 28, goldColor, TextAnchor.MiddleLeft);

        var summaryRT = RuntimeUIFactory.CreateRect("FinaleSummary", headerRow,
            new Vector2(0.47f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        finaleSummaryText = RuntimeUIFactory.CreateText(summaryRT, "", 21, new Color(0.90f, 0.94f, 0.98f, 1f), TextAnchor.MiddleRight);

        // Alt buton satırı
        var btnRow = RuntimeUIFactory.CreateRect("ButtonRow", finaleBarTransform,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 68f), new Vector2(0f, 18f));
        btnRow.pivot = new Vector2(0.5f, 0f);
        var layout = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        finaleNextButton = CreateRowButton("FinaleNextButton", btnRow, Loc.T("BAŞA DÖN (SEVİYE 1)"), UIButtonStyle.Primary, OnNextLevelClicked, 22);
        CreateRowButton("FinaleRestartButton", btnRow, Loc.T("TEKRAR OYNA"), UIButtonStyle.Secondary, OnRestartClicked, 22);
        CreateRowButton("FinaleMenuButton", btnRow, Loc.T("ANA MENÜ"), UIButtonStyle.Secondary, OnMainMenuClicked, 22);
        CreateRowButton("FinaleHideButton", btnRow, Loc.T("PANELİ GİZLE"), UIButtonStyle.Secondary, OnHideFinaleBarClicked, 22);

        // Panel gizlendiğinde sağ altta açılan küçük göster butonu
        finaleShowButton = RuntimeUIFactory.CreateButton(
            "FinaleShowButton",
            safeAreaTransform,
            Loc.T("PANELİ GÖSTER"),
            new Vector2(1f, 0f),
            new Vector2(236f, 54f),
            new Vector2(-24f, 20f),
            UIButtonStyle.Highlight,
            OnShowFinaleBarClicked,
            20);
        var showRT = finaleShowButton.GetComponent<RectTransform>();
        showRT.pivot = new Vector2(1f, 0f);
        showRT.anchoredPosition = new Vector2(-24f, 20f);
        finaleShowButtonGO = finaleShowButton.gameObject;

        finaleBarGO.SetActive(false);
        finaleShowButtonGO.SetActive(false);
    }

    private Button CreateRowButton(string name, Transform parent, string label, UIButtonStyle style, UnityEngine.Events.UnityAction action, int fontSize)
    {
        Button btn = RuntimeUIFactory.CreateButton(
            name, parent, label, new Vector2(0.5f, 0.5f), new Vector2(220f, 64f), Vector2.zero, style,
            () =>
            {
                if (buttonClickSound != null)
                    AudioSource.PlayClipAtPoint(buttonClickSound, Camera.main != null ? Camera.main.transform.position : Vector3.zero);
                action?.Invoke();
            }, fontSize);
        var le = btn.gameObject.AddComponent<LayoutElement>();
        le.minHeight = 56f;
        le.preferredHeight = 64f;
        le.flexibleWidth = 1f;
        return btn;
    }

    private void OnHideFinaleBarClicked()
    {
        if (finaleBarGO != null) finaleBarGO.SetActive(false);
        if (finaleShowButtonGO != null) finaleShowButtonGO.SetActive(true);
        if (EventSystem.current != null && finaleShowButton != null)
            EventSystem.current.SetSelectedGameObject(finaleShowButton.gameObject);
    }

    private void OnShowFinaleBarClicked()
    {
        if (finaleBarGO != null) finaleBarGO.SetActive(true);
        if (finaleShowButtonGO != null) finaleShowButtonGO.SetActive(false);
        if (EventSystem.current != null && finaleNextButton != null)
            EventSystem.current.SetSelectedGameObject(finaleNextButton.gameObject);
    }

    private void ApplySafeArea()
    {
        if (safeAreaTransform == null || Screen.width <= 0 || Screen.height <= 0) return;
        Rect sa = Screen.safeArea;
        lastSafeArea = sa;
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);

        Vector2 anchorMin = sa.position;
        Vector2 anchorMax = sa.position + sa.size;
        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;
        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;
        safeAreaTransform.anchorMin = anchorMin;
        safeAreaTransform.anchorMax = anchorMax;
        safeAreaTransform.offsetMin = Vector2.zero;
        safeAreaTransform.offsetMax = Vector2.zero;
    }

    private RectTransform CreateActionButton(string name, Transform parent, string label, Vector2 pos, UIButtonStyle style, UnityEngine.Events.UnityAction action, float width = 320f)
    {
        Button btn = RuntimeUIFactory.CreateButton(
            name, parent, label, new Vector2(0.5f, 1f), new Vector2(width, 68), pos, style,
            () =>
            {
                if (buttonClickSound != null)
                    AudioSource.PlayClipAtPoint(buttonClickSound, Camera.main != null ? Camera.main.transform.position : Vector3.zero);
                action?.Invoke();
            }, 22);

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
        if (!currentIsGrandFinale && cardTransform != null)
            cardTransform.localScale = Vector3.one * 0.75f;
        if (currentIsGrandFinale && finaleBarTransform != null)
            finaleBarTransform.anchoredPosition = new Vector2(0f, -60f);

        float duration = 0.35f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);

            canvasGroup.alpha = ease;
            if (currentIsGrandFinale)
            {
                if (finaleBarTransform != null)
                    finaleBarTransform.anchoredPosition = Vector2.LerpUnclamped(new Vector2(0f, -60f), Vector2.zero, ease);
            }
            else if (cardTransform != null)
            {
                cardTransform.localScale = Vector3.LerpUnclamped(Vector3.one * 0.75f, Vector3.one, ease);
            }

            yield return null;
        }

        canvasGroup.alpha = 1f;
        if (currentIsGrandFinale)
        {
            if (finaleBarTransform != null)
                finaleBarTransform.anchoredPosition = Vector2.zero;
        }
        else if (cardTransform != null)
        {
            cardTransform.localScale = Vector3.one;
        }
    }
}
