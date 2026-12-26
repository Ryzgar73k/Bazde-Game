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
    private Text quitLabel;
    private bool quitConfirmArmed;
    private Coroutine quitConfirmCoroutine;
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
    private const float LeaderboardCacheSeconds = 180f;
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
    private Button characterSelectButton;
    private GameObject nameModalPanel;
    private GameObject characterSelectPanel;
    private bool characterSelectAllowCancel;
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
        CharacterSelectionManager.ApplySelectedCharacterToMainMenuShowcase();
        TrailScenery.Ensure();
        BuildUI();

        SaveManager.OnProgressChanged += HandleProgressChanged;
        PlayFabLoginManager.OnDisplayNameChanged += HandleDisplayNameChanged;
        CharacterSelectionManager.OnCharacterChanged += HandleCharacterChanged;
        Loc.OnLanguageChanged += HandleLanguageChanged;
        PlayFabLoginManager.EnsureInstance();
        RefreshSummary();
        RefreshLevelCards();
        RefreshProfileBadge();
        RefreshCharacterButton();

        if (!CharacterSelectionManager.HasSelectedThisSession)
        {
            OpenCharacterSelectModal(allowCancel: false);
        }
        else if (!PlayFabLoginManager.HasCustomDisplayName)
        {
            OpenPlayerNameModal(allowCancel: false);
        }
    }

    private void OnDestroy()
    {
        SaveManager.OnProgressChanged -= HandleProgressChanged;
        PlayFabLoginManager.OnDisplayNameChanged -= HandleDisplayNameChanged;
        CharacterSelectionManager.OnCharacterChanged -= HandleCharacterChanged;
        Loc.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged()
    {
        SaveManager.Save();
        // Menüde dil değişince arayüzü anında yeni dile çevirmek için sahneyi tazele.
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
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

    private void HandleCharacterChanged(CharacterId _)
    {
        RefreshCharacterButton();
    }

    private void RefreshCharacterButton()
    {
        if (characterSelectButton != null)
        {
            string charName = CharacterSelectionManager.GetDisplayName(CharacterSelectionManager.SelectedCharacter);
            RuntimeUIFactory.SetButtonLabel(characterSelectButton, Loc.T("Karakter") + "  •  " + charName);
        }
    }

    private void OpenCharacterSelectModal(bool allowCancel)
    {
        CancelQuitConfirm();
        if (characterSelectPanel != null) Destroy(characterSelectPanel);
        characterSelectAllowCancel = allowCancel;
        characterSelectPanel = CharacterSelectUI.Show(
            canvas.transform,
            allowCancel,
            onConfirmed: _ =>
            {
                characterSelectPanel = null;
                RefreshCharacterButton();
                if (!PlayFabLoginManager.HasCustomDisplayName)
                    OpenPlayerNameModal(allowCancel: false);
            },
            onCancelled: () =>
            {
                characterSelectPanel = null;
                RefreshCharacterButton();
            });
    }

    private void OpenPlayerNameModal(bool allowCancel)
    {
        CancelQuitConfirm();
        if (nameModalPanel != null) Destroy(nameModalPanel);
        nameModalPanel = PlayerNameModalUI.Show(
            canvas.transform,
            allowCancel,
            onSaved: _ => { nameModalPanel = null; RefreshProfileBadge(); },
            onCancelled: () => { nameModalPanel = null; });
    }

    private void Update()
    {
        if (characterSelectPanel != null)
        {
            if (characterSelectAllowCancel && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CharacterSelectionManager.ApplySelectedCharacterToMainMenuShowcase(playWave: false);
                Destroy(characterSelectPanel);
                characterSelectPanel = null;
                GameAudioManager.PlayUi(SoundId.UiBack);
            }
            return;
        }

        if (nameModalPanel != null)
            return;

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

        // Canlı 3D Zagros + BazdeHero sahnesi solda tamamen açık kalır;
        // sadece sağ şeride hafif yarı saydam okunurluk gradyanı eklenir.
        RectTransform scrimRect = RuntimeUIFactory.CreateRect(
            "RightReadabilityScrim", canvas.transform,
            new Vector2(0.45f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        var scrim = scrimRect.gameObject.AddComponent<RawImage>();
        scrim.texture = CreateRightScrimTexture();
        scrim.raycastTarget = false;

        // ---------- SOL ÜST: Büyük ve Güçlü Stilize BAZDE Logosu ----------
        Sprite logoSprite = RuntimeUIFactory.LoadUiSprite("ui_logo_bazde");
        if (logoSprite != null)
        {
            RectTransform logoRect = RuntimeUIFactory.CreateRect(
                "TitleLogo", canvas.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(880f, 318f),
                new Vector2(RuntimeUIFactory.SafeMarginX + 430f, -(RuntimeUIFactory.SafeMarginY + 138f)));
            var logoImg = logoRect.gameObject.AddComponent<Image>();
            logoImg.sprite = logoSprite;
            logoImg.preserveAspect = true;
            logoImg.raycastTarget = false;
        }
        else
        {
            RuntimeUIFactory.CreateLabel(
                "Title", canvas.transform, "BAZDE", 142, RuntimeUIFactory.Gold, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(720f, 148f),
                new Vector2(RuntimeUIFactory.SafeMarginX + 360f, -(RuntimeUIFactory.SafeMarginY + 68f)));
        }

        // ---------- KARAKTER ÜSTÜ: 3D Kahramanın Kafa Kemiğini Birebir Takip Eden İsim Rozeti ----------
        profileNameButton = RuntimeUIFactory.CreateButton(
            "ProfileNameButton", canvas.transform, "★ " + PlayFabLoginManager.CurrentDisplayName + "  ✎",
            new Vector2(0.5f, 0.5f), new Vector2(310f, 52f),
            new Vector2(-280f, 120f),
            UIButtonStyle.Secondary, () => OpenPlayerNameModal(allowCancel: true), 20);
        var tracker = profileNameButton.gameObject.AddComponent<MenuHeroNameplateTracker>();
        tracker.worldOffset = new Vector3(0f, 1.98f, 0f);
        tracker.UpdatePositionNow();

        // ---------- SAĞ SÜTUN: Eşit Aralıklı, Gereksiz Boşluksuz, Büyük & Ferah Menü Bloğu ----------
        const float btnW = 604f;
        const float stackX = -(RuntimeUIFactory.SafeMarginX + btnW * 0.5f); // -374px
        const float halfW = 294f;
        const float halfOffset = 155f; // (294 / 2) + 8px yarım boşluk -> toplam 604px

        Button continueButton = RuntimeUIFactory.CreateButton(
            "ContinueButton", canvas.transform, Loc.T("Oyna (Seviye 1)"), new Vector2(1f, 0.5f),
            new Vector2(btnW, 152f), new Vector2(stackX, 260f), UIButtonStyle.Primary,
            OnContinueClicked, 42);
        RuntimeUIFactory.AddButtonIcon(continueButton, "ui_icon_play", 42f, 16f, 34f);
        continueLabel = continueButton.GetComponentInChildren<Text>();

        Button levelSelectButton = RuntimeUIFactory.CreateButton(
            "LevelSelectButton", canvas.transform, Loc.T("Bölüm Seçimi"), new Vector2(1f, 0.5f),
            new Vector2(btnW, 124f), new Vector2(stackX, 100f), UIButtonStyle.Highlight,
            OpenLevelSelect, 36);
        RuntimeUIFactory.AddButtonIcon(levelSelectButton, "ui_icon_levels", 34f, 14f, 30f);

        Button tutorialButton = RuntimeUIFactory.CreateButton(
            "TutorialButton", canvas.transform, Loc.T("Eğitim"), new Vector2(1f, 0.5f),
            new Vector2(halfW, 122f), new Vector2(stackX - halfOffset, -45f), UIButtonStyle.Secondary,
            LoadTutorial, 32);
        RuntimeUIFactory.AddButtonIcon(tutorialButton, "ui_icon_tutorial", 32f, 10f, 20f);

        Button leaderboardButton = RuntimeUIFactory.CreateButton(
            "LeaderboardButton", canvas.transform, Loc.T("Liderlik"), new Vector2(1f, 0.5f),
            new Vector2(halfW, 122f), new Vector2(stackX + halfOffset, -45f), UIButtonStyle.Secondary,
            OpenLeaderboard, 32);
        RuntimeUIFactory.AddButtonIcon(leaderboardButton, "ui_icon_trophy", 32f, 10f, 20f);

        Button settingsButton = RuntimeUIFactory.CreateButton(
            "SettingsButton", canvas.transform, Loc.T("Ayarlar"), new Vector2(1f, 0.5f),
            new Vector2(halfW, 122f), new Vector2(stackX - halfOffset, -189f), UIButtonStyle.Secondary,
            OpenSettings, 32);
        RuntimeUIFactory.AddButtonIcon(settingsButton, "ui_icon_settings", 32f, 10f, 20f);

        Button quitBtn = RuntimeUIFactory.CreateButton(
            "QuitButton", canvas.transform, Loc.T("Çıkış"), new Vector2(1f, 0.5f),
            new Vector2(halfW, 122f), new Vector2(stackX + halfOffset, -189f), UIButtonStyle.Danger,
            QuitGame, 32);
        RuntimeUIFactory.AddButtonIcon(quitBtn, "ui_icon_quit", 32f, 10f, 20f);
        quitLabel = quitBtn != null ? quitBtn.GetComponentInChildren<Text>() : null;

        // ---------- SAĞ ALT: İlerleme Özeti (Menü bloğunun hemen altında, eşit ritimde, boşluksuz) ----------
        RectTransform summaryPill = RuntimeUIFactory.CreateRect(
            "SummaryPill", canvas.transform,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(btnW, 74f), new Vector2(stackX, -311f));
        RuntimeUIFactory.CreateHudPanel(summaryPill, 0.92f);

        summaryText = RuntimeUIFactory.CreateLabel(
            "Summary", summaryPill, "", 26, RuntimeUIFactory.TextLight, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(btnW - 32f, 48f), Vector2.zero);
        summaryText.resizeTextForBestFit = true;
        summaryText.resizeTextMinSize = 16;
        summaryText.resizeTextMaxSize = 26;

        // ---------- SOL ALT: Sadece Versiyon (Bölüm sayısı kaldırıldı) ----------
        RuntimeUIFactory.CreateLabel(
            "Version", canvas.transform, $"v{Application.version}", 20,
            RuntimeUIFactory.TextLight, TextAnchor.MiddleLeft,
            new Vector2(0f, 0f), new Vector2(200f, 32f),
            new Vector2(RuntimeUIFactory.SafeMarginX + 100f, RuntimeUIFactory.SafeMarginY + 16f));

        TrailRewards.Menu(canvas.transform,LoadLevel);

        // Sol alt sıra üstü: Karakter değiştirme butonu (Ryzgar / Berfyn)
        characterSelectButton = RuntimeUIFactory.CreateButton(
            "CharacterSelectButton", canvas.transform,
            Loc.T("Karakter") + "  •  " + CharacterSelectionManager.GetDisplayName(CharacterSelectionManager.SelectedCharacter),
            Vector2.zero, new Vector2(300f, 74f), new Vector2(211f, 226f),
            UIButtonStyle.Highlight, () => OpenCharacterSelectModal(allowCancel: true), 26);

        BuildLevelSelectPanel();
        BuildLeaderboardPanel();
    }

    private static Texture2D CreateRightScrimTexture()
    {
        const int w = 64;
        var tex = new Texture2D(w, 2, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        for (int x = 0; x < w; x++)
        {
            float t = (float)x / (w - 1);
            float alpha = Mathf.SmoothStep(0f, 0.62f, t);
            var col = new Color(0.05f, 0.08f, 0.16f, alpha);
            tex.SetPixel(x, 0, col);
            tex.SetPixel(x, 1, col);
        }
        tex.Apply();
        return tex;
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
        float overallTime = SaveManager.OverallTimeSeconds;

        string suns = available > 0 ? collected + "/" + available : collected.ToString();
        string overall = SaveManager.HasCompletedAllLevels && overallTime > 0f
            ? Loc.F("GENEL SÜRE: {0}", LevelCatalog.FormatTime(overallTime))
            : Loc.T("GENEL: TÜM LEVELLERİ BİTİR");
        if (summaryText != null)
            summaryText.text = Loc.F("{0}/{1} Bölüm    |    {2} Güneş    |    {3}",
                highest, LevelCatalog.LevelCount, suns, overall);

        if (continueLabel != null)
        {
            bool fresh = SaveManager.CompletedLevelCount == 0 && highest <= 1;
            continueLabel.text = fresh
                ? Loc.T("Oyna (Seviye 1)")
                : Loc.F("Devam Et (Seviye {0})", highest);
        }
    }

    private void OnContinueClicked()
    {
        CancelQuitConfirm();
        LoadLevel(SaveManager.GetContinueLevel());
    }

    private void OpenSettings()
    {
        CancelQuitConfirm();
        if (settingsPanel != null) return;
        settingsPanel = SettingsPanelUI.Show(canvas.transform, () => settingsPanel = null);
    }

    private void CancelQuitConfirm()
    {
        if (!quitConfirmArmed) return;
        quitConfirmArmed = false;
        if (quitConfirmCoroutine != null)
        {
            StopCoroutine(quitConfirmCoroutine);
            quitConfirmCoroutine = null;
        }
        if (quitLabel != null) quitLabel.text = Loc.T("Çıkış");
        MenuQuitTrapSequence.SetArmedShake(false);
    }

    private System.Collections.IEnumerator ResetQuitConfirmAfterDelay(float seconds)
    {
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        quitConfirmCoroutine = null;
        CancelQuitConfirm();
    }

    private void QuitGame()
    {
        // Mobil ve masaüstü uyumlu çift dokunuşlu çıkış onayı:
        // 1. dokunuşta zemin titremeye başlar, karakter Panic animasyonuna geçer ve buton "Emin misin?" olur.
        if (!quitConfirmArmed)
        {
            quitConfirmArmed = true;
            if (quitLabel != null) quitLabel.text = Loc.T("Emin misin?");
            MenuQuitTrapSequence.SetArmedShake(true);
            GameAudioManager.PlaySfx(SoundId.UiBack);
            if (quitConfirmCoroutine != null) StopCoroutine(quitConfirmCoroutine);
            quitConfirmCoroutine = StartCoroutine(ResetQuitConfirmAfterDelay(3.5f));
            return;
        }

        quitConfirmArmed = false;
        if (quitConfirmCoroutine != null)
        {
            StopCoroutine(quitConfirmCoroutine);
            quitConfirmCoroutine = null;
        }

        System.Action exitNow = () =>
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        };

        // 2. dokunuşta adayı titretip düşüren çıkış sekansını oynat; yoksa direkt çık.
        if (!MenuQuitTrapSequence.TryStart(exitNow))
            exitNow();
    }

    // ---------------------------------------------------------------- Seviye seçimi

    private void BuildLevelSelectPanel()
    {
        RectTransform overlay = RuntimeUIFactory.CreateRect(
            "LevelSelectPanel", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RuntimeUIFactory.CreateImage(overlay, new Color(0.015f, 0.02f, 0.04f, 0.90f), false, true);

        RectTransform card = RuntimeUIFactory.CreateRect(
            "LevelSelectCard", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(1720f, 920f), Vector2.zero);
        RuntimeUIFactory.CreateImage(card, RuntimeUIFactory.PanelColor, true, true);

        RuntimeUIFactory.CreateLabel(
            "Title", card, Loc.T("Bölüm Seçimi"), 46, RuntimeUIFactory.TextLight, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(640f, 54f), new Vector2(374f, -52f));

        RuntimeUIFactory.CreateLabel(
            "Subtitle", card, Loc.T("Bir bölüm seç ve Zagros macerasına devam et"), 22,
            RuntimeUIFactory.TextMuted, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(820f, 32f), new Vector2(464f, -98f));

        RectTransform gridRect = RuntimeUIFactory.CreateRect(
            "LevelGrid", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(1636f, 648f), new Vector2(0f, -12f));

        var grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(394f, 204f);
        grid.spacing = new Vector2(20f, 18f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.MiddleCenter;

        for (int level = 1; level <= LevelCatalog.LevelCount; level++)
            levelCards.Add(CreateLevelCard(gridRect, level));

        RuntimeUIFactory.CreateButton(
            "BackButton", card, Loc.T("Geri"), new Vector2(0.5f, 0f), new Vector2(380f, 70f),
            new Vector2(0f, 54f), UIButtonStyle.Secondary, CloseLevelSelect, 28);

        levelPanel = overlay.gameObject;
        levelPanel.SetActive(false);
    }

    private LevelCardView CreateLevelCard(Transform parent, int level)
    {
        RectTransform card = RuntimeUIFactory.CreateRect(
            "LevelCard_" + level, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image image = RuntimeUIFactory.CreateSubCard(card, 0.96f, true);

        var preview=Resources.Load<Texture2D>("TrailCards/Level"+level);
        if(preview){
            var photo=RuntimeUIFactory.CreateRect("Preview",card,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            photo.offsetMin=new Vector2(10,9);photo.offsetMax=new Vector2(-10,-9);
            var picture=photo.gameObject.AddComponent<RawImage>();
            picture.texture=preview;picture.color=new Color(1,1,1,SaveManager.IsLevelUnlocked(level)?.39f:.12f);picture.raycastTarget=false;
            var tint=RuntimeUIFactory.CreateRect("Tint",photo,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            RuntimeUIFactory.CreateImage(tint,new Color(.01f,.04f,.09f,.44f),false,false);
        }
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

        // Büyük, yüksek okunaklı sola hizalı modern kart hiyerarşisi
        Text number = RuntimeUIFactory.CreateLabel(
            "Number", card, level.ToString("00"), 42, RuntimeUIFactory.Gold, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(120f, 48f), new Vector2(88f, -40f));

        Text status = RuntimeUIFactory.CreateLabel(
            "Status", card, Loc.T("Açık"), 19, RuntimeUIFactory.Gold, TextAnchor.MiddleRight,
            new Vector2(1f, 1f), new Vector2(210f, 30f), new Vector2(-128f, -40f));

        Text theme = RuntimeUIFactory.CreateLabel(
            "Theme", card, LevelCatalog.GetThemeName(level), 22, RuntimeUIFactory.TextLight,
            TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(342f, 48f), new Vector2(199f, -96f));
        theme.horizontalOverflow = HorizontalWrapMode.Wrap;
        theme.verticalOverflow = VerticalWrapMode.Truncate;
        theme.resizeTextForBestFit = true;
        theme.resizeTextMinSize = 16;
        theme.resizeTextMaxSize = 22;
        theme.lineSpacing = 1.0f;

        Text bestTime = RuntimeUIFactory.CreateLabel(
            "BestTime", card, Loc.T("EN İYİ: --:--.-"), 19, RuntimeUIFactory.TextMuted, TextAnchor.MiddleLeft,
            new Vector2(0f, 0f), new Vector2(342f, 28f), new Vector2(199f, 54f));

        Text sunScore = RuntimeUIFactory.CreateLabel(
            "SunScore", card, Loc.T("GÜNEŞ -  •  SKOR -"), 19, RuntimeUIFactory.TextMuted, TextAnchor.MiddleLeft,
            new Vector2(0f, 0f), new Vector2(342f, 28f), new Vector2(199f, 26f));

        RectTransform badgeRect = RuntimeUIFactory.CreateRect(
            "CompletedBadge", card, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(7f, 168f), new Vector2(13f, -102f));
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
            view.status.text = !unlocked ? Loc.T("KİLİTLİ") : (save.completed ? Loc.T("TAMAMLANDI") : Loc.T("Açık"));
            string medal=TrailRun.Medal(level);
            if(save.completed && medal!="") view.status.text=medal;
            view.status.color = !unlocked
                ? new Color(0.78f, 0.34f, 0.34f)
                : (save.completed ? RuntimeUIFactory.Green : RuntimeUIFactory.Gold);

            view.bestTime.text = save.HasBestTime
                ? Loc.F("EN İYİ: {0}", LevelCatalog.FormatTime(save.bestTimeSeconds))
                : Loc.T("EN İYİ: --:--.-");
            view.bestTime.color = unlocked ? RuntimeUIFactory.TextMuted : new Color(0.34f, 0.36f, 0.44f);

            string suns = save.totalSunsInLevel > 0
                ? Loc.F("GÜNEŞ {0}/{1}", save.bestSunsCollected, save.totalSunsInLevel)
                : Loc.T("GÜNEŞ -");
            string score = save.bestScore > 0 ? Loc.F("SKOR {0}", save.bestScore) : Loc.T("SKOR -");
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
            new Vector2(1720f, 920f), Vector2.zero);
        RuntimeUIFactory.CreateImage(card, RuntimeUIFactory.PanelColor, true, true);

        RuntimeUIFactory.CreateLabel(
            "Title", card, Loc.T("Liderlik Tablosu"), 46, RuntimeUIFactory.TextLight, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(640f, 54f), new Vector2(374f, -52f));

        RuntimeUIFactory.CreateButton(
            "OverallLeaderboardButton", card, Loc.T("★ Genel Sıralama"),
            new Vector2(1f, 1f), new Vector2(300f, 64f), new Vector2(-204f, -56f),
            UIButtonStyle.Highlight, () =>
            {
                LeaderboardService.CancelPendingBackgroundFetches();
                leaderboardLevel = 0;
                if (leaderboardGridView != null) leaderboardGridView.SetActive(false);
                if (leaderboardDetailView != null) leaderboardDetailView.SetActive(true);
                RefreshLeaderboard(true);
            }, 24);

        // ---------- Görünüm 1: seviye kartları (4x3 büyük yatay kartlar) ----------
        RectTransform gridView = RuntimeUIFactory.CreateRect(
            "GridView", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        RuntimeUIFactory.CreateLabel(
            "GridSubtitle", gridView, Loc.T("Bir bölüm seç ve ilk 10 oyuncuyu gör"), 21,
            RuntimeUIFactory.TextMuted, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(820f, 30f), new Vector2(464f, -98f));

        RectTransform gridRect = RuntimeUIFactory.CreateRect(
            "LeaderboardGrid", gridView, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(1636f, 648f), new Vector2(0f, -12f));

        var grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(394f, 204f);
        grid.spacing = new Vector2(20f, 18f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.MiddleCenter;

        leaderboardCards.Clear();
        for (int level = 1; level <= LevelCatalog.LevelCount; level++)
            leaderboardCards.Add(CreateLeaderboardLevelCard(gridRect, level));

        // ---------- Görünüm 2: seçili seviyenin listesi ----------
        RectTransform detail = RuntimeUIFactory.CreateRect(
            "DetailView", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        leaderboardSubtitle = RuntimeUIFactory.CreateLabel(
            "Subtitle", detail, "", 17, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(1000f, 28f), new Vector2(0f, -94f));

        RuntimeUIFactory.CreateButton(
            "PrevLevelButton", detail, "◀", new Vector2(0.5f, 1f), new Vector2(68f, 52f),
            new Vector2(-240f, -138f), UIButtonStyle.Secondary, () => ChangeLeaderboardLevel(-1), 26);

        leaderboardLevelLabel = RuntimeUIFactory.CreateLabel(
            "LevelLabel", detail, Loc.F("SEVİYE {0:00}", 1), 30, RuntimeUIFactory.TextLight, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(400f, 52f), new Vector2(0f, -138f));
        leaderboardLevelLabel.resizeTextForBestFit = true;
        leaderboardLevelLabel.resizeTextMinSize = 18;
        leaderboardLevelLabel.resizeTextMaxSize = 30;

        RuntimeUIFactory.CreateButton(
            "NextLevelButton", detail, "▶", new Vector2(0.5f, 1f), new Vector2(68f, 52f),
            new Vector2(240f, -138f), UIButtonStyle.Secondary, () => ChangeLeaderboardLevel(1), 26);

        // İlk 3: büyük font + taç. Kalan 7: kompakt satırlar.
        float[] rowY = new float[10];
        rowY[0] = -212f; rowY[1] = -282f; rowY[2] = -352f;
        for (int i = 3; i < 10; i++) rowY[i] = -418f - (i - 3) * 40f;
        for (int i = 0; i < 10; i++)
            CreateLeaderboardRow(detail, i, rowY[i]);

        RectTransform ownBox = RuntimeUIFactory.CreateRect(
            "OwnRankBox", detail, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(920f, 64f), new Vector2(0f, -736f));
        RuntimeUIFactory.CreateSubCard(ownBox, 0.96f, false);

        RuntimeUIFactory.CreateLabel(
            "OwnRankTitle", ownBox, Loc.T("SENİN DERECEN"), 16, RuntimeUIFactory.Gold, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(420f, 24f), new Vector2(232f, -16f));

        leaderboardOwnText = RuntimeUIFactory.CreateLabel(
            "OwnRankValue", ownBox, Loc.T("Sıralama: -   •   Süre: --:--.--"), 20, RuntimeUIFactory.TextLight,
            TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(870f, 28f), new Vector2(457f, 18f));

        leaderboardStatus = RuntimeUIFactory.CreateLabel(
            "Status", card, "", 17, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(980f, 28f), new Vector2(0f, -792f));

        // ---------- Ortak alt butonlar ----------
        RuntimeUIFactory.CreateButton(
            "RefreshButton", card, Loc.T("YENİLE"), new Vector2(0.5f, 0f), new Vector2(290f, 60f),
            new Vector2(-164f, 54f), UIButtonStyle.Secondary, () => RefreshLeaderboard(true), 23);

        RuntimeUIFactory.CreateButton(
            "BackButton", card, Loc.T("Geri"), new Vector2(0.5f, 0f), new Vector2(290f, 60f),
            new Vector2(164f, 54f), UIButtonStyle.Secondary, LeaderboardBack, 23);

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
        Image image = RuntimeUIFactory.CreateSubCard(card, 0.96f, true);

        var preview=Resources.Load<Texture2D>("TrailCards/Level"+level);
        if(preview){
            var photo=RuntimeUIFactory.CreateRect("Preview",card,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            photo.offsetMin=new Vector2(10,9);photo.offsetMax=new Vector2(-10,-9);
            var picture=photo.gameObject.AddComponent<RawImage>();
            picture.texture=preview;picture.color=new Color(1,1,1,SaveManager.IsLevelUnlocked(level)?.39f:.12f);picture.raycastTarget=false;
            var tint=RuntimeUIFactory.CreateRect("Tint",photo,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            RuntimeUIFactory.CreateImage(tint,new Color(.01f,.04f,.09f,.44f),false,false);
        }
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
            "Number", card, level.ToString("00"), 34, RuntimeUIFactory.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(280f, 40f), new Vector2(0f, -30f));

        Text theme = RuntimeUIFactory.CreateLabel(
            "Theme", card, LevelCatalog.GetThemeName(level), 16, RuntimeUIFactory.TextLight,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(336f, 34f), new Vector2(0f, -66f));
        theme.horizontalOverflow = HorizontalWrapMode.Wrap;
        theme.verticalOverflow = VerticalWrapMode.Truncate;
        theme.resizeTextForBestFit = true;
        theme.resizeTextMinSize = 12;
        theme.resizeTextMaxSize = 16;
        theme.lineSpacing = 0.92f;

        Image crown = CreateCrown(card, new Vector2(0.5f, 1f), new Vector2(30f, 30f), new Vector2(0f, -100f),
            PodiumColors[0]);
        crown.gameObject.SetActive(false);

        Text winner = RuntimeUIFactory.CreateLabel(
            "Winner", card, "---", 20, RuntimeUIFactory.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(330f, 26f), new Vector2(0f, -132f));
        winner.resizeTextForBestFit = true;
        winner.resizeTextMinSize = 14;
        winner.resizeTextMaxSize = 20;

        Text time = RuntimeUIFactory.CreateLabel(
            "WinnerTime", card, "", 15, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(330f, 22f), new Vector2(0f, -160f));

        return new LeaderboardCardView { winner = winner, time = time, crown = crown };
    }

    private void CreateLeaderboardRow(Transform parent, int index, float y)
    {
        bool podium = index < 3;
        float height = podium ? 62f : 36f;
        int fontSize = podium ? 32 : 22;

        RectTransform row = RuntimeUIFactory.CreateRect(
            "Row_" + index, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(920f, height), new Vector2(0f, y));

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
        CancelQuitConfirm();
        if (leaderboardPanel == null) return;
        leaderboardPanel.SetActive(true);
        ShowLeaderboardGrid();
    }

    private void CloseLeaderboard()
    {
        LeaderboardService.CancelPendingBackgroundFetches();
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
        LeaderboardService.CancelPendingBackgroundFetches();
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
                if (result != null && result.success)
                {
                    leaderboardCache[requested] = result;
                    leaderboardCacheTime[requested] = Time.unscaledTime;
                }

                if (leaderboardPanel == null || !leaderboardPanel.activeSelf) return;
                if (requested - 1 < leaderboardCards.Count)
                    ApplyWinnerToCard(leaderboardCards[requested - 1], result);
            }, highPriority: false);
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
            card.winner.text = result != null && result.success ? Loc.T("HENÜZ BİRİNCİ YOK") : "---";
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
            if (result != null && result.success)
            {
                leaderboardCache[requestedLevel] = result;
                leaderboardCacheTime[requestedLevel] = Time.unscaledTime;
            }

            // Panel kapandıysa veya başka seviyeye geçildiyse UI'ya dokunma.
            if (leaderboardPanel == null || !leaderboardPanel.activeSelf || requestedLevel != leaderboardLevel
                || !leaderboardDetailView.activeSelf)
                return;

            ApplyLeaderboardResult(result);
        };

        if (requestedLevel == 0)
            LeaderboardService.FetchOverallLeaderboard(handleResult, highPriority: true);
        else
            LeaderboardService.FetchLeaderboard(requestedLevel, handleResult, highPriority: true);
    }

    private void UpdateLeaderboardHeader()
    {
        if (leaderboardLevel == 0)
        {
            if (leaderboardLevelLabel != null)
                leaderboardLevelLabel.text = Loc.T("GENEL SIRALAMA (TOPLAM SÜRE)");
            if (leaderboardSubtitle != null)
            {
                float overallTime = SaveManager.OverallTimeSeconds;
                leaderboardSubtitle.text = SaveManager.HasCompletedAllLevels && overallTime > 0f
                    ? Loc.F("TÜM BÖLÜMLER TOPLAM SÜRESİ  •  SENİN TOPLAM SÜREN: {0}", LevelCatalog.FormatTime(overallTime))
                    : Loc.T("Bütün levelleri bitir, sonra sıralamaya gir!");
            }
            return;
        }

        if (leaderboardLevelLabel != null)
            leaderboardLevelLabel.text = Loc.F("SEVİYE {0:00}", leaderboardLevel);

        if (leaderboardSubtitle != null)
            leaderboardSubtitle.text =
                LevelCatalog.GetThemeName(leaderboardLevel) + "  •  " + LeaderboardService.GetLeaderboardName(leaderboardLevel);
    }

    private void SetLeaderboardLoading()
    {
        if (leaderboardStatus != null)
        {
            leaderboardStatus.text = Loc.T("Liderlik tablosu yükleniyor...");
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
                : Loc.T("Liderlik tablosu alınamadı.");

            if (leaderboardStatus != null)
            {
                leaderboardStatus.text = message;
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
                ? Loc.T("Bu bölümde henüz skor yok. İlk sen ol!")
                : Loc.F("İlk {0} oyuncu gösteriliyor.", result.entries.Count);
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
                // Genel sıralama toplam süreye göre (düşük olan iyi) sıralanır.
                int overallMs = entry.timeMs > 0 ? entry.timeMs : entry.score;
                row.time.text = LeaderboardService.FormatTime(overallMs);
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
        else if (leaderboardLevel == 0)
        {
            if (!SaveManager.HasCompletedAllLevels)
            {
                SetOwnRank("-", Loc.T("Tüm levelleri bitir"));
            }
            else
            {
                float overallTime = SaveManager.OverallTimeSeconds;
                string localOverall = overallTime > 0f
                    ? LevelCatalog.FormatTime(overallTime)
                    : "-";
                SetOwnRank(Loc.T("İlk 10 dışında"), localOverall + " (yerel)");
            }
        }
        else
        {
            // Worker şu an yalnızca ilk 10'u döndürüyor; oyuncu ilk 10'da değilse
            // sunucudaki sırası bu API'den bilinemez (uydurmuyoruz).
            LevelSaveData saved = SaveManager.GetLevel(leaderboardLevel);
            string localBest = saved.HasBestEffectiveTime
                ? LeaderboardService.FormatTime(Mathf.RoundToInt(saved.bestEffectiveTimeSeconds * 1000f))
                : (saved.HasBestTime
                    ? LeaderboardService.FormatTime(Mathf.RoundToInt(saved.bestTimeSeconds * 1000f))
                    : "-");
            SetOwnRank(Loc.T("İlk 10 dışında"), localBest + " (yerel)");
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
            leaderboardOwnText.text = Loc.F("Sıralama: {0}   •   Süre: {1}", rank, time);
    }

    private void OpenLevelSelect()
    {
        CancelQuitConfirm();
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
        CancelQuitConfirm();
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
