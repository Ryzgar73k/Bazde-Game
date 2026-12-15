using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Zagros Low-Poly stilize parkur HUD'u: süre, aktif checkpoint, ikonlu güneş sayacı,
/// güneş toplama animasyonu (+1 pop-up + ikon zıplaması) ve bildirim banner'ı.
/// </summary>
public class LevelHUD : MonoBehaviour
{
    public static LevelHUD Instance { get; private set; }

    public string levelLabel = "LEVEL 4";

    public int CollectedSuns { get; private set; }
    public int TotalSuns { get; private set; }
    public int DeathCount { get; private set; }

    private static readonly Color DefaultToastColor = new Color(0.45f, 1f, 0.62f);
    private static readonly Color GoldToastColor = new Color(1f, 0.88f, 0.28f);
    private static readonly Color DeathToastColor = new Color(1f, 0.44f, 0.44f);

    private int totalCheckpoints;
    private int activeCheckpointIndex;
    private float elapsedTime;

    private GameObject canvasGO;
    private Text timerText;
    private Text checkpointText;
    private Text collectibleText;
    private RectTransform sunBadgeRect;
    private RectTransform sunIconRect;
    private Text toastText;
    private CanvasGroup toastGroup;
    private Coroutine toastRoutine;
    private Coroutine sunPunchRoutine;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        var items = FindObjectsByType<CollectibleItem>();
        TotalSuns = items.Length;
        totalCheckpoints = FindObjectsByType<Checkpoint>().Length;

        if (RespawnManager.Instance != null)
        {
            RespawnManager.Instance.OnCheckpointChanged += HandleCheckpointChanged;
            RespawnManager.Instance.OnPlayerDied += HandlePlayerDied;
            DeathCount = RespawnManager.Instance.DeathCount;
        }

        if (string.IsNullOrEmpty(levelLabel))
            levelLabel = SceneManager.GetActiveScene().name.ToUpperInvariant();

