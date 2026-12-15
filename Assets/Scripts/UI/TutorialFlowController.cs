using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tutorial sahnesinde otomatik devreye giren 6 aşamalı, akıcı Spotlight vurgulu öğretici.
/// - Aktif kontrol (Joystick / Kamera / Kısa Zıplama / Uzun Zıplama) dışındaki alanı karartır;
///   dokunuşlar doğrudan vurgulanan kontrole geçer.
/// - Oyuncu o kontrolü kullandığı anda karartma yumuşakça kalkar.
/// - ControlSettings (Tek/İki Zıplama Tuşu, Otomatik/Manuel Kamera) değişikliklerine canlı uyum sağlar.
/// </summary>
public class TutorialFlowController : MonoBehaviour
{
    public enum Stage
    {
        Move = 0,
        Camera = 1,
        ShortJump = 2,
        LongJump = 3,
        Interactables = 4,
        Finish = 5,
        Done = 6
    }

    private static TutorialFlowController instance;

    private Stage currentStage = Stage.Move;
    private bool spotlightVisible;
    private float stageStartTime;
    private Vector3 stageStartPlayerPos;
    private float startCameraYaw;
    private bool playerHasJumpedInStage;
    private float currentJumpHoldTime;
    private float lastCompletedJumpHoldTime;
    private bool wasJumpHeld;
    private int startSuns;

    private PlayerController player;
    private ThirdPersonCamera thirdPersonCam;
    private MobileControlsUI mobileControls;

    private Canvas overlayCanvas;
    private RectTransform canvasRect;
    private CanvasGroup dimGroup;
    private RectTransform dimTop, dimBottom, dimLeft, dimRight;
    private RectTransform spotlightRing;
    private Image spotlightRingImg;

    private RectTransform bannerCard;
    private Text stageBadgeText;
    private Text titleText;
    private Text bodyText;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryAttachToActiveScene(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryAttachToActiveScene(scene);
    }

    private static void TryAttachToActiveScene(Scene scene)
    {
        if (!scene.name.Equals("Tutorial", System.StringComparison.OrdinalIgnoreCase))
            return;
        if (FindAnyObjectByType<TutorialFlowController>() != null)
            return;

        var go = new GameObject("TutorialFlowController");
        go.AddComponent<TutorialFlowController>();
    }

    void Start()
    {
        instance = this;
        player = FindAnyObjectByType<PlayerController>();
        thirdPersonCam = FindAnyObjectByType<ThirdPersonCamera>();
        mobileControls = FindAnyObjectByType<MobileControlsUI>();

        BuildUI();
        ControlSettings.OnSettingsChanged += RefreshStageCopyAndSpotlight;
        StartCoroutine(BeginAfterControlsReady());
    }

    void OnDestroy()
    {
        ControlSettings.OnSettingsChanged -= RefreshStageCopyAndSpotlight;
        PlayerInputState.ResetTutorialLocks();
        if (mobileControls != null) mobileControls.SetTutorialVisibility(true, true, true);
        if (instance == this) instance = null;
    }

    private IEnumerator BeginAfterControlsReady()
    {
        yield return null;
        yield return null;
        if (mobileControls == null) mobileControls = FindAnyObjectByType<MobileControlsUI>();
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        if (thirdPersonCam == null) thirdPersonCam = FindAnyObjectByType<ThirdPersonCamera>();
        EnterStage(Stage.Move);
    }

    void Update()
    {
        if (currentStage == Stage.Done || VictoryUI.IsAnyVictoryVisible)
        {
            if (overlayCanvas != null && overlayCanvas.gameObject.activeSelf)
                overlayCanvas.gameObject.SetActive(false);
            return;
        }

        // Spotlight halka nabız animasyonu
        if (spotlightRing != null && spotlightRing.gameObject.activeSelf)
        {
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4.5f) * 0.06f;
            spotlightRing.localScale = Vector3.one * pulse;
        }

