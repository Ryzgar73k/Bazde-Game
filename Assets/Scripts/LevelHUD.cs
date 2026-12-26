using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Kutusuz, modern Mario Odyssey / Astro Bot tarzı oyun içi üst HUD:
/// - Sol üst: Kalplerin altında temiz bölüm adı & checkpoint/ölüm göstergesi
/// - Üst orta: İri, net süre sayacı
/// - Sağ üst: Dönen 21 köşeli Kürdistan güneşi sayacı (toplanan güneşler 3D dünyadan
///   dönerek ve küçülerek uçup doğrudan bu ikona yerleşir; gereksiz "Güneş Toplandı" yazısı yok)
/// </summary>
public class LevelHUD : MonoBehaviour
{
    public static LevelHUD Instance { get; private set; }

    public string levelLabel = "LEVEL 4";

    public int CollectedSuns { get; private set; }
    public int TotalSuns { get; private set; }
    public int DeathCount { get; private set; }

    private static readonly Color DefaultToastColor = new Color(0.45f, 1f, 0.62f);
    private static readonly Color DeathToastColor = new Color(1f, 0.44f, 0.44f);

    private int displayedSuns;
    private int totalCheckpoints;
    private int activeCheckpointIndex;
    private float elapsedTime;
    private bool isTutorialMode;

    private GameObject canvasGO;
    private RectTransform canvasRect;
    private Text timerText;
    private Text checkpointText;
    private Text collectibleText;
    private RectTransform sunBadgeRect;
    private RectTransform sunIconRect;
    private Image sunIconImage;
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
        levelLabel = Loc.LevelLabel(levelLabel);

        // Eğitim bölümünde süre, can/ölüm ve güneş sayacı gösterilmez; amaç sadece oyunu tanıtmak.
        isTutorialMode = LevelCatalog.IsTutorialScene(SceneManager.GetActiveScene().name);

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

        if (!isTutorialMode)
        {
            elapsedTime += Time.deltaTime;
            if (timerText != null)
            {
                int min = Mathf.FloorToInt(elapsedTime / 60f);
                float sec = elapsedTime % 60f;
                timerText.text = string.Format("{0:00}:{1:00.0}", min, sec);
            }
        }