        BuildUI();
        RefreshText();
    }

    void OnDestroy()
    {
        if (RespawnManager.Instance != null)
        {
            RespawnManager.Instance.OnCheckpointChanged -= HandleCheckpointChanged;
            RespawnManager.Instance.OnPlayerDied -= HandlePlayerDied;
        }
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (VictoryUI.IsAnyVictoryVisible)
        {
            if (canvasGO != null && canvasGO.activeSelf) canvasGO.SetActive(false);
            return;
        }

        elapsedTime += Time.deltaTime;
        if (timerText != null)
        {
            int min = Mathf.FloorToInt(elapsedTime / 60f);
            float sec = elapsedTime % 60f;
            timerText.text = string.Format("{0:00}:{1:00.0}", min, sec);
        }
    }

    public void NotifyCollected(CollectibleItem item)
    {
        if (item == null) return;
        CollectedSuns++;
        RefreshText();

        bool allCollected = TotalSuns > 0 && CollectedSuns >= TotalSuns;
        string msg = allCollected
            ? $"TÜM GÜNEŞLER TOPLANDI! ({CollectedSuns}/{TotalSuns})"
            : $"GÜNEŞ TOPLANDI! ({CollectedSuns}/{TotalSuns})";
        ShowToast(msg, allCollected ? 2.4f : 1.7f, GoldToastColor);

        if (sunPunchRoutine != null) StopCoroutine(sunPunchRoutine);
        sunPunchRoutine = StartCoroutine(SunPunchRoutine());
        StartCoroutine(SpawnFloatingPickupRoutine(allCollected ? "★ TÜM GÜNEŞLER! ★" : "+1 GÜNEŞ"));
    }

    private void HandleCheckpointChanged(Checkpoint cp)
    {
        if (cp == null) return;
        activeCheckpointIndex = Mathf.Max(activeCheckpointIndex, cp.checkpointIndex);
        RefreshText();
        ShowToast($"CHECKPOINT {cp.checkpointIndex} ALINDI!", 1.8f, DefaultToastColor);
    }

    private void HandlePlayerDied(PlayerController _, DeathCause cause, Vector3 __)
    {
        DeathCount = RespawnManager.Instance != null ? RespawnManager.Instance.DeathCount : DeathCount + 1;
        RefreshText();

        string msg = cause == DeathCause.SpikeTrap ? "DİKEN TUZAĞI!"
                   : cause == DeathCause.Hazard ? "TEHLİKE!"
                   : "DÜŞTÜN!";
        ShowToast(msg, 1.15f, DeathToastColor);
    }

    public void SetHudVisible(bool visible)
    {
        if (canvasGO != null && canvasGO.activeSelf != visible)
            canvasGO.SetActive(visible);
    }

    public void ShowToast(string message, float duration = 2.0f, Color? textColor = null)
    {
        if (toastText == null || toastGroup == null) return;
        toastText.color = textColor ?? DefaultToastColor;
        toastText.text = message;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine(duration));
    }

    private IEnumerator ToastRoutine(float duration)
    {
        RectTransform rt = toastGroup.GetComponent<RectTransform>();
        float pop = 0f;
        while (pop < 0.16f)
        {
            pop += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(pop / 0.16f);
            toastGroup.alpha = t;
            if (rt != null)
                rt.localScale = Vector3.one * Mathf.Lerp(0.86f, 1.04f, t);
            yield return null;
        }
        if (rt != null) rt.localScale = Vector3.one;
        toastGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(Mathf.Max(0.25f, duration - 0.45f));

        float f = 0f;
        while (f < 0.28f)
        {
            f += Time.unscaledDeltaTime;
            toastGroup.alpha = 1f - Mathf.Clamp01(f / 0.28f);
            yield return null;
        }
        toastGroup.alpha = 0f;
    }

    private IEnumerator SunPunchRoutine()
    {
        float t = 0f;
        const float dur = 0.34f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / dur);
            float bump = 1f + Mathf.Sin(p * Mathf.PI) * 0.32f;
            if (sunBadgeRect != null) sunBadgeRect.localScale = Vector3.one * bump;
            if (sunIconRect != null) sunIconRect.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(p * Mathf.PI * 2f) * 18f);
            yield return null;
        }
        if (sunBadgeRect != null) sunBadgeRect.localScale = Vector3.one;
        if (sunIconRect != null) sunIconRect.localEulerAngles = Vector3.zero;
    }

    private IEnumerator SpawnFloatingPickupRoutine(string label)
    {
        if (canvasGO == null) yield break;

        RectTransform popup = RuntimeUIFactory.CreateRect(
            "SunPickupPopup", canvasGO.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(340f, 68f), new Vector2(0f, 120f));
        RuntimeUIFactory.CreateHudPanel(popup, 0.95f);

        RuntimeUIFactory.CreateIcon("PopupSun", popup, "ui_icon_sun",
            new Vector2(0f, 0.5f), new Vector2(42f, 42f), new Vector2(38f, 0f));

        Text popupLabel = RuntimeUIFactory.CreateLabel("PopupText", popup, label, 26, RuntimeUIFactory.Gold,
            TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(248f, 48f), new Vector2(194f, 0f));
        popupLabel.resizeTextForBestFit = true;
        popupLabel.resizeTextMinSize = 18;
        popupLabel.resizeTextMaxSize = 26;

        var cg = popup.gameObject.AddComponent<CanvasGroup>();
        float t = 0f;
        const float dur = 0.95f;
        while (t < dur && popup != null)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / dur);
            popup.anchoredPosition = new Vector2(0f, Mathf.Lerp(110f, 225f, 1f - (1f - p) * (1f - p)));
            float sc = p < 0.18f ? Mathf.Lerp(0.6f, 1.12f, p / 0.18f) : Mathf.Lerp(1.12f, 0.98f, (p - 0.18f) / 0.82f);
            popup.localScale = Vector3.one * sc;
            cg.alpha = p > 0.65f ? 1f - (p - 0.65f) / 0.35f : 1f;
            yield return null;
        }
        if (popup != null) Destroy(popup.gameObject);
    }

    private void RefreshText()
    {
        if (checkpointText != null)
            checkpointText.text = $"{activeCheckpointIndex}/{totalCheckpoints}  •  ✕ {DeathCount}";

        if (collectibleText != null)
            collectibleText.text = $"{CollectedSuns}/{TotalSuns}";
    }

    private void BuildUI()
    {
        canvasGO = new GameObject("LevelHUDCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGO.transform.SetParent(transform, false);

        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Sol üst büyük & net Zagros bilgi kartı (sol marj 44px, üst marj 32px)
        RectTransform panel = RuntimeUIFactory.CreateRect(
            "HudPanel", canvasGO.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(580f, 128f), new Vector2(334f, -96f));
        RuntimeUIFactory.CreateHudPanel(panel, 0.94f);

        // Üst satır (y = -36): Bölüm adı + Saat ikonu & Süre
        RuntimeUIFactory.CreateLabel(
            "LevelLabel", panel, levelLabel, 28, RuntimeUIFactory.Gold, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(270f, 40f), new Vector2(162f, -36f));

        RuntimeUIFactory.CreateIcon(
            "ClockIcon", panel, "ui_icon_clock",
            new Vector2(1f, 1f), new Vector2(32f, 32f), new Vector2(-206f, -36f));

        timerText = RuntimeUIFactory.CreateLabel(
            "Timer", panel, "00:00.0", 31, RuntimeUIFactory.TextLight, TextAnchor.MiddleRight,
            new Vector2(1f, 1f), new Vector2(164f, 40f), new Vector2(-106f, -36f));

        // Alt satır (alt kenardan y = 36): Bayrak ikonu + Checkpoint/Ölüm | Güneş ikonu + Güneş sayacı
        RuntimeUIFactory.CreateIcon(
            "FlagIcon", panel, "ui_icon_checkpoint",
            new Vector2(0f, 0f), new Vector2(30f, 30f), new Vector2(40f, 36f));

        checkpointText = RuntimeUIFactory.CreateLabel(
            "Checkpoint", panel, "0/0  |  ✕ 0", 24, new Color(0.45f, 0.96f, 0.62f), TextAnchor.MiddleLeft,
            new Vector2(0f, 0f), new Vector2(236f, 38f), new Vector2(184f, 36f));

        sunBadgeRect = RuntimeUIFactory.CreateRect(
            "SunBadge", panel, new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(176f, 42f), new Vector2(-112f, 36f));

        var sunIconImg = RuntimeUIFactory.CreateIcon(
            "SunIcon", sunBadgeRect, "ui_icon_sun",
            new Vector2(0f, 0.5f), new Vector2(38f, 38f), new Vector2(22f, 0f));
        sunIconRect = sunIconImg.rectTransform;

        collectibleText = RuntimeUIFactory.CreateLabel(
            "Collectibles", sunBadgeRect, "0/0", 27, RuntimeUIFactory.Gold, TextAnchor.MiddleLeft,
            new Vector2(0f, 0.5f), new Vector2(120f, 38f), new Vector2(110f, 0f));

        // Üst orta stilize bildirim banner'ı
        RectTransform toastRT = RuntimeUIFactory.CreateRect(
            "Toast", canvasGO.transform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(600f, 60f), new Vector2(0f, -64f));
        RuntimeUIFactory.CreateHudPanel(toastRT, 0.96f);
        toastGroup = toastRT.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;

        // Metin alanı: yatayda 24px iç boşluk, dikeyde tam yükseklik
        RectTransform toastTxtRT = RuntimeUIFactory.CreateRect(
            "ToastLabel", toastRT,
            new Vector2(0f, 0f), new Vector2(1f, 1f),
            new Vector2(-48f, 0f), Vector2.zero);
        toastText = RuntimeUIFactory.CreateText(toastTxtRT, "", 24, DefaultToastColor, TextAnchor.MiddleCenter);
        toastText.resizeTextForBestFit = true;
        toastText.resizeTextMinSize = 16;
        toastText.resizeTextMaxSize = 24;
    }
}
