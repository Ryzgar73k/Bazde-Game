using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Ana menü: DEVAM ET, 1-10 seviye seçimi, ayarlar, çıkış ve ilerleme özeti.
/// Sahne yalnızca bir kamera + bu bileşeni taşır; tüm arayüz çalışma anında kurulur.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    private class LevelCardView
    {
        public Button button;
        public Image image;
        public Text number;
        public Text theme;
        public Text status;
        public Text bestTime;
        public Text sunScore;
        public GameObject completedBadge;
    }

    private Canvas canvas;
    private GameObject levelPanel;
    private GameObject settingsPanel;
    private Text summaryText;
    private Text continueLabel;
    private readonly List<LevelCardView> levelCards = new List<LevelCardView>();
    private static Texture2D cachedBackgroundTexture;

    private void Start()
    {
        Time.timeScale = 1f;
        PlayerInputState.InputBlocked = false;
        PlayerInputState.ResetTouchInput();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        RuntimeUIFactory.EnsureEventSystem();
        BuildUI();

        SaveManager.OnProgressChanged += HandleProgressChanged;
        RefreshSummary();
        RefreshLevelCards();
    }

    private void OnDestroy()
    {
        SaveManager.OnProgressChanged -= HandleProgressChanged;
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (settingsPanel != null)
        {
            SaveManager.Save();
            Destroy(settingsPanel);
            settingsPanel = null;
            return;
        }

        if (levelPanel != null && levelPanel.activeSelf)
            CloseLevelSelect();
    }

    private void HandleProgressChanged()
    {
        RefreshSummary();
        RefreshLevelCards();
    }

    // ---------------------------------------------------------------- Ana ekran

    private void BuildUI()
    {
        canvas = RuntimeUIFactory.CreateCanvas("MainMenuCanvas", transform, 100);

        RectTransform backgroundRect = RuntimeUIFactory.CreateRect(
            "Background", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var background = backgroundRect.gameObject.AddComponent<RawImage>();
        background.texture = CreateBackgroundTexture();
        background.raycastTarget = false;

        BuildSunRays();
        BuildTricolorRibbon();

        RuntimeUIFactory.CreateLabel(
            "Title", canvas.transform, "BAZDE", 116, RuntimeUIFactory.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(900f, 130f), new Vector2(0f, -150f));

        RuntimeUIFactory.CreateLabel(
            "TitleParkur", canvas.transform, "PARKUR", 54, RuntimeUIFactory.TextLight, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(900f, 70f), new Vector2(0f, -252f));

        RuntimeUIFactory.CreateLabel(
            "Subtitle", canvas.transform, "ZAGROS'UN ZİRVELERİNDE BİR NEWROZ YOLCULUĞU", 20,
            RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(1000f, 32f), new Vector2(0f, -318f));

        Button continueButton = RuntimeUIFactory.CreateButton(
            "ContinueButton", canvas.transform, "OYNA (SEVİYE 1)", new Vector2(0.5f, 1f),
            new Vector2(560f, 86f), new Vector2(0f, -430f), RuntimeUIFactory.Green,
            OnContinueClicked, 30);
        continueLabel = continueButton.GetComponentInChildren<Text>();

        RuntimeUIFactory.CreateButton(
            "LevelSelectButton", canvas.transform, "SEVİYE SEÇİMİ", new Vector2(0.5f, 1f),
            new Vector2(560f, 82f), new Vector2(0f, -532f), RuntimeUIFactory.Blue,
            OpenLevelSelect, 28);

        RuntimeUIFactory.CreateButton(
            "SettingsButton", canvas.transform, "AYARLAR", new Vector2(0.5f, 1f),
            new Vector2(560f, 82f), new Vector2(0f, -634f), RuntimeUIFactory.ButtonDark,
            OpenSettings, 28);

        RuntimeUIFactory.CreateButton(
            "QuitButton", canvas.transform, "ÇIKIŞ", new Vector2(0.5f, 1f),
            new Vector2(560f, 82f), new Vector2(0f, -736f), new Color(0.48f, 0.16f, 0.18f, 1f),
            QuitGame, 28);

        summaryText = RuntimeUIFactory.CreateLabel(
            "Summary", canvas.transform, "", 20, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(1280f, 42f), new Vector2(0f, 58f));

        RuntimeUIFactory.CreateLabel(
            "Version", canvas.transform, $"v{Application.version} • {LevelCatalog.LevelCount} BÖLÜM", 16,
            new Color(0.5f, 0.55f, 0.65f), TextAnchor.MiddleRight,
            new Vector2(1f, 0f), new Vector2(420f, 30f), new Vector2(-220f, 34f));

        BuildLevelSelectPanel();
    }

    private void BuildSunRays()
    {
        RectTransform raysRoot = RuntimeUIFactory.CreateRect(
            "SunRays", canvas.transform, new Vector2(0.72f, 0.70f), new Vector2(0.72f, 0.70f),
            new Vector2(2f, 2f), Vector2.zero);
        raysRoot.gameObject.AddComponent<MainMenuSlowRotator>();

        const int rayCount = 21;
        for (int i = 0; i < rayCount; i++)
        {
            RectTransform ray = RuntimeUIFactory.CreateRect(
                "Ray_" + i, raysRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(6f, 430f), Vector2.zero);
            ray.pivot = new Vector2(0.5f, 0f);
            ray.localRotation = Quaternion.Euler(0f, 0f, i * (360f / rayCount));
            RuntimeUIFactory.CreateImage(ray, new Color(1f, 0.84f, 0.15f, 0.11f), false, false);
        }

        RectTransform sunGlow = RuntimeUIFactory.CreateRect(
            "SunGlow", canvas.transform, new Vector2(0.72f, 0.70f), new Vector2(0.72f, 0.70f),
            new Vector2(300f, 300f), Vector2.zero);
        Image glowImage = RuntimeUIFactory.CreateImage(
            sunGlow, new Color(1f, 0.78f, 0.20f, 0.10f), false, false);
        glowImage.sprite = RuntimeUIFactory.CircleSprite();

        RectTransform sunDisk = RuntimeUIFactory.CreateRect(
            "SunDisk", canvas.transform, new Vector2(0.72f, 0.70f), new Vector2(0.72f, 0.70f),
            new Vector2(178f, 178f), Vector2.zero);
        Image sunImage = RuntimeUIFactory.CreateImage(
            sunDisk, new Color(1f, 0.85f, 0.22f, 0.24f), false, false);
        sunImage.sprite = RuntimeUIFactory.CircleSprite();
    }

    private void BuildTricolorRibbon()
    {
        RectTransform ribbon = RuntimeUIFactory.CreateRect(
            "TricolorRibbon", canvas.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(430f, 6f), new Vector2(0f, -26f));

        Color[] colors =
        {
            new Color(0.88f, 0.14f, 0.18f, 1f),
            new Color(0.95f, 0.95f, 0.95f, 1f),
            new Color(0.14f, 0.68f, 0.28f, 1f)
        };

        for (int i = 0; i < colors.Length; i++)
        {
            RectTransform band = RuntimeUIFactory.CreateRect(
                "Band_" + i, ribbon, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(430f, 6f), new Vector2(0f, -i * 6f));
            RuntimeUIFactory.CreateImage(band, colors[i], false, false);
        }
    }

    private void RefreshSummary()
    {
        int highest = SaveManager.HighestUnlockedLevel;
        int collected = SaveManager.TotalSunsCollected;
        int available = SaveManager.TotalSunsAvailable;
        int score = SaveManager.OverallScore;

        string suns = available > 0 ? collected + "/" + available : collected.ToString();
        if (summaryText != null)
            summaryText.text = $"AÇILAN SEVİYE: {highest}/10    •    GÜNEŞ: {suns}    •    TOPLAM SKOR: {score}";

        if (continueLabel != null)
        {
            bool fresh = SaveManager.CompletedLevelCount == 0 && highest <= 1;
            continueLabel.text = fresh ? "OYNA (SEVİYE 1)" : $"DEVAM ET (SEVİYE {highest})";
        }
    }

    private void OnContinueClicked()
    {
        LoadLevel(SaveManager.GetContinueLevel());
    }

    private void OpenSettings()
    {
        if (settingsPanel != null) return;
        settingsPanel = SettingsPanelUI.Show(canvas.transform, () => settingsPanel = null);
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------------------------------------------------------------- Seviye seçimi

    private void BuildLevelSelectPanel()
    {
        RectTransform overlay = RuntimeUIFactory.CreateRect(
            "LevelSelectPanel", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RuntimeUIFactory.CreateImage(overlay, new Color(0.015f, 0.02f, 0.04f, 0.90f), false, true);

        RectTransform card = RuntimeUIFactory.CreateRect(
            "LevelSelectCard", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(1580f, 920f), Vector2.zero);
        RuntimeUIFactory.CreateImage(card, RuntimeUIFactory.PanelColor, true, true);

        RuntimeUIFactory.CreateLabel(
            "Title", card, "SEVİYE SEÇİMİ", 46, RuntimeUIFactory.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(900f, 60f), new Vector2(0f, -58f));

        RuntimeUIFactory.CreateLabel(
            "Subtitle", card, "TAMAMLANAN BÖLÜMLER YENİ BÖLÜMÜN KİLİDİNİ AÇAR", 18,
            RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(1000f, 30f), new Vector2(0f, -102f));

        RectTransform gridRect = RuntimeUIFactory.CreateRect(
            "LevelGrid", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(1448f, 562f), new Vector2(0f, -12f));

        var grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(272f, 270f);
        grid.spacing = new Vector2(22f, 22f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;
        grid.childAlignment = TextAnchor.MiddleCenter;

        for (int level = 1; level <= LevelCatalog.LevelCount; level++)
            levelCards.Add(CreateLevelCard(gridRect, level));

        RuntimeUIFactory.CreateButton(
            "BackButton", card, "GERİ", new Vector2(0.5f, 0f), new Vector2(340f, 64f),
            new Vector2(0f, 46f), RuntimeUIFactory.ButtonDark, CloseLevelSelect, 24);

        levelPanel = overlay.gameObject;
        levelPanel.SetActive(false);
    }

    private LevelCardView CreateLevelCard(Transform parent, int level)
    {
        RectTransform card = RuntimeUIFactory.CreateRect(
            "LevelCard_" + level, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image image = RuntimeUIFactory.CreateImage(card, new Color(0.16f, 0.19f, 0.29f, 0.98f), true, true);

        var button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = Color.white;
        button.colors = colors;

        int capturedLevel = level;
        button.onClick.AddListener(() => LoadLevel(capturedLevel));

        Text number = RuntimeUIFactory.CreateLabel(
            "Number", card, level.ToString("00"), 48, RuntimeUIFactory.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(220f, 62f), new Vector2(0f, -30f));

        Text theme = RuntimeUIFactory.CreateLabel(
            "Theme", card, LevelCatalog.GetThemeName(level), 18, RuntimeUIFactory.TextLight,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(248f, 54f), new Vector2(0f, -82f));
        // Uzun bölüm adları ("Yüksek Dağ Geçidi (Gün Batımı)") iki satıra sığsın.
        theme.horizontalOverflow = HorizontalWrapMode.Wrap;
        theme.verticalOverflow = VerticalWrapMode.Truncate;
        theme.resizeTextForBestFit = true;
        theme.resizeTextMinSize = 12;
        theme.resizeTextMaxSize = 18;
        theme.lineSpacing = 0.9f;

        Text status = RuntimeUIFactory.CreateLabel(
            "Status", card, "AÇIK", 18, RuntimeUIFactory.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(240f, 30f), new Vector2(0f, -134f));

        Text bestTime = RuntimeUIFactory.CreateLabel(
            "BestTime", card, "EN İYİ: --:--.-", 17, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(250f, 28f), new Vector2(0f, -174f));

        Text sunScore = RuntimeUIFactory.CreateLabel(
            "SunScore", card, "GÜNEŞ -  •  SKOR -", 16, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(250f, 28f), new Vector2(0f, -212f));

        RectTransform badgeRect = RuntimeUIFactory.CreateRect(
            "CompletedBadge", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(220f, 6f), new Vector2(0f, -4f));
        RuntimeUIFactory.CreateImage(badgeRect, RuntimeUIFactory.Green, false, false);

        return new LevelCardView
        {
            button = button,
            image = image,
            number = number,
            theme = theme,
            status = status,
            bestTime = bestTime,
            sunScore = sunScore,
            completedBadge = badgeRect.gameObject
        };
    }

    private void RefreshLevelCards()
    {
        for (int i = 0; i < levelCards.Count; i++)
        {
            LevelCardView view = levelCards[i];
            int level = i + 1;
            LevelSaveData save = SaveManager.GetLevel(level);
            bool unlocked = SaveManager.IsLevelUnlocked(level);

            view.button.interactable = unlocked;
            view.image.color = !unlocked
                ? RuntimeUIFactory.ButtonLocked
                : (save.completed
                    ? new Color(0.10f, 0.24f, 0.18f, 0.98f)
                    : new Color(0.16f, 0.19f, 0.29f, 0.98f));

            view.number.color = unlocked ? RuntimeUIFactory.Gold : new Color(0.38f, 0.40f, 0.48f);
            view.theme.color = unlocked ? RuntimeUIFactory.TextLight : new Color(0.45f, 0.47f, 0.55f);
            view.status.text = !unlocked ? "KİLİTLİ" : (save.completed ? "TAMAMLANDI" : "AÇIK");
            view.status.color = !unlocked
                ? new Color(0.78f, 0.34f, 0.34f)
                : (save.completed ? RuntimeUIFactory.Green : RuntimeUIFactory.Gold);

            view.bestTime.text = save.HasBestTime
                ? "EN İYİ: " + LevelCatalog.FormatTime(save.bestTimeSeconds)
                : "EN İYİ: --:--.-";
            view.bestTime.color = unlocked ? RuntimeUIFactory.TextMuted : new Color(0.34f, 0.36f, 0.44f);

            string suns = save.totalSunsInLevel > 0
                ? $"GÜNEŞ {save.bestSunsCollected}/{save.totalSunsInLevel}"
                : "GÜNEŞ -";
            string score = save.bestScore > 0 ? $"SKOR {save.bestScore}" : "SKOR -";
            view.sunScore.text = suns + "  •  " + score;
            view.sunScore.color = unlocked ? RuntimeUIFactory.TextMuted : new Color(0.34f, 0.36f, 0.44f);

            view.completedBadge.SetActive(save.completed);
        }
    }

    private void OpenLevelSelect()
    {
        if (levelPanel == null) return;
        RefreshLevelCards();
        levelPanel.SetActive(true);
    }

    private void CloseLevelSelect()
    {
        if (levelPanel != null)
            levelPanel.SetActive(false);
    }

    private void LoadLevel(int level)
    {
        if (!SaveManager.IsLevelUnlocked(level)) return;

        Time.timeScale = 1f;
        PlayerInputState.InputBlocked = false;
        PlayerInputState.ResetTouchInput();

        string sceneName = LevelCatalog.GetSceneName(level);
        if (Application.CanStreamedLevelBeLoaded(sceneName))
        {
            SceneManager.LoadScene(sceneName);
            return;
        }

        Debug.LogError($"[MainMenuUI] Sahne Build Settings'te bulunamadı: {sceneName}");
    }

    // ---------------------------------------------------------------- Arka plan

    private static Texture2D CreateBackgroundTexture()
    {
        if (cachedBackgroundTexture != null) return cachedBackgroundTexture;

        const int width = 512;
        const int height = 288;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Color skyTop = new Color(0.025f, 0.04f, 0.09f);
        Color skyMid = new Color(0.14f, 0.09f, 0.20f);
        Color horizon = new Color(0.52f, 0.26f, 0.20f);
        Vector2 sun = new Vector2(width * 0.72f, height * 0.70f);
        float sunRadius = height * 0.072f;
        float glowSigma = height * 0.26f;

        var pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            float v = y / (float)(height - 1);
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)(width - 1);

                Color color = v < 0.55f
                    ? Color.Lerp(horizon, skyMid, Mathf.InverseLerp(0f, 0.55f, v))
                    : Color.Lerp(skyMid, skyTop, Mathf.InverseLerp(0.55f, 1f, v));

                float distanceToSun = Vector2.Distance(new Vector2(x, y), sun);
                float glow = Mathf.Exp(-(distanceToSun * distanceToSun) / (2f * glowSigma * glowSigma));
                color = Color.Lerp(color, new Color(1f, 0.72f, 0.25f), glow * 0.58f);

                if (distanceToSun < sunRadius)
                {
                    float edge = Mathf.Clamp01(1f - distanceToSun / sunRadius);
                    color = Color.Lerp(new Color(1f, 0.86f, 0.32f), new Color(1f, 0.98f, 0.82f), edge);
                }

                float backRidge = 0.31f
                    + 0.050f * Mathf.Sin(u * 4.3f + 2.4f)
                    + 0.030f * Mathf.Sin(u * 9.1f + 0.9f);

                float frontRidge = 0.235f
                    + 0.065f * Mathf.Sin(u * 6.1f + 0.7f)
                    + 0.035f * Mathf.Sin(u * 13.7f + 2.1f)
                    + 0.018f * Mathf.Sin(u * 29f + 0.4f);

                if (v < backRidge)
                {
                    color = Color.Lerp(
                        new Color(0.035f, 0.045f, 0.075f),
                        new Color(0.075f, 0.085f, 0.135f),
                        v / Mathf.Max(0.001f, backRidge));
                }

                if (v < frontRidge)
                {
                    Color rock = Color.Lerp(
                        new Color(0.025f, 0.035f, 0.06f),
                        new Color(0.07f, 0.08f, 0.13f),
                        v / Mathf.Max(0.001f, frontRidge));
                    float snow = Mathf.Clamp01((v - (frontRidge - 0.030f)) / 0.030f);
                    color = Color.Lerp(rock, new Color(0.52f, 0.58f, 0.70f), snow * 0.55f);
                }

                pixels[y * width + x] = color;
            }
        }

        // Deterministik yıldızlar (üst yarıda).
        var random = new System.Random(2103);
        for (int i = 0; i < 95; i++)
        {
            int starX = random.Next(0, width);
            int starY = random.Next(Mathf.RoundToInt(height * 0.50f), height);
            float brightness = 0.25f + (float)random.NextDouble() * 0.55f;
            int index = starY * width + starX;
            pixels[index] = Color.Lerp(pixels[index], new Color(0.92f, 0.95f, 1f), brightness);
        }

        texture.SetPixels(pixels);
        texture.Apply();
        cachedBackgroundTexture = texture;
        return cachedBackgroundTexture;
    }
}

/// <summary>Ana menüdeki 21 ışınlı güneş motifini yavaşça döndürür.</summary>
public class MainMenuSlowRotator : MonoBehaviour
{
    public float degreesPerSecond = 1.4f;

    private void Update()
    {
        transform.Rotate(0f, 0f, degreesPerSecond * Time.unscaledDeltaTime);
    }
}