        // Sağ üstteki 21 köşeli Kürdistan güneşi canlı şekilde yavaşça döner
        if (sunIconRect != null)
            sunIconRect.Rotate(0f, 0f, -24f * Time.unscaledDeltaTime);
    }

    public void RegisterExtraSun()
    {
        TotalSuns++;
        RefreshText();
    }

    public void NotifyCollected(CollectibleItem item)
    {
        if (item == null) return;
        CollectedSuns++;

        Vector3 worldPos = item.transform.position;
        bool allCollected = TotalSuns > 0 && CollectedSuns >= TotalSuns;
        StartCoroutine(FlySunToHudRoutine(worldPos, allCollected));
    }

    private void HandleCheckpointChanged(Checkpoint cp)
    {
        if (cp == null) return;
        activeCheckpointIndex = Mathf.Max(activeCheckpointIndex, cp.checkpointIndex);
        RefreshText();
        ShowToast(Loc.F("Checkpoint {0}", cp.checkpointIndex), 1.4f, DefaultToastColor);
    }

    private void HandlePlayerDied(PlayerController _, DeathCause cause, Vector3 __)
    {
        DeathCount = RespawnManager.Instance != null ? RespawnManager.Instance.DeathCount : DeathCount + 1;
        RefreshText();

        if (cause == DeathCause.SpikeTrap)
            ShowToast(Loc.T("Diken Tuzağı!"), 1.0f, DeathToastColor);
    }

    public void SetHudVisible(bool visible)
    {
        if (canvasGO != null && canvasGO.activeSelf != visible)
            canvasGO.SetActive(visible);
    }

    public void ShowToast(string message, float duration = 1.6f, Color? textColor = null)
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
        while (pop < 0.14f)
        {
            pop += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(pop / 0.14f);
            toastGroup.alpha = t;
            if (rt != null)
                rt.localScale = Vector3.one * Mathf.Lerp(0.88f, 1.03f, t);
            yield return null;
        }
        if (rt != null) rt.localScale = Vector3.one;
        toastGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(Mathf.Max(0.20f, duration - 0.36f));

        float f = 0f;
        while (f < 0.22f)
        {
            f += Time.unscaledDeltaTime;
            toastGroup.alpha = 1f - Mathf.Clamp01(f / 0.22f);
            yield return null;
        }
        toastGroup.alpha = 0f;
    }

    /// <summary>
    /// Toplanan 21 köşeli Kürdistan güneşini 3D dünyadaki konumundan kavisli arkla,
    /// hızla dönerek ve küçülerek sağ üstteki HUD güneş ikonuna uçurur.
    /// </summary>
    private IEnumerator FlySunToHudRoutine(Vector3 worldPos, bool isFinalSun)
    {
        if (canvasGO == null || canvasRect == null || sunIconRect == null)
        {
            displayedSuns = Mathf.Min(CollectedSuns, displayedSuns + 1);
            RefreshText();
            yield break;
        }

        // Başlangıç ekran noktası (3D dünya -> Canvas local koordinatı)
        Vector2 startLocal = Vector2.zero;
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 vp = cam.WorldToViewportPoint(worldPos);
            if (vp.z > 0.01f)
            {
                Vector2 sz = canvasRect.rect.size;
                startLocal = new Vector2((vp.x - 0.5f) * sz.x, (vp.y - 0.5f) * sz.y);
            }
        }

        // Hedef: sağ üstteki 21 köşeli güneş ikonunun Canvas local pozisyonu
        Vector3 targetWorld = sunIconRect.position;
        Vector2 endLocal = canvasRect.InverseTransformPoint(targetWorld);

        // Yukarı doğru estetik kavis (Bezier kontrol noktası)
        Vector2 mid = (startLocal + endLocal) * 0.5f;
        Vector2 control = mid + new Vector2(-60f, 150f);

        RectTransform flyRT = RuntimeUIFactory.CreateRect(
            "FlyingSun21", canvasGO.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(104f, 104f), startLocal);
        var flyImg = flyRT.gameObject.AddComponent<Image>();
        flyImg.sprite = RuntimeUIFactory.LoadUiSprite("ui_icon_sun");
        flyImg.preserveAspect = true;
        flyImg.raycastTarget = false;
        flyImg.color = Color.white;

        const float dur = 0.56f;
        float elapsed = 0f;
        while (elapsed < dur && flyRT != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(elapsed / dur);
            // Smooth ease-in-out cubic
            float ease = p < 0.5f ? 4f * p * p * p : 1f - Mathf.Pow(-2f * p + 2f, 3f) * 0.5f;

            // Hedef pozisyonu taze tut
            if (sunIconRect != null)
                endLocal = canvasRect.InverseTransformPoint(sunIconRect.position);

            // Quadratic Bezier
            float inv = 1f - ease;
            Vector2 pos = inv * inv * startLocal + 2f * inv * ease * control + ease * ease * endLocal;
            flyRT.anchoredPosition = pos;

            // Dönerek küçülme (104px -> 54px)
            float scale = Mathf.Lerp(1.08f, 0.52f, ease);
            flyRT.localScale = Vector3.one * scale;
            flyRT.localEulerAngles = new Vector3(0f, 0f, -720f * ease);

            yield return null;
        }

        if (flyRT != null)
            Destroy(flyRT.gameObject);

        displayedSuns = Mathf.Min(CollectedSuns, displayedSuns + 1);
        RefreshText();

        if (sunPunchRoutine != null) StopCoroutine(sunPunchRoutine);
        sunPunchRoutine = StartCoroutine(SunPunchRoutine(isFinalSun));
    }

    private IEnumerator SunPunchRoutine(bool bigCelebration)
    {
        float t = 0f;
        const float dur = 0.34f;
        float peak = bigCelebration ? 0.48f : 0.32f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / dur);
            float bump = 1f + Mathf.Sin(p * Mathf.PI) * peak;
            if (sunBadgeRect != null) sunBadgeRect.localScale = Vector3.one * bump;
            if (sunIconImage != null)
                sunIconImage.color = Color.Lerp(Color.white, new Color(1f, 0.96f, 0.65f, 1f), Mathf.Sin(p * Mathf.PI));
            yield return null;
        }
        if (sunBadgeRect != null) sunBadgeRect.localScale = Vector3.one;
        if (sunIconImage != null) sunIconImage.color = Color.white;
    }

    private void RefreshText()
    {
        if (checkpointText != null)
            checkpointText.text = $"{activeCheckpointIndex}/{totalCheckpoints}  |  ✕ {DeathCount}";

        if (collectibleText != null)
            collectibleText.text = $"{displayedSuns}/{TotalSuns}";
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

        canvasRect = canvasGO.GetComponent<RectTransform>();

        if (isTutorialMode)
        {
            // Eğitimde yalnızca bilgilendirme toast'ı (düğme/köprü geri bildirimi) kurulur.
            BuildToast();
            return;
        }

        // ------------------------------------------------------------------
        // SOL ÜST (Kutusuz): Kalplerin hemen altında bölüm adı & checkpoint
        // ------------------------------------------------------------------
        void Plate(string id,Vector2 anchor,Vector2 pos,Vector2 size){
            var rect=RuntimeUIFactory.CreateRect(id,canvasGO.transform,anchor,anchor,size,pos);
            var img=RuntimeUIFactory.CreateHudPanel(rect,.72f);
            img.raycastTarget=false;
        }
        Plate("RoutePanel",Vector2.up,new Vector2(278,-126),new Vector2(490,80));
        Plate("TimePanel",new Vector2(.5f,1),new Vector2(0,-52),new Vector2(280,66));
        Plate("SunsPanel",Vector2.one,new Vector2(-236,-52),new Vector2(224,70));
        Text lvlText = RuntimeUIFactory.CreateLabel(
            "LevelLabel", canvasGO.transform, levelLabel, 24, RuntimeUIFactory.Gold, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(460f, 34f), new Vector2(48f + 230f, -108f));
        lvlText.resizeTextForBestFit = true;
        lvlText.resizeTextMinSize = 18;
        lvlText.resizeTextMaxSize = 24;

        RuntimeUIFactory.CreateIcon(
            "FlagIcon", canvasGO.transform, "ui_icon_checkpoint",
            new Vector2(0f, 1f), new Vector2(24f, 24f), new Vector2(60f, -142f));

        checkpointText = RuntimeUIFactory.CreateLabel(
            "Checkpoint", canvasGO.transform, "0/0  |  ✕ 0", 24, new Color(0.55f, 0.98f, 0.70f), TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(260f, 30f), new Vector2(82f + 130f, -142f));

        // ------------------------------------------------------------------
        // ÜST ORTA (Kutusuz): İri, net hız koşusu süre sayacı
        // ------------------------------------------------------------------
        RuntimeUIFactory.CreateIcon(
            "ClockIcon", canvasGO.transform, "ui_icon_clock",
            new Vector2(0.5f, 1f), new Vector2(30f, 30f), new Vector2(-104f, -52f));

        timerText = RuntimeUIFactory.CreateLabel(
            "Timer", canvasGO.transform, "00:00.0", 42, RuntimeUIFactory.TextLight, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(220f, 54f), new Vector2(16f, -52f));

        // ------------------------------------------------------------------
        // SAĞ ÜST (Kutusuz): Dönen 21 Köşeli Kürdistan Güneşi Sayacı
        // (Yuvarlak Duraklatma butonunun hemen solunda; uçan güneşlerin hedefi)
        // ------------------------------------------------------------------
        sunBadgeRect = RuntimeUIFactory.CreateRect(
            "SunBadge", canvasGO.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(210f, 64f), new Vector2(-236f, -52f));

        sunIconImage = RuntimeUIFactory.CreateIcon(
            "SunIcon", sunBadgeRect, "ui_icon_sun",
            new Vector2(0f, 0.5f), new Vector2(58f, 58f), new Vector2(32f, 0f));
        sunIconRect = sunIconImage.rectTransform;

        collectibleText = RuntimeUIFactory.CreateLabel(
            "Collectibles", sunBadgeRect, "0/0", 36, RuntimeUIFactory.Gold, TextAnchor.MiddleLeft,
            new Vector2(0f, 0.5f), new Vector2(140f, 48f), new Vector2(142f, 0f));

        BuildToast();
    }

    private void BuildToast()
    {
        // ------------------------------------------------------------------
        // ÜST ORTA ALTINDA HAFİF BİLDİRİM (Sadece Checkpoint / Tuzak — Güneş yok!)
        // ------------------------------------------------------------------
        RectTransform toastRT = RuntimeUIFactory.CreateRect(
            "Toast", canvasGO.transform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(460f, 42f), new Vector2(0f, -104f));
        toastGroup = toastRT.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;

        toastText = RuntimeUIFactory.CreateText(toastRT, "", 24, DefaultToastColor, TextAnchor.MiddleCenter);
    }
}
