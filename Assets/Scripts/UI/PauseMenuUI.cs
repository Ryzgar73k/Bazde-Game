using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Oyun içi duraklatma menüsü. Level sahnelerinde kendini otomatik kurar;
/// ESC / Android geri tuşu ve sağ üstteki pause butonu ile açılır.
/// </summary>
public class PauseMenuUI : MonoBehaviour
{
    public static PauseMenuUI Instance { get; private set; }
    public static bool IsPaused => Instance != null && Instance.isPaused;

    private bool isPrimary;
    private bool isPaused;
    private Canvas canvas;
    private GameObject pauseButtonGO;
    private GameObject panelGO;
    private GameObject settingsGO;
    private MobileControlsUI mobileControls;
    private bool mobileControlsWereActive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        TryCreateForActiveScene();
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Sahne geçişlerinde asla 0 timeScale bırakma.
        Time.timeScale = 1f;
        PlayerInputState.InputBlocked = false;
        PlayerInputState.ResetTouchInput();
        TryCreateForActiveScene();
    }

    private static void TryCreateForActiveScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!LevelCatalog.IsGameplayScene(activeScene.name)) return;
        if (Object.FindAnyObjectByType<PauseMenuUI>() != null) return;

        var go = new GameObject("PauseMenuUI");
        go.AddComponent<PauseMenuUI>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        isPrimary = true;

        Time.timeScale = 1f;
        PlayerInputState.InputBlocked = false;
        PlayerInputState.ResetTouchInput();

        BuildUI();
        Loc.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDestroy()
    {
        if (!isPrimary) return;
        Loc.OnLanguageChanged -= HandleLanguageChanged;

        if (Instance == this) Instance = null;
        isPaused = false;
        Time.timeScale = 1f;
        PlayerInputState.InputBlocked = false;
        PlayerInputState.ResetTouchInput();
    }

    private void Update()
    {
        if (VictoryUI.IsAnyVictoryVisible)
        {
            if (settingsGO != null) CloseSettings();
            if (isPaused) Resume();
            if (pauseButtonGO != null && pauseButtonGO.activeSelf)
                pauseButtonGO.SetActive(false);
            return;
        }

        if (pauseButtonGO != null && pauseButtonGO.activeSelf == isPaused)
            pauseButtonGO.SetActive(!isPaused);

        bool togglePressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        if (!togglePressed && Gamepad.current != null)
            togglePressed = Gamepad.current.startButton.wasPressedThisFrame;

        if (!togglePressed) return;

        if (settingsGO != null)
        {
            CloseSettings();
            return;
        }

        TogglePause();
    }

    public void TogglePause()
    {
        if (isPaused) Resume();
        else Pause();
    }

    public void Pause()
    {
        if (isPaused) return;

        isPaused = true;
        Time.timeScale = 0f;
        PlayerInputState.InputBlocked = true;
        PlayerInputState.ResetTouchInput();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        mobileControls = Object.FindAnyObjectByType<MobileControlsUI>();
        mobileControlsWereActive = mobileControls != null && mobileControls.gameObject.activeSelf;
        if (mobileControls != null)
            mobileControls.gameObject.SetActive(false);

        if (pauseButtonGO != null) pauseButtonGO.SetActive(false);
        if (panelGO != null) panelGO.SetActive(true);
    }

    public void Resume()
    {
        if (!isPaused) return;

        isPaused = false;
        Time.timeScale = 1f;
        PlayerInputState.InputBlocked = false;
        PlayerInputState.ResetTouchInput();

        if (panelGO != null) panelGO.SetActive(false);
        if (pauseButtonGO != null) pauseButtonGO.SetActive(true);

        if (mobileControls != null && mobileControlsWereActive && !VictoryUI.IsAnyVictoryVisible)
            mobileControls.gameObject.SetActive(true);
        mobileControls = null;

        if (!Application.isMobilePlatform && !VictoryUI.IsAnyVictoryVisible)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void RestartLevel()
    {
        CloseSettings();
        Time.timeScale = 1f;
        isPaused = false;
        PlayerInputState.InputBlocked = false;
        PlayerInputState.ResetTouchInput();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void GoToMainMenu()
    {
        CloseSettings();
        Time.timeScale = 1f;
        isPaused = false;
        PlayerInputState.InputBlocked = false;
        PlayerInputState.ResetTouchInput();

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

    private void OpenSettings()
    {
        if (settingsGO != null) return;
        settingsGO = SettingsPanelUI.Show(canvas.transform, () => settingsGO = null, allowResetProgress: false);
    }

    private void CloseSettings()
    {
        if (settingsGO == null) return;
        SaveManager.Save();
        Destroy(settingsGO);
        settingsGO = null;
    }

    private void HandleLanguageChanged()
    {
        // Açık arayüzü yeni dilde yeniden kur (duraklatma durumu korunur).
        if (canvas != null) Destroy(canvas.gameObject);
        settingsGO = null;
        BuildUI();
        if (panelGO != null) panelGO.SetActive(isPaused);
        if (pauseButtonGO != null) pauseButtonGO.SetActive(!isPaused);
    }

    private void BuildUI()
    {
        RuntimeUIFactory.EnsureEventSystem();

        canvas = RuntimeUIFactory.CreateCanvas("PauseCanvas", transform, 400);

        // Sağ üstte, kutusuz HUD ile uyumlu ince dairesel pause butonu.
        RectTransform pauseRect = RuntimeUIFactory.CreateRect(
            "PauseButton", canvas.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(74f, 74f), new Vector2(-72f, -52f));

        Image pauseImage = pauseRect.gameObject.AddComponent<Image>();
        pauseImage.sprite = RuntimeUIFactory.CircleSprite();
        pauseImage.color = new Color(0.10f, 0.14f, 0.22f, 0.68f);
        pauseImage.raycastTarget = true;

        Shadow pauseShadow = pauseRect.gameObject.AddComponent<Shadow>();
        pauseShadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        pauseShadow.effectDistance = new Vector2(0f, -3f);

        var pauseButton = pauseRect.gameObject.AddComponent<Button>();
        pauseButton.targetGraphic = pauseImage;

        ColorBlock pauseColors = pauseButton.colors;
        pauseColors.normalColor = Color.white;
        pauseColors.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
        pauseColors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        pauseButton.colors = pauseColors;
        pauseButton.onClick.AddListener(TogglePause);

        pauseRect.gameObject.AddComponent<UIButtonJuice>();

        RectTransform pauseLabelRect = RuntimeUIFactory.CreateRect(
            "Label", pauseRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RuntimeUIFactory.CreateText(
            pauseLabelRect, "II", 28, RuntimeUIFactory.TextLight, TextAnchor.MiddleCenter);

        pauseButtonGO = pauseRect.gameObject;

        // Tam ekran karartma + panel.
        RectTransform overlay = RuntimeUIFactory.CreateRect(
            "PausePanel", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RuntimeUIFactory.CreateImage(overlay, new Color(0f, 0f, 0f, 0.72f), false, true);

        // Geniş yatay kart: büyük ve başparmak dostu.
        RectTransform card = RuntimeUIFactory.CreateRect(
            "PauseCard", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(960f, 560f), Vector2.zero);
        RuntimeUIFactory.CreateImage(card, RuntimeUIFactory.PanelColor, true, true);

        RuntimeUIFactory.CreateLabel(
            "Title", card, Loc.T("Duraklatıldı"), 48, RuntimeUIFactory.TextLight, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(820f, 60f), new Vector2(0f, -56f));

        LevelCatalog.TryParseLevelNumber(SceneManager.GetActiveScene().name, out int levelNumber);
        string subtitle = levelNumber > 0
            ? Loc.F("Seviye {0}  |  {1}", levelNumber, LevelCatalog.GetThemeName(levelNumber))
            : Loc.T("Oyun Duraklatıldı");
        RuntimeUIFactory.CreateLabel(
            "Subtitle", card, subtitle, 22, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(820f, 34f), new Vector2(0f, -108f));

        // Row 1 — Primary CTA (tam genişlik).
        RuntimeUIFactory.CreateButton(
            "ResumeButton", card, Loc.T("▶  Devam Et"), new Vector2(0.5f, 1f), new Vector2(780f, 92f),
            new Vector2(0f, -214f), UIButtonStyle.Primary, () => Resume(), 34);

        // Row 2 — 2 sütunlu ikili (24px boşluk, her biri 378x78).
        RuntimeUIFactory.CreateButton(
            "RestartButton", card, Loc.T("Yeniden Başlat"), new Vector2(0.5f, 1f), new Vector2(378f, 78f),
            new Vector2(-201f, -320f), UIButtonStyle.Secondary, () => RestartLevel(), 27);

        RuntimeUIFactory.CreateButton(
            "SettingsButton", card, Loc.T("Ayarlar"), new Vector2(0.5f, 1f), new Vector2(378f, 78f),
            new Vector2(201f, -320f), UIButtonStyle.Secondary, () => OpenSettings(), 27);

        // Row 3 — Danger.
        RuntimeUIFactory.CreateButton(
            "MainMenuButton", card, Loc.T("Ana Menü"), new Vector2(0.5f, 1f), new Vector2(480f, 74f),
            new Vector2(0f, -420f), UIButtonStyle.Danger, () => GoToMainMenu(), 27);

        RuntimeUIFactory.CreateLabel(
            "Hint", card, Loc.T("ESC / Geri: Devam Et"), 18, RuntimeUIFactory.TextMuted, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(760f, 30f), new Vector2(0f, 36f));

        panelGO = overlay.gameObject;
        panelGO.SetActive(false);
    }
}