        // Karartma yumuşak geçişi
        if (dimGroup != null)
        {
            float targetAlpha = spotlightVisible ? 1f : 0f;
            dimGroup.alpha = Mathf.MoveTowards(dimGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 3.5f);
        }

        EvaluateStageProgress();
    }

    private void EnterStage(Stage next)
    {
        currentStage = next;
        stageStartTime = Time.unscaledTime;
        playerHasJumpedInStage = false;
        currentJumpHoldTime = 0f;
        lastCompletedJumpHoldTime = -1f;
        wasJumpHeld = false;

        if (player != null) stageStartPlayerPos = player.transform.position;
        if (thirdPersonCam != null) startCameraYaw = thirdPersonCam.transform.eulerAngles.y;
        if (LevelHUD.Instance != null) startSuns = LevelHUD.Instance.CollectedSuns;

        if (next == Stage.Done)
        {
            spotlightVisible = false;
            PlayerInputState.ResetTutorialLocks();
            GameAudioManager.PlayUi(SoundId.TutorialComplete);
            if (overlayCanvas != null) overlayCanvas.gameObject.SetActive(false);
            return;
        }

        ApplyStageLocks(next);

        if (next != Stage.Move)
            GameAudioManager.PlayUi(SoundId.TutorialStep);

        RefreshStageCopyAndSpotlight();
    }

    private void ApplyStageLocks(Stage stage)
    {
        bool singleJump = ControlSettings.UsesSingleJumpButton;
        switch (stage)
        {
            case Stage.Move:
                PlayerInputState.TutorialAllowMove = true;
                PlayerInputState.TutorialAllowLook = false;
                PlayerInputState.TutorialAllowJump = false;
                if (mobileControls != null) mobileControls.SetTutorialVisibility(true, false, false);
                break;

            case Stage.Camera:
                // Manuel kamerada oyuncu önce kamerayı çevirsin, sonra yürümeye devam etsin
                PlayerInputState.TutorialAllowMove = ControlSettings.AutoCamera;
                PlayerInputState.TutorialAllowLook = true;
                PlayerInputState.TutorialAllowJump = false;
                if (mobileControls != null) mobileControls.SetTutorialVisibility(true, false, false);
                break;

            case Stage.ShortJump:
                PlayerInputState.ResetTutorialLocks();
                // İki tuşlu modda sadece Küçük Zıplama, tek tuşlu modda tek zıplama tuşu görünür
                if (mobileControls != null) mobileControls.SetTutorialVisibility(true, true, singleJump);
                break;

            case Stage.LongJump:
            case Stage.Interactables:
            case Stage.Finish:
            default:
                PlayerInputState.ResetTutorialLocks();
                if (mobileControls != null) mobileControls.SetTutorialVisibility(true, true, true);
                break;
        }
    }

    private void RefreshStageCopyAndSpotlight()
    {
        if (currentStage == Stage.Done) return;

        int idx = (int)currentStage + 1;
        if (stageBadgeText != null)
            stageBadgeText.text = $"EĞİTİM  •  AŞAMA {idx}/6";

        bool singleJump = ControlSettings.UsesSingleJumpButton;
        bool autoCam = ControlSettings.AutoCamera;
        RectTransform targetRect = null;

        switch (currentStage)
        {
            case Stage.Move:
                titleText.text = "1. HAREKET ETME";
                bodyText.text = ControlSettings.UsesDynamicJoystick
                    ? "Ekranın SOL yarısına dokunup sürükleyerek (veya WASD) ileri yürü."
                    : "Sol alttaki GÜNEŞ JOYSTICK'ini iterek (veya WASD) ileri yürü.";
                targetRect = mobileControls != null ? mobileControls.JoystickRect : null;
                spotlightVisible = true;
                break;

            case Stage.Camera:
                titleText.text = "2. KAMERA KONTROLÜ";
                if (autoCam)
                {
                    bodyText.text = "Kamera OTOMATİK modda yolu takip eder. Sağ ekrandan sürükleyerek etrafına bakabilir veya Ayarlar'dan Manuel moda geçebilirsin.";
                    targetRect = mobileControls != null ? mobileControls.LookAreaRect : null;
                    spotlightVisible = false;
                }
                else
                {
                    bodyText.text = "Ekranın SAĞ yarısını sürükleyerek (veya fareyle) kamerayı çevir.";
                    targetRect = mobileControls != null ? mobileControls.LookAreaRect : null;
                    spotlightVisible = true;
                }
                break;

            case Stage.ShortJump:
                titleText.text = "3. KISA ZIPLAMA";
                bodyText.text = singleJump
                    ? "Tek Zıplama tuşuna KISA dokunarak (veya Space'e hafif basıp) alçak engelden atla!"
                    : "KÜÇÜK ZIPLAMA tuşuna basarak alçak engelin üzerinden atla!";
                targetRect = mobileControls != null
                    ? (singleJump ? mobileControls.BigJumpRect : mobileControls.SmallJumpRect)
                    : null;
                spotlightVisible = true;
                break;

            case Stage.LongJump:
                titleText.text = "4. UZUN / YÜKSEK ZIPLAMA";
                bodyText.text = singleJump
                    ? "Zıplama tuşuna BASILI TUTARAK (veya Space basılı) geniş boşluğu aş!"
                    : "BÜYÜK ZIPLAMA tuşuna basarak yüksek ve geniş boşluğu aş!";
                targetRect = mobileControls != null ? mobileControls.BigJumpRect : null;
                spotlightVisible = true;
                break;

            case Stage.Interactables:
                titleText.text = "5. BAYRAK, DİKEN VE KÖPRÜ";
                bodyText.text = "Güneşleri topla, bayrağa dokun, dikenler inince geç ve YEŞİL DÜĞMEYE basıp köprüyü aç!";
                spotlightVisible = false;
                break;

            case Stage.Finish:
                titleText.text = "6. ZİRVEYE ULAŞ!";
                bodyText.text = "Köprüden geç, son güneşi kap ve bitiş kapısından 1. Seviyeye başla!";
                spotlightVisible = false;
                break;
        }

        UpdateSpotlightTarget(targetRect);
    }

    private void EvaluateStageProgress()
    {
        if (player == null) return;
        float elapsed = Time.unscaledTime - stageStartTime;
        Vector3 pos = player.transform.position;
        float movedDist = Vector3.Distance(pos, stageStartPlayerPos);

        switch (currentStage)
        {
            case Stage.Move:
                if (spotlightVisible && (PlayerInputState.Move.sqrMagnitude > 0.04f || movedDist > 0.6f))
                    spotlightVisible = false;
                if (movedDist > 4.2f || pos.z > 4.5f)
                    EnterStage(Stage.Camera);
                break;

            case Stage.Camera:
                float yawDelta = thirdPersonCam != null
                    ? Mathf.Abs(Mathf.DeltaAngle(startCameraYaw, thirdPersonCam.transform.eulerAngles.y))
                    : 0f;
                if (spotlightVisible && (PlayerInputState.TouchLookHeld || PlayerInputState.Look.sqrMagnitude > 0.25f || yawDelta > 8f))
                {
                    spotlightVisible = false;
                    PlayerInputState.TutorialAllowMove = true;
                }

                bool camDone = ControlSettings.AutoCamera
                    ? (elapsed > 2.2f && movedDist > 3.5f) || yawDelta > 15f
                    : yawDelta > 14f;
                if (camDone || pos.z > 10.5f)
                    EnterStage(Stage.ShortJump);
                break;

            case Stage.ShortJump:
                TrackJumpHold();
                if (PlayerInputState.JumpHeld || !player.IsGrounded)
                    spotlightVisible = false;
                if (ControlSettings.UsesSingleJumpButton)
                {
                    if (lastCompletedJumpHoldTime >= 0f && lastCompletedJumpHoldTime <= 0.22f)
                        playerHasJumpedInStage = true;
                    else if (lastCompletedJumpHoldTime > 0.22f && bodyText != null)
                        bodyText.text = "Çok uzun bastın — kısa zıplamak için sadece KISA dokunup bırak!";
                }
                else if (PlayerInputState.JumpHeld || !player.IsGrounded)
                {
                    playerHasJumpedInStage = true;
                }
                if ((playerHasJumpedInStage && movedDist > 3.0f) || pos.z > 23.0f)
                    EnterStage(Stage.LongJump);
                break;

            case Stage.LongJump:
                TrackJumpHold();
                if (PlayerInputState.JumpHeld || !player.IsGrounded)
                    spotlightVisible = false;
                if (ControlSettings.UsesSingleJumpButton)
                {
                    if (currentJumpHoldTime >= 0.20f || lastCompletedJumpHoldTime >= 0.20f)
                        playerHasJumpedInStage = true;
                    else if (lastCompletedJumpHoldTime >= 0f && lastCompletedJumpHoldTime < 0.20f && bodyText != null)
                        bodyText.text = "Daha uzağa zıplamak için tuşa biraz daha BASILI TUT!";
                }
                else if (PlayerInputState.JumpHeld || !player.IsGrounded)
                {
                    playerHasJumpedInStage = true;
                }
                if ((playerHasJumpedInStage && pos.z > 28f) || pos.z > 36f)
                    EnterStage(Stage.Interactables);
                break;

            case Stage.Interactables:
                if (pos.z > 64f)
                    EnterStage(Stage.Finish);
                break;

            case Stage.Finish:
                // VictoryUI açıldığında otomatik kapanır
                break;
        }
    }

    private void TrackJumpHold()
    {
        if (PlayerInputState.JumpHeld)
        {
            if (!wasJumpHeld) currentJumpHoldTime = 0f;
            currentJumpHoldTime += Time.deltaTime;
            wasJumpHeld = true;
        }
        else if (wasJumpHeld)
        {
            lastCompletedJumpHoldTime = currentJumpHoldTime;
            currentJumpHoldTime = 0f;
            wasJumpHeld = false;
        }
    }

    private void UpdateSpotlightTarget(RectTransform target)
    {
        if (dimTop == null || canvasRect == null) return;

        if (target == null || !target.gameObject.activeInHierarchy)
        {
            spotlightVisible = false;
            if (spotlightRing != null) spotlightRing.gameObject.SetActive(false);
            return;
        }

        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);

        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        for (int i = 0; i < 4; i++)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, corners[i], null, out Vector2 local);
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }

        // Spotlight penceresine rahat nefes payı ekle
        const float pad = 26f;
        Rect cr = canvasRect.rect;
        float xMin = Mathf.Clamp(min.x - pad, cr.xMin, cr.xMax);
        float xMax = Mathf.Clamp(max.x + pad, cr.xMin, cr.xMax);
        float yMin = Mathf.Clamp(min.y - pad, cr.yMin, cr.yMax);
        float yMax = Mathf.Clamp(max.y + pad, cr.yMin, cr.yMax);

        // 4 karanlık çerçeve dikdörtgeni (ortadaki pencere tamamen açık -> dokunuş doğrudan geçer)
        SetLocalRect(dimTop, cr.xMin, yMax, cr.xMax, cr.yMax);
        SetLocalRect(dimBottom, cr.xMin, cr.yMin, cr.xMax, yMin);
        SetLocalRect(dimLeft, cr.xMin, yMin, xMin, yMax);
        SetLocalRect(dimRight, xMax, yMin, cr.xMax, yMax);

        if (spotlightRing != null)
        {
            spotlightRing.gameObject.SetActive(spotlightVisible);
            spotlightRing.anchoredPosition = new Vector2((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f);
            float diameter = Mathf.Max(xMax - xMin, yMax - yMin) + 34f;
            spotlightRing.sizeDelta = new Vector2(diameter, diameter);
        }
    }

    private static void SetLocalRect(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
        rt.sizeDelta = new Vector2(Mathf.Max(0f, x1 - x0), Mathf.Max(0f, y1 - y0));
    }

    private void BuildUI()
    {
        overlayCanvas = RuntimeUIFactory.CreateCanvas("TutorialOverlayCanvas", transform, 90);
        canvasRect = overlayCanvas.GetComponent<RectTransform>();

        // Karartma grubu (raycastTarget = false -> oyuncunun elini asla kilitlemez)
        var dimRoot = RuntimeUIFactory.CreateRect("DimRoot", overlayCanvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dimGroup = dimRoot.gameObject.AddComponent<CanvasGroup>();
        dimGroup.alpha = 0f;
        dimGroup.blocksRaycasts = false;
        dimGroup.interactable = false;

        Color dimColor = new Color(0.03f, 0.05f, 0.10f, 0.68f);
        dimTop = CreateDimQuad("DimTop", dimRoot, dimColor);
        dimBottom = CreateDimQuad("DimBottom", dimRoot, dimColor);
        dimLeft = CreateDimQuad("DimLeft", dimRoot, dimColor);
        dimRight = CreateDimQuad("DimRight", dimRoot, dimColor);

        spotlightRing = RuntimeUIFactory.CreateRect("SpotlightRing", dimRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(360f, 360f), Vector2.zero);
        spotlightRingImg = spotlightRing.gameObject.AddComponent<Image>();
        spotlightRingImg.sprite = RuntimeUIFactory.LoadUiSprite("ui_spotlight_ring") ?? RuntimeUIFactory.CircleSprite();
        spotlightRingImg.color = new Color(1f, 0.88f, 0.35f, 0.95f);
        spotlightRingImg.raycastTarget = false;
        spotlightRing.gameObject.SetActive(false);

        // Üst orta Zagros Low-Poly yönlendirme kartı
        bannerCard = RuntimeUIFactory.CreateRect(
            "TutorialBanner", overlayCanvas.transform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(820f, 148f), new Vector2(0f, -92f));
        RuntimeUIFactory.CreateImage(bannerCard, RuntimeUIFactory.PanelColor, true, false);

        stageBadgeText = RuntimeUIFactory.CreateLabel(
            "StageBadge", bannerCard, "EĞİTİM  •  AŞAMA 1/6", 18, RuntimeUIFactory.Gold,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(760f, 28f), new Vector2(0f, -24f));

        titleText = RuntimeUIFactory.CreateLabel(
            "StageTitle", bannerCard, "1. HAREKET ETME", 30, RuntimeUIFactory.TextLight,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(760f, 40f), new Vector2(0f, -58f));

        bodyText = RuntimeUIFactory.CreateLabel(
            "StageBody", bannerCard, "", 21, RuntimeUIFactory.TextMuted,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(760f, 54f), new Vector2(0f, 34f));

        // Sağ üstte "EĞİTİMİ GEÇ" butonu
        RuntimeUIFactory.CreateButton(
            "SkipTutorialButton", overlayCanvas.transform, "EĞİTİMİ GEÇ →",
            new Vector2(1f, 1f), new Vector2(260f, 58f), new Vector2(-156f, -54f),
            RuntimeUIFactory.ButtonDark, () =>
            {
                GameAudioManager.PlayUi(SoundId.UiConfirm);
                SceneManager.LoadScene(LevelCatalog.FirstLevelSceneName);
            }, 21);
    }

    private static RectTransform CreateDimQuad(string name, Transform parent, Color col)
    {
        RectTransform rt = RuntimeUIFactory.CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = col;
        img.raycastTarget = false;
        return rt;
    }
}
