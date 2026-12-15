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

    private class LeaderboardRowView
    {
        public GameObject root;
        public Text rank;
        public Text name;
        public Text time;
        public Image crown;
        public int index;
    }

    private Canvas canvas;
    private GameObject levelPanel;
    private GameObject settingsPanel;
    private GameObject leaderboardPanel;
    private Text leaderboardSubtitle;
    private Text leaderboardLevelLabel;
    private Text leaderboardStatus;
    private Text leaderboardOwnText;
    private int leaderboardLevel = 1;
    private readonly List<LeaderboardRowView> leaderboardRows = new List<LeaderboardRowView>();
    private readonly System.Collections.Generic.Dictionary<int, LeaderboardService.Result> leaderboardCache =
        new System.Collections.Generic.Dictionary<int, LeaderboardService.Result>();
    private readonly System.Collections.Generic.Dictionary<int, float> leaderboardCacheTime =
        new System.Collections.Generic.Dictionary<int, float>();
    private const float LeaderboardCacheSeconds = 60f;
    // İlk 3 oyuncu için ayrı renkler; ileride özel tasarıma geçmek için tek yer.
    private static readonly Color[] PodiumColors =
    {
        new Color(1f, 0.84f, 0.15f, 1f),   // 1. altın
        new Color(0.82f, 0.86f, 0.92f, 1f), // 2. gümüş
        new Color(0.86f, 0.55f, 0.27f, 1f)  // 3. bronz
    };
    private Text summaryText;
    private Text continueLabel;
    private Button profileNameButton;
    private GameObject nameModalPanel;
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
        PlayFabLoginManager.OnDisplayNameChanged += HandleDisplayNameChanged;
        PlayFabLoginManager.EnsureInstance();
        RefreshSummary();
        RefreshLevelCards();
        RefreshProfileBadge();

        if (!PlayFabLoginManager.HasCustomDisplayName)
            OpenPlayerNameModal(allowCancel: false);
    }

    private void OnDestroy()
    {
        SaveManager.OnProgressChanged -= HandleProgressChanged;
        PlayFabLoginManager.OnDisplayNameChanged -= HandleDisplayNameChanged;
    }

    private void HandleDisplayNameChanged(string _)
    {
        RefreshProfileBadge();
    }

    private void RefreshProfileBadge()
    {
        if (profileNameButton != null)
            RuntimeUIFactory.SetButtonLabel(profileNameButton, "★ " + PlayFabLoginManager.CurrentDisplayName + "  ✎");
    }

    private void OpenPlayerNameModal(bool allowCancel)
    {
        if (nameModalPanel != null) Destroy(nameModalPanel);
        nameModalPanel = PlayerNameModalUI.Show(
            canvas.transform,
            allowCancel,
            onSaved: _ => { nameModalPanel = null; RefreshProfileBadge(); },
            onCancelled: () => { nameModalPanel = null; });
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (leaderboardPanel != null && leaderboardPanel.activeSelf)
        {
            LeaderboardBack();
            return;
        }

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
        // Geniş telefon ekranlarında (20:9) paneller üstten taşmasın: yüksekliğe göre ölçekle.
        canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f;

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
            "TutorialButton", canvas.transform, "EĞİTİM (NASIL OYNANIR?)", new Vector2(0.5f, 1f),
            new Vector2(560f, 82f), new Vector2(0f, -526f), new Color(0.20f, 0.62f, 0.72f, 1f),
            LoadTutorial, 26);

        RuntimeUIFactory.CreateButton(
            "LevelSelectButton", canvas.transform, "SEVİYE SEÇİMİ", new Vector2(0.5f, 1f),
            new Vector2(560f, 82f), new Vector2(0f, -622f), RuntimeUIFactory.Blue,
            OpenLevelSelect, 28);

        RuntimeUIFactory.CreateButton(
            "LeaderboardButton", canvas.transform, "LİDERLİK TABLOSU", new Vector2(0.5f, 1f),
            new Vector2(560f, 82f), new Vector2(0f, -718f), new Color(0.93f, 0.45f, 0.08f, 1f),
            OpenLeaderboard, 28);

        RuntimeUIFactory.CreateButton(
            "SettingsButton", canvas.transform, "AYARLAR", new Vector2(0.5f, 1f),
            new Vector2(560f, 82f), new Vector2(0f, -814f), RuntimeUIFactory.ButtonDark,
            OpenSettings, 28);

        RuntimeUIFactory.CreateButton(
            "QuitButton", canvas.transform, "ÇIKIŞ", new Vector2(0.5f, 1f),
            new Vector2(560f, 82f), new Vector2(0f, -910f), new Color(0.48f, 0.16f, 0.18f, 1f),
            QuitGame, 28);

        summaryText = RuntimeUIFactory.CreateLabel(
            "Summary", canvas.transform, "", 20, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(1280f, 42f), new Vector2(0f, 58f));

        RuntimeUIFactory.CreateLabel(
            "Version", canvas.transform, $"v{Application.version} • {LevelCatalog.LevelCount} BÖLÜM", 16,
            new Color(0.5f, 0.55f, 0.65f), TextAnchor.MiddleRight,
            new Vector2(1f, 0f), new Vector2(420f, 30f), new Vector2(-220f, 34f));

        profileNameButton = RuntimeUIFactory.CreateButton(
            "ProfileNameButton", canvas.transform, "★ " + PlayFabLoginManager.CurrentDisplayName + "  ✎",
            new Vector2(1f, 1f), new Vector2(360f, 62f), new Vector2(-210f, -54f),
            RuntimeUIFactory.ButtonDark, () => OpenPlayerNameModal(allowCancel: true), 22);

        BuildLevelSelectPanel();
        BuildLeaderboardPanel();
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
            new Vector2(1580f, 1000f), Vector2.zero);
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

    // ---------------------------------------------------------------- Liderlik tablosu
    // İki görünüm: (1) seviye kartları (her kartta sadece o seviyenin birincisi), (2) seçilen seviyenin ilk 10'u.

    private class LeaderboardCardView
    {
        public Text winner;
        public Text time;
        public Image crown;
    }

    private GameObject leaderboardGridView;
    private GameObject leaderboardDetailView;
    private readonly List<LeaderboardCardView> leaderboardCards = new List<LeaderboardCardView>();
    private static Sprite crownSprite;

    private static Sprite CrownSprite()
    {
        if (crownSprite != null) return crownSprite;

        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        // Taç siluet köşeleri (x, üst kenar yüksekliği): tepe-vadi-tepe-vadi-tepe
        float[] px = { 10f, 37f, 64f, 91f, 118f };
        float[] py = { 92f, 62f, 108f, 62f, 92f };
        Vector2[] balls = { new Vector2(10f, 94f), new Vector2(64f, 110f), new Vector2(118f, 94f) };

        var pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                bool inside = false;

                if (x >= 10 && x <= 118 && y >= 14)
                {
                    float top = py[4];
                    for (int s = 0; s < 4; s++)
                    {
                        if (x >= px[s] && x <= px[s + 1])
                        {
                            top = Mathf.Lerp(py[s], py[s + 1], (x - px[s]) / (px[s + 1] - px[s]));
                            break;
                        }
                    }
                    inside = y <= top;
                }

                if (!inside)
                {
                    for (int b = 0; b < balls.Length; b++)
                    {
                        if ((new Vector2(x, y) - balls[b]).sqrMagnitude <= 49f) { inside = true; break; }
                    }
                }

                // Alt bant (taç tabanı) biraz koyu
                byte shade = (byte)(y < 34 ? 205 : 255);
                pixels[y * n + x] = inside ? new Color32(shade, shade, shade, 255) : new Color32(0, 0, 0, 0);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        crownSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return crownSprite;
    }

    private Image CreateCrown(Transform parent, Vector2 anchor, Vector2 size, Vector2 pos, Color color)
    {
        RectTransform rect = RuntimeUIFactory.CreateRect("Crown", parent, anchor, anchor, size, pos);
        Image img = rect.gameObject.AddComponent<Image>();
        img.sprite = CrownSprite();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private void BuildLeaderboardPanel()
    {
        RectTransform overlay = RuntimeUIFactory.CreateRect(
            "LeaderboardPanel", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RuntimeUIFactory.CreateImage(overlay, new Color(0.015f, 0.02f, 0.04f, 0.92f), false, true);

        RectTransform card = RuntimeUIFactory.CreateRect(
            "LeaderboardCard", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(1580f, 1000f), Vector2.zero);
        RuntimeUIFactory.CreateImage(card, RuntimeUIFactory.PanelColor, true, true);

        RuntimeUIFactory.CreateLabel(
            "Title", card, "LİDERLİK TABLOSU", 46, RuntimeUIFactory.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(900f, 60f), new Vector2(0f, -58f));

        RuntimeUIFactory.CreateButton(
            "OverallLeaderboardButton", card, "★ GENEL SKOR",
            new Vector2(1f, 1f), new Vector2(280f, 58f), new Vector2(-175f, -58f),
            RuntimeUIFactory.Gold, () =>
            {
                leaderboardLevel = 0;
                if (leaderboardGridView != null) leaderboardGridView.SetActive(false);
                if (leaderboardDetailView != null) leaderboardDetailView.SetActive(true);
                RefreshLeaderboard(true);
            }, 22);

        // ---------- Görünüm 1: seviye kartları ----------
        RectTransform gridView = RuntimeUIFactory.CreateRect(
            "GridView", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        RuntimeUIFactory.CreateLabel(
            "GridSubtitle", gridView, "BİR SEVİYE SEÇ  •  İLK 10 OYUNCUYU GÖR", 18,
            RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(1000f, 30f), new Vector2(0f, -108f));

        RectTransform gridRect = RuntimeUIFactory.CreateRect(
            "LeaderboardGrid", gridView, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(1448f, 562f), new Vector2(0f, -12f));

        var grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(272f, 270f);
        grid.spacing = new Vector2(22f, 22f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;
        grid.childAlignment = TextAnchor.MiddleCenter;

        leaderboardCards.Clear();
        for (int level = 1; level <= LevelCatalog.LevelCount; level++)
            leaderboardCards.Add(CreateLeaderboardLevelCard(gridRect, level));

        // ---------- Görünüm 2: seçili seviyenin listesi ----------
        RectTransform detail = RuntimeUIFactory.CreateRect(
            "DetailView", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        leaderboardSubtitle = RuntimeUIFactory.CreateLabel(
            "Subtitle", detail, "", 18, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(1000f, 30f), new Vector2(0f, -108f));

        RuntimeUIFactory.CreateButton(
            "PrevLevelButton", detail, "◀", new Vector2(0.5f, 1f), new Vector2(70f, 56f),
            new Vector2(-250f, -142f), RuntimeUIFactory.ButtonDark, () => ChangeLeaderboardLevel(-1), 30);

        leaderboardLevelLabel = RuntimeUIFactory.CreateLabel(
            "LevelLabel", detail, "SEVİYE 01", 32, RuntimeUIFactory.TextLight, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(360f, 56f), new Vector2(0f, -142f));

        RuntimeUIFactory.CreateButton(
            "NextLevelButton", detail, "▶", new Vector2(0.5f, 1f), new Vector2(70f, 56f),
            new Vector2(250f, -142f), RuntimeUIFactory.ButtonDark, () => ChangeLeaderboardLevel(1), 30);

        // İlk 3: büyük font + taç. Kalan 7: kompakt satırlar.
        float[] rowY = new float[10];
        rowY[0] = -222f; rowY[1] = -298f; rowY[2] = -374f;
        for (int i = 3; i < 10; i++) rowY[i] = -442f - (i - 3) * 42f;
        for (int i = 0; i < 10; i++)
            CreateLeaderboardRow(detail, i, rowY[i]);

        RectTransform ownBox = RuntimeUIFactory.CreateRect(
            "OwnRankBox", detail, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(900f, 66f), new Vector2(0f, -760f));
        RuntimeUIFactory.CreateImage(ownBox, new Color(0.08f, 0.10f, 0.15f, 0.95f), true, false);

        RuntimeUIFactory.CreateLabel(
            "OwnRankTitle", ownBox, "SENİN DERECEN", 18, RuntimeUIFactory.Gold, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(420f, 26f), new Vector2(224f, -16f));

        leaderboardOwnText = RuntimeUIFactory.CreateLabel(
            "OwnRankValue", ownBox, "Sıralama: -   •   Süre: --:--.--", 22, RuntimeUIFactory.TextLight,
            TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(860f, 30f), new Vector2(444f, 16f));

        leaderboardStatus = RuntimeUIFactory.CreateLabel(
            "Status", card, "", 18, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(980f, 32f), new Vector2(0f, -820f));

        // ---------- Ortak alt butonlar ----------
        RuntimeUIFactory.CreateButton(
            "RefreshButton", card, "YENİLE", new Vector2(0.5f, 0f), new Vector2(300f, 62f),
            new Vector2(-170f, 44f), RuntimeUIFactory.Blue, () => RefreshLeaderboard(true), 24);

        RuntimeUIFactory.CreateButton(
            "BackButton", card, "GERİ", new Vector2(0.5f, 0f), new Vector2(300f, 62f),
            new Vector2(170f, 44f), RuntimeUIFactory.ButtonDark, LeaderboardBack, 24);

        leaderboardGridView = gridView.gameObject;
        leaderboardDetailView = detail.gameObject;
        leaderboardDetailView.SetActive(false);

        leaderboardPanel = overlay.gameObject;
        leaderboardPanel.SetActive(false);
    }

    private LeaderboardCardView CreateLeaderboardLevelCard(Transform parent, int level)
    {
        RectTransform card = RuntimeUIFactory.CreateRect(
            "LbCard_" + level, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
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

        int captured = level;
        button.onClick.AddListener(() => OpenLeaderboardLevel(captured));

        RuntimeUIFactory.CreateLabel(
            "Number", card, level.ToString("00"), 44, RuntimeUIFactory.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(220f, 50f), new Vector2(0f, -28f));

        Text theme = RuntimeUIFactory.CreateLabel(
            "Theme", card, LevelCatalog.GetThemeName(level), 18, RuntimeUIFactory.TextLight,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(248f, 40f), new Vector2(0f, -70f));
        theme.horizontalOverflow = HorizontalWrapMode.Wrap;
        theme.verticalOverflow = VerticalWrapMode.Truncate;
        theme.resizeTextForBestFit = true;
        theme.resizeTextMinSize = 12;
        theme.resizeTextMaxSize = 18;
        theme.lineSpacing = 0.9f;

        Image crown = CreateCrown(card, new Vector2(0.5f, 1f), new Vector2(42f, 42f), new Vector2(0f, -114f),
            PodiumColors[0]);
        crown.gameObject.SetActive(false);

        Text winner = RuntimeUIFactory.CreateLabel(
            "Winner", card, "---", 24, RuntimeUIFactory.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(250f, 32f), new Vector2(0f, -152f));
        winner.resizeTextForBestFit = true;
        winner.resizeTextMinSize = 14;
        winner.resizeTextMaxSize = 24;

        Text time = RuntimeUIFactory.CreateLabel(
            "WinnerTime", card, "", 18, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(250f, 26f), new Vector2(0f, -180f));

        return new LeaderboardCardView { winner = winner, time = time, crown = crown };
    }

    private void CreateLeaderboardRow(Transform parent, int index, float y)
    {
        bool podium = index < 3;
        float height = podium ? 68f : 38f;
        int fontSize = podium ? 40 : 24;

        RectTransform row = RuntimeUIFactory.CreateRect(
            "Row_" + index, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(900f, height), new Vector2(0f, y));

        if (podium)
            RuntimeUIFactory.CreateImage(row, new Color(PodiumColors[index].r, PodiumColors[index].g, PodiumColors[index].b, 0.10f), true, false);
        else if (index % 2 == 0)
            RuntimeUIFactory.CreateImage(row, new Color(1f, 1f, 1f, 0.035f), false, false);

        RectTransform rankRect = RuntimeUIFactory.CreateRect(
            "Rank", row, new Vector2(0f, 0f), new Vector2(0.14f, 1f), Vector2.zero, Vector2.zero);
        RectTransform nameRect = RuntimeUIFactory.CreateRect(
            "Name", row, new Vector2(0.15f, 0f), new Vector2(0.72f, 1f), Vector2.zero, Vector2.zero);
        RectTransform timeRect = RuntimeUIFactory.CreateRect(
            "Time", row, new Vector2(0.72f, 0f), new Vector2(0.98f, 1f), Vector2.zero, Vector2.zero);

        Image crown = null;
        Text rankText = RuntimeUIFactory.CreateText(rankRect, "#--", fontSize, RuntimeUIFactory.TextMuted, TextAnchor.MiddleLeft);
        if (podium)
        {
            rankText.text = "";
            crown = CreateCrown(row, new Vector2(0f, 0.5f), new Vector2(58f, 58f), new Vector2(46f, 0f), PodiumColors[index]);
        }

        leaderboardRows.Add(new LeaderboardRowView
        {
            root = row.gameObject,
            index = index,
            crown = crown,
            rank = rankText,
            name = RuntimeUIFactory.CreateText(nameRect, "---", fontSize, RuntimeUIFactory.TextLight, TextAnchor.MiddleLeft),
            time = RuntimeUIFactory.CreateText(timeRect, "--:--.--", podium ? 34 : 24, RuntimeUIFactory.TextLight, TextAnchor.MiddleRight)
        });
    }

    private void OpenLeaderboard()
    {
        if (leaderboardPanel == null) return;
        leaderboardPanel.SetActive(true);
        ShowLeaderboardGrid();
    }

    private void CloseLeaderboard()
    {
        if (leaderboardPanel != null)
            leaderboardPanel.SetActive(false);
    }

    /// <summary>GERİ / Esc: listedeysen kartlara döner, kartlardaysan paneli kapatır.</summary>
    private void LeaderboardBack()
    {
        if (leaderboardDetailView != null && leaderboardDetailView.activeSelf)
            ShowLeaderboardGrid();
        else
            CloseLeaderboard();
    }

    private void ShowLeaderboardGrid()
    {
        leaderboardDetailView.SetActive(false);
        leaderboardGridView.SetActive(true);
        if (leaderboardStatus != null) leaderboardStatus.text = "";
        RefreshLeaderboardGrid(false);
    }

    private void OpenLeaderboardLevel(int level)
    {
        leaderboardLevel = Mathf.Clamp(level, 1, LevelCatalog.LevelCount);
        leaderboardGridView.SetActive(false);
        leaderboardDetailView.SetActive(true);
        RefreshLeaderboard(false);
    }

    private void ChangeLeaderboardLevel(int delta)
    {
        leaderboardLevel = Mathf.Clamp(leaderboardLevel + delta, 1, LevelCatalog.LevelCount);
        RefreshLeaderboard(false);
    }

    // ----- Kart görünümü: her seviyenin sadece birincisi -----

    private void RefreshLeaderboardGrid(bool force)
    {
        for (int i = 0; i < leaderboardCards.Count; i++)
        {
            int level = i + 1;
            if (!force
                && leaderboardCache.TryGetValue(level, out LeaderboardService.Result cached)
                && Time.unscaledTime - leaderboardCacheTime[level] < LeaderboardCacheSeconds)
            {
                ApplyWinnerToCard(leaderboardCards[i], cached);
                continue;
            }

            SetCardLoading(leaderboardCards[i]);
            int requested = level;
            LeaderboardService.FetchLeaderboard(requested, result =>
            {
                leaderboardCache[requested] = result;
                leaderboardCacheTime[requested] = Time.unscaledTime;

                if (leaderboardPanel == null || !leaderboardPanel.activeSelf) return;
                if (requested - 1 < leaderboardCards.Count)
                    ApplyWinnerToCard(leaderboardCards[requested - 1], result);
            });
        }
    }

    private static void SetCardLoading(LeaderboardCardView card)
    {
        card.crown.gameObject.SetActive(false);
        card.winner.text = "...";
        card.winner.color = RuntimeUIFactory.TextMuted;
        card.time.text = "";
    }

    private static void ApplyWinnerToCard(LeaderboardCardView card, LeaderboardService.Result result)
    {
        bool hasWinner = result != null && result.success && result.entries.Count > 0;
        card.crown.gameObject.SetActive(hasWinner);

        if (hasWinner)
        {
            LeaderboardService.Entry first = result.entries[0];
            card.winner.text = first.displayName;
            card.winner.color = RuntimeUIFactory.Gold;
            card.time.text = LeaderboardService.FormatTime(first.timeMs);
        }
        else
        {
            card.winner.text = result != null && result.success ? "HENÜZ BİRİNCİ YOK" : "---";
            card.winner.color = RuntimeUIFactory.TextMuted;
            card.time.text = "";
        }
    }

    // ----- Liste görünümü: seçili seviyenin ilk 10'u -----

    private void RefreshLeaderboard(bool force)
    {
        if (leaderboardPanel == null || !leaderboardPanel.activeSelf) return;

        // Kart görünümündeyken YENİLE tüm kartları yeniler.
        if (leaderboardDetailView != null && !leaderboardDetailView.activeSelf)
        {
            RefreshLeaderboardGrid(force);
            return;
        }

        UpdateLeaderboardHeader();

        if (!force
            && leaderboardCache.TryGetValue(leaderboardLevel, out LeaderboardService.Result cached)
            && Time.unscaledTime - leaderboardCacheTime[leaderboardLevel] < LeaderboardCacheSeconds)
        {
            ApplyLeaderboardResult(cached);
            return;
        }

        SetLeaderboardLoading();

        int requestedLevel = leaderboardLevel;
        System.Action<LeaderboardService.Result> handleResult = result =>
        {
            leaderboardCache[requestedLevel] = result;
            leaderboardCacheTime[requestedLevel] = Time.unscaledTime;

            // Panel kapandıysa veya başka seviyeye geçildiyse UI'ya dokunma.
            if (leaderboardPanel == null || !leaderboardPanel.activeSelf || requestedLevel != leaderboardLevel
                || !leaderboardDetailView.activeSelf)
                return;

            ApplyLeaderboardResult(result);
        };

        if (requestedLevel == 0)
            LeaderboardService.FetchOverallLeaderboard(handleResult);
        else
            LeaderboardService.FetchLeaderboard(requestedLevel, handleResult);
    }

    private void UpdateLeaderboardHeader()
    {
        if (leaderboardLevel == 0)
        {
            if (leaderboardLevelLabel != null)
                leaderboardLevelLabel.text = "GENEL SKOR (OVERALL)";
            if (leaderboardSubtitle != null)
                leaderboardSubtitle.text = $"TÜM BÖLÜMLER TOPLAM SKORU  •  SENİN SKORUN: {SaveManager.OverallScore:N0}";
            return;
        }

        if (leaderboardLevelLabel != null)
            leaderboardLevelLabel.text = "SEVİYE " + leaderboardLevel.ToString("00");

        if (leaderboardSubtitle != null)
            leaderboardSubtitle.text =
                LevelCatalog.GetThemeName(leaderboardLevel) + "  •  " + LeaderboardService.GetLeaderboardName(leaderboardLevel);
    }

    private void SetLeaderboardLoading()
    {
        if (leaderboardStatus != null)
        {
            leaderboardStatus.text = "Liderlik tablosu yükleniyor...";
            leaderboardStatus.color = RuntimeUIFactory.TextMuted;
        }

        for (int i = 0; i < leaderboardRows.Count; i++)
            leaderboardRows[i].root.SetActive(false);

        SetOwnRank("-", "-");
    }

    private void ApplyLeaderboardResult(LeaderboardService.Result result)
    {
        if (result == null || !result.success)
        {
            string message = result != null && !string.IsNullOrEmpty(result.error)
                ? result.error
                : "Liderlik tablosu alınamadı.";

            if (leaderboardStatus != null)
            {
                leaderboardStatus.text = message + "  •  Oyun oynanmaya devam eder.";
                leaderboardStatus.color = new Color(1f, 0.58f, 0.58f);
            }

            for (int i = 0; i < leaderboardRows.Count; i++)
                leaderboardRows[i].root.SetActive(false);

            SetOwnRank("-", "-");
            return;
        }

        if (leaderboardStatus != null)
        {
            leaderboardStatus.text = result.entries.Count == 0
                ? "Bu bölümde henüz skor yok. İlk sen ol!"
                : "İlk " + result.entries.Count + " oyuncu gösteriliyor.";
            leaderboardStatus.color = RuntimeUIFactory.TextMuted;
        }

        for (int i = 0; i < leaderboardRows.Count; i++)
        {
            LeaderboardRowView row = leaderboardRows[i];
            bool hasEntry = i < result.entries.Count;
            row.root.SetActive(hasEntry);
            if (!hasEntry) continue;

            LeaderboardService.Entry entry = result.entries[i];
            row.rank.text = row.index < 3 ? "" : "#" + entry.rank;
            row.name.text = entry.displayName;
            if (leaderboardLevel == 0)
            {
                int pts = entry.score > 0 ? entry.score : entry.timeMs;
                row.time.text = $"{pts:N0} PUAN";
            }
            else
            {
                row.time.text = LeaderboardService.FormatTime(entry.timeMs);
            }
            ApplyRowStyle(row, entry);
        }

        if (result.localPlayer != null)
        {
            SetOwnRank("#" + result.localPlayer.rank, LeaderboardService.FormatTime(result.localPlayer.timeMs));
        }
        else
        {
            // Worker şu an yalnızca ilk 10'u döndürüyor; oyuncu ilk 10'da değilse
            // sunucudaki sırası bu API'den bilinemez (uydurmuyoruz).
            LevelSaveData saved = SaveManager.GetLevel(leaderboardLevel);
            string localBest = saved.HasBestTime
                ? LeaderboardService.FormatTime(Mathf.RoundToInt(saved.bestTimeSeconds * 1000f))
                : "-";
            SetOwnRank("İlk 10 dışında", localBest + " (yerel)");
        }
    }

    /// <summary>Satır rengi: ilk 3 altın/gümüş/bronz (taç rengi de aynı), oyuncunun kendisi yeşil.</summary>
    private static void ApplyRowStyle(LeaderboardRowView row, LeaderboardService.Entry entry)
    {
        Color color = RuntimeUIFactory.TextLight;
        if (row.index < PodiumColors.Length)
            color = PodiumColors[row.index];

        if (entry.isLocalPlayer)
            color = new Color(0.35f, 1f, 0.55f, 1f);

        row.rank.color = color;
        row.name.color = color;
        row.time.color = color;
    }

    private void SetOwnRank(string rank, string time)
    {
        if (leaderboardOwnText != null)
            leaderboardOwnText.text = "Sıralama: " + rank + "   •   Süre: " + time;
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

    private void LoadTutorial()
    {
        Time.timeScale = 1f;
        PlayerInputState.InputBlocked = false;
        PlayerInputState.ResetTouchInput();

        const string tutorialScene = "Tutorial";
        if (Application.CanStreamedLevelBeLoaded(tutorialScene))
        {
            SceneManager.LoadScene(tutorialScene);
            return;
        }

        Debug.LogError("[MainMenuUI] Tutorial sahnesi Build Settings'te bulunamadı.");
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
