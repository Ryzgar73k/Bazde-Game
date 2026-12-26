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
[UnityEngine.Scripting.Preserve]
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
    private Image spotlightOverlayImg;
    private Material spotlightMat;
    private Vector2 spotlightBaseHalfSize;
    private float spotlightBaseCornerRadius;
    private RectTransform currentSpotlightTarget;

    private RectTransform bannerCard;
    private Image[] progressDots;
    private Text stageBadgeText;
    private Text titleText;
    private Text bodyText;

    // Aşama kısıtlama bariyeri ve sahne içi zemine yapışık parlayan hedef halkası (görüşü asla kapatmaz)
    private BoxCollider stageBarrier;
    private Transform worldBeacon;
    private Transform worldBeaconPulseRing;
    private Vector3 worldBeaconTarget;
    private bool worldBeaconActive;
    private float beaconPopAnim = 1f;
    private Transform tutorialBridgeRef;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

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
        BuildStageBarrierAndBeacon();
        var bridgeObj = GameObject.Find("TutorialBridge_1");
        if (bridgeObj != null) tutorialBridgeRef = bridgeObj.transform;
        ControlSettings.OnSettingsChanged += RefreshStageCopyAndSpotlight;
        StartCoroutine(BeginAfterControlsReady());
    }

    void OnDestroy()
    {
        ControlSettings.OnSettingsChanged -= RefreshStageCopyAndSpotlight;
        PlayerInputState.ResetTutorialLocks();
        if (mobileControls != null) mobileControls.SetTutorialVisibility(true, true, true);
        if (stageBarrier != null) Destroy(stageBarrier.gameObject);
        if (worldBeacon != null) Destroy(worldBeacon.gameObject);
        if (spotlightMat != null) Destroy(spotlightMat);
        if (instance == this) instance = null;
    }

    private IEnumerator BeginAfterControlsReady()
    {
        yield return null;
        yield return null;
        if (mobileControls == null) mobileControls = FindAnyObjectByType<MobileControlsUI>();
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        if (thirdPersonCam == null) thirdPersonCam = FindAnyObjectByType<ThirdPersonCamera>();
        if (thirdPersonCam != null) thirdPersonCam.ResetView(0f);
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

        // Dairesel spotlight halka nabız animasyonu
        if (spotlightMat != null && dimGroup != null && dimGroup.alpha > 0.005f)
        {
            if (currentSpotlightTarget != null && currentSpotlightTarget.gameObject.activeInHierarchy)
                SyncSpotlightRectToShader(currentSpotlightTarget);

            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4.5f) * 0.035f;
            Vector2 pulsedHalf = spotlightBaseHalfSize * pulse;
            spotlightMat.SetVector("_HoleHalfSize", new Vector4(pulsedHalf.x, pulsedHalf.y, 0f, 0f));
            spotlightMat.SetFloat("_CornerRadius", spotlightBaseCornerRadius * pulse);
        }

        // Karartma yumuşak geçişi
        if (dimGroup != null)
        {
            float targetAlpha = spotlightVisible ? 1f : 0f;
            dimGroup.alpha = Mathf.MoveTowards(dimGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 3.5f);
        }

        // Zemine yapışık parlayan hedef halkası (boşluktan kaymaz, yeni platformda pürüzsüz açılır)
        if (worldBeacon != null)
        {
            bool tooClose = player != null && Vector3.Distance(
                new Vector3(player.transform.position.x, 0f, player.transform.position.z),
                new Vector3(worldBeaconTarget.x, 0f, worldBeaconTarget.z)) < 1.25f;
            worldBeacon.gameObject.SetActive(worldBeaconActive && !tooClose);
            if (worldBeaconActive && !tooClose)
            {
                beaconPopAnim = Mathf.MoveTowards(beaconPopAnim, 1f, Time.deltaTime * 5.2f);
                float easeOut = 1f - Mathf.Pow(1f - beaconPopAnim, 3f);

                worldBeacon.position = worldBeaconTarget;
                worldBeacon.Rotate(0f, 38f * Time.deltaTime, 0f, Space.World);

                float outerPulse = (1f + Mathf.Sin(Time.time * 3.8f) * 0.065f) * easeOut;
                worldBeacon.localScale = new Vector3(outerPulse, 1f, outerPulse);

                if (worldBeaconPulseRing != null)
                {
                    float wave = Mathf.Repeat(Time.time * 0.95f, 1f);
                    float s = Mathf.Lerp(0.45f, 1.32f, wave);
                    worldBeaconPulseRing.localScale = new Vector3(s, 1f, s);
                }
            }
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
            worldBeaconActive = false;
            SetBarrier(false, Vector3.zero);
            PlayerInputState.ResetTutorialLocks();
            GameAudioManager.PlayUi(SoundId.TutorialComplete);
            if (overlayCanvas != null) overlayCanvas.gameObject.SetActive(false);
            return;
        }

        ApplyStageLocks(next);
        ApplyStageBarrierAndBeacon(next);
        RefreshProgressDots((int)next);

        if (next != Stage.Move)
            GameAudioManager.PlayUi(SoundId.TutorialStep);

        RefreshStageCopyAndSpotlight();
    }

    private void BuildStageBarrierAndBeacon()
    {
        var barrierGO = new GameObject("TutorialStageBarrier");
        stageBarrier = barrierGO.AddComponent<BoxCollider>();
        stageBarrier.isTrigger = false;
        stageBarrier.size = new Vector3(9.5f, 5.5f, 0.6f);
        barrierGO.SetActive(false);

        // Zemine yapışık, görüşü asla kapatmayan parlayan altın hedef halkası (collider'sız)
        var beaconRoot = new GameObject("TutorialGroundRing");

        Shader ringShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
        Material outerMat = ringShader != null ? new Material(ringShader) : null;
        if (outerMat != null)
        {
            Color c = new Color(1f, 0.86f, 0.22f, 0.92f);
            if (outerMat.HasProperty("_Color")) outerMat.SetColor("_Color", c);
            if (outerMat.HasProperty("_BaseColor")) outerMat.SetColor("_BaseColor", c);
        }

        Material pulseMat = ringShader != null ? new Material(ringShader) : null;
        if (pulseMat != null)
        {
            Color c = new Color(1f, 0.92f, 0.45f, 0.50f);
            if (pulseMat.HasProperty("_Color")) pulseMat.SetColor("_Color", c);
            if (pulseMat.HasProperty("_BaseColor")) pulseMat.SetColor("_BaseColor", c);
        }

        var outerRing = CreateFlatRingObject("OuterRing", beaconRoot.transform, 0.78f, 1.06f, outerMat);
        outerRing.transform.localPosition = Vector3.zero;

        var pulseRing = CreateFlatRingObject("PulseRing", beaconRoot.transform, 0.68f, 0.82f, pulseMat);
        pulseRing.transform.localPosition = new Vector3(0f, 0.01f, 0f);
        worldBeaconPulseRing = pulseRing.transform;

        var lightGO = new GameObject("RingGlowLight");
        lightGO.transform.SetParent(beaconRoot.transform, false);
        lightGO.transform.localPosition = new Vector3(0f, 0.65f, 0f);
        var pl = lightGO.AddComponent<Light>();
        pl.type = LightType.Point;
        pl.color = new Color(1f, 0.86f, 0.28f);
        pl.intensity = 2.0f;
        pl.range = 4.5f;

        worldBeacon = beaconRoot.transform;
        worldBeacon.position = new Vector3(0f, 1.06f, 5.2f);
        worldBeacon.gameObject.SetActive(false);
    }

    private static GameObject CreateFlatRingObject(string name, Transform parent, float innerRadius, float outerRadius, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var mf = go.AddComponent<MeshFilter>();
        var mr = go.AddComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        if (mat != null) mr.sharedMaterial = mat;

        const int segs = 36;
        var verts = new Vector3[segs * 2];
        var uvs = new Vector2[segs * 2];
        var tris = new int[segs * 6];
        for (int i = 0; i < segs; i++)
        {
            float a = (i / (float)segs) * Mathf.PI * 2f;
            float cos = Mathf.Cos(a);
            float sin = Mathf.Sin(a);
            verts[i * 2] = new Vector3(cos * innerRadius, 0f, sin * innerRadius);
            verts[i * 2 + 1] = new Vector3(cos * outerRadius, 0f, sin * outerRadius);
            uvs[i * 2] = new Vector2(i / (float)segs, 0f);
            uvs[i * 2 + 1] = new Vector2(i / (float)segs, 1f);

            int next = (i + 1) % segs;
            int t = i * 6;
            tris[t] = i * 2;
            tris[t + 1] = i * 2 + 1;
            tris[t + 2] = next * 2 + 1;
            tris[t + 3] = i * 2;
            tris[t + 4] = next * 2 + 1;
            tris[t + 5] = next * 2;
        }

        var mesh = new Mesh { name = name + "_Mesh" };
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mf.sharedMesh = mesh;
        return go;
    }

    private void SetBarrier(bool active, Vector3 worldPos)
    {
        if (stageBarrier == null) return;
        stageBarrier.transform.position = worldPos;
        stageBarrier.gameObject.SetActive(active);
    }

    private void SetBeaconTarget(Vector3 targetPos, bool active = true)
    {
        worldBeaconActive = active;
        if (!active) return;
        if ((worldBeaconTarget - targetPos).sqrMagnitude > 0.04f)
        {
            worldBeaconTarget = targetPos;
            beaconPopAnim = 0.05f;
            if (worldBeacon != null)
                worldBeacon.position = targetPos;
        }
    }

    private void ApplyStageBarrierAndBeacon(Stage stage)
    {
        switch (stage)
        {
            case Stage.Move:
                SetBarrier(true, new Vector3(0f, 2.8f, 11.4f));
                SetBeaconTarget(new Vector3(0f, 1.06f, 5.2f), true);
                break;
            case Stage.Camera:
                // Kamera çevirme aşamasında oyuncu yürümüyor; kafa karıştırmamak için halkayı gizle
                SetBarrier(true, new Vector3(0f, 2.8f, 11.4f));
                SetBeaconTarget(Vector3.zero, false);
                break;
            case Stage.ShortJump:
                SetBarrier(true, new Vector3(0f, 2.8f, 24.1f));
                SetBeaconTarget(new Vector3(0f, 1.06f, 18.2f), true);
                break;
            case Stage.LongJump:
                // Havada görünmez duvarla zıplamayı kesme; boşluğu serbestçe aş
                SetBarrier(false, Vector3.zero);
                SetBeaconTarget(new Vector3(0f, 1.36f, 28.0f), true);
                break;
            case Stage.Interactables:
                SetBarrier(false, Vector3.zero);
                SetBeaconTarget(new Vector3(0f, 2.34f, 42.5f), true);
                break;
            case Stage.Finish:
                SetBarrier(false, Vector3.zero);
                SetBeaconTarget(new Vector3(0f, 2.56f, 65.5f), true);
                break;
            default:
                SetBarrier(false, Vector3.zero);
                SetBeaconTarget(Vector3.zero, false);
                break;
        }
    }

    private void RefreshProgressDots(int activeIdx)
    {
        if (progressDots == null) return;
        for (int i = 0; i < progressDots.Length; i++)
        {
            if (progressDots[i] == null) continue;
            var rt = progressDots[i].rectTransform;
            if (i < activeIdx)
            {
                progressDots[i].color = new Color(0.24f, 0.88f, 0.48f, 0.96f);
                rt.sizeDelta = new Vector2(18f, 18f);
            }
            else if (i == activeIdx)
            {
                progressDots[i].color = RuntimeUIFactory.Gold;
                rt.sizeDelta = new Vector2(26f, 26f);
            }
            else
            {
                progressDots[i].color = new Color(1f, 1f, 1f, 0.42f);
                rt.sizeDelta = new Vector2(16f, 16f);
            }
        }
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
            stageBadgeText.text = Loc.F("EĞİTİM  •  AŞAMA {0}/6", idx);

        bool singleJump = ControlSettings.UsesSingleJumpButton;
        bool autoCam = ControlSettings.AutoCamera;
        RectTransform targetRect = null;

        switch (currentStage)
        {
            case Stage.Move:
                titleText.text = Loc.T("1. HAREKET ETME");
                bodyText.text = Application.isMobilePlatform
                    ? TrailOptions.L("Sol tarafta ileri sürükle.", "Li aliyê çepê ber bi pêş ve bikişîne.")
                    : ControlSettings.UsesDynamicJoystick
                    ? Loc.T("Ekranın SOL yarısına dokunup sürükleyerek (veya WASD) ileri yürü.")
                    : TrailOptions.L("Sol çubuğu ileri it veya W tuşuna bas.", "Joystîka çepê bide pêş an W bitikîne.");
                targetRect = mobileControls != null ? mobileControls.JoystickRect : null;
                spotlightVisible = true;
                break;

            case Stage.Camera:
                titleText.text = Loc.T("2. KAMERA KONTROLÜ");
                if (autoCam)
                {
                    bodyText.text = Loc.T("Kamera OTOMATİK modda yolu takip eder. Sağ ekrandan sürükleyerek etrafına bakabilir veya Ayarlar'dan Manuel moda geçebilirsin.");
                    targetRect = mobileControls != null ? mobileControls.LookAreaRect : null;
                    spotlightVisible = false;
                }
                else
                {
                    bodyText.text = Application.isMobilePlatform ? TrailOptions.L("Sağda sürükleyerek kamerayı çevir.", "Li rastê bikişîne da kamerayê bizivirîne.") : Loc.T("Ekranın SAĞ yarısını sürükleyerek (veya fareyle) kamerayı çevir.");
                    targetRect = mobileControls != null ? mobileControls.LookAreaRect : null;
                    spotlightVisible = true;
                }
                break;

            case Stage.ShortJump:
                titleText.text = Loc.T("3. KISA ZIPLAMA");
                bodyText.text = singleJump
                    ? Application.isMobilePlatform ? TrailOptions.L("Zıplamaya kısa dokun.", "Kin li bişkoja bazdanê bitikîne.") : Loc.T("Tek Zıplama tuşuna KISA dokunarak (veya Space'e hafif basıp) alçak engelden atla!")
                    : Loc.T("KÜÇÜK ZIPLAMA tuşuna basarak alçak engelin üzerinden atla!");
                targetRect = mobileControls != null
                    ? (singleJump ? mobileControls.BigJumpRect : mobileControls.SmallJumpRect)
                    : null;
                spotlightVisible = true;
                break;

            case Stage.LongJump:
                titleText.text = Loc.T("4. UZUN / YÜKSEK ZIPLAMA");
                bodyText.text = singleJump
                    ? Application.isMobilePlatform ? TrailOptions.L("Zıplama tuşunu basılı tut.", "Bişkoja bazdanê bigire.") : Loc.T("Zıplama tuşuna BASILI TUTARAK (veya Space basılı) geniş boşluğu aş!")
                    : Loc.T("BÜYÜK ZIPLAMA tuşuna basarak yüksek ve geniş boşluğu aş!");
                targetRect = mobileControls != null ? mobileControls.BigJumpRect : null;
                spotlightVisible = true;
                break;

            case Stage.Interactables:
                titleText.text = Loc.T("5. BAYRAK, DİKEN VE KÖPRÜ");
                bodyText.text = Loc.T("Güneşleri topla, bayrağa dokun, dikenler inince geç ve YEŞİL DÜĞMEYE basıp köprüyü aç!");
                spotlightVisible = false;
                break;

            case Stage.Finish:
                titleText.text = Loc.T("6. ZİRVEYE ULAŞ!");
                bodyText.text = Loc.T("Köprüden geç, son güneşi kap ve bitiş kapısından 1. Seviyeye başla!");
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
                // Oyuncu biraz ilerler ilerlemez kısa zıplama aşamasına daha erken geç
                if (pos.z >= 3.2f || movedDist >= 4.0f)
                    EnterStage(Stage.Camera);
                break;

            case Stage.Camera:
                float yawDelta = thirdPersonCam != null
                    ? Mathf.Abs(Mathf.DeltaAngle(startCameraYaw, thirdPersonCam.transform.eulerAngles.y))
                    : 0f;
                if (spotlightVisible && (PlayerInputState.TouchLookHeld || PlayerInputState.Look.sqrMagnitude > 0.25f || yawDelta > 8f))
                {
                    spotlightVisible = false;
                }

                // Manuel kamerada gerçekten kamerayı çevirmeden ilerleme açılmaz!
                bool camDone = ControlSettings.AutoCamera
                    ? (elapsed > 0.8f || yawDelta > 8f)
                    : yawDelta >= 10f;
                if (camDone)
                {
                    PlayerInputState.TutorialAllowMove = true;
                    EnterStage(Stage.ShortJump);
                }
                break;

            case Stage.ShortJump:
                TrackJumpHold();
                if (PlayerInputState.JumpHeld || !player.IsGrounded)
                    spotlightVisible = false;
                if (ControlSettings.UsesSingleJumpButton)
                {
                    if (lastCompletedJumpHoldTime >= 0f && lastCompletedJumpHoldTime <= 0.24f)
                        playerHasJumpedInStage = true;
                    else if (lastCompletedJumpHoldTime > 0.24f && bodyText != null)
                        bodyText.text = Loc.T("Çok uzun bastın — kısa zıplamak için sadece KISA dokunup bırak!");
                }
                else if (PlayerInputState.JumpHeld || !player.IsGrounded)
                {
                    playerHasJumpedInStage = true;
                }

                // 1. engeli (z=16) aştığın anda halka anında 2. engelin iniş noktasına (z=22.8) geçer
                SetBeaconTarget(pos.z < 16.5f
                    ? new Vector3(0f, 1.06f, 18.2f)
                    : new Vector3(0f, 1.06f, 22.8f));

                // İki alçak engeli de aştıktan sonra Uzun Zıplama aşamasına geç
                if (playerHasJumpedInStage && pos.z >= 21.8f)
                    EnterStage(Stage.LongJump);
                break;

            case Stage.LongJump:
                TrackJumpHold();
                if (PlayerInputState.JumpHeld || !player.IsGrounded)
                    spotlightVisible = false;
                if (ControlSettings.UsesSingleJumpButton)
                {
                    if (currentJumpHoldTime >= 0.16f || lastCompletedJumpHoldTime >= 0.16f)
                        playerHasJumpedInStage = true;
                    else if (lastCompletedJumpHoldTime >= 0f && lastCompletedJumpHoldTime < 0.16f && bodyText != null)
                        bodyText.text = Loc.T("Daha uzağa zıplamak için tuşa biraz daha BASILI TUT!");
                }
                else if (PlayerInputState.JumpHeld || !player.IsGrounded)
                {
                    playerHasJumpedInStage = true;
                }

                // 1. adaya (StepPad_1A, z=28) iner inmez (z>=26.8) sıradaki hedef olan 2. adayı (z=34.4) göster
                SetBeaconTarget(pos.z < 26.8f
                    ? new Vector3(0f, 1.36f, 28.0f)
                    : new Vector3(0f, 1.76f, 34.4f));

                // 2. adaya (StepPad_1B, z=34.4) ulaşınca hemen Checkpoint & Diken aşamasına geç
                if (pos.z >= 33.2f)
                    EnterStage(Stage.Interactables);
                break;

            case Stage.Interactables:
                // Adım adım sağlam zemin hedefleri: Checkpoint (42.5) -> Yeşil Düğme (2.2, 58.5)
                bool bridgeRaised = tutorialBridgeRef != null && tutorialBridgeRef.position.y > 0.6f;
                if (bridgeRaised || pos.z >= 62.5f)
                {
                    EnterStage(Stage.Finish);
                    break;
                }

                // Checkpoint adasına (z=42.5) ulaşır ulaşmaz halkayı dikenlerin ötesindeki Yeşil Düğmeye taşı
                SetBeaconTarget(pos.z < 41.4f
                    ? new Vector3(0f, 2.34f, 42.5f)
                    : new Vector3(2.2f, 2.56f, 58.5f));
                break;

            case Stage.Finish:
                // Köprü süresi bitip aşağı indiyse ve oyuncu hâlâ gerideyse halkayı tekrar Yeşil Düğmeye döndür
                bool bridgeUp = tutorialBridgeRef == null || tutorialBridgeRef.position.y > 0.6f;
                if (!bridgeUp && pos.z < 62.5f)
                {
                    SetBeaconTarget(new Vector3(2.2f, 2.56f, 58.5f));
                    break;
                }

                // Tam blok merkezleri: Köprü 1 (65.5) -> Köprü 2 (71.5) -> Son Güneş (78.0) -> Bitiş Kapısı (86.2)
                if (pos.z < 64.4f)
                    SetBeaconTarget(new Vector3(0f, 2.56f, 65.5f));
                else if (pos.z < 70.4f)
                    SetBeaconTarget(new Vector3(0f, 2.56f, 71.5f));
                else if (pos.z < 77.0f)
                    SetBeaconTarget(new Vector3(0f, 2.56f, 78.0f));
                else
                    SetBeaconTarget(new Vector3(0f, 2.56f, 86.2f));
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
        currentSpotlightTarget = target;
        if (spotlightMat == null || canvasRect == null) return;

        if (target == null || !target.gameObject.activeInHierarchy)
        {
            spotlightVisible = false;
            return;
        }

        SyncSpotlightRectToShader(target);
    }

    private void SyncSpotlightRectToShader(RectTransform target)
    {
        if (spotlightMat == null || canvasRect == null || target == null) return;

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

        Rect cr = canvasRect.rect;
        Vector2 center = (min + max) * 0.5f;
        float w = Mathf.Max(40f, max.x - min.x);
        float h = Mathf.Max(40f, max.y - min.y);
        float aspect = w / h;

        // Joystick ve Zıplama butonları (kareye yakın oran) için TAM DAİRESEL kesit;
        // Kamera sürükleme alanı gibi geniş dikdörtgenlerde yuvarlatılmış pencere.
        const float pad = 18f;
        if (aspect >= 0.65f && aspect <= 1.55f)
        {
            float radius = Mathf.Max(w, h) * 0.5f + pad;
            spotlightBaseHalfSize = new Vector2(radius, radius);
            spotlightBaseCornerRadius = radius;
        }
        else
        {
            spotlightBaseHalfSize = new Vector2(w * 0.5f + pad, h * 0.5f + pad);
            spotlightBaseCornerRadius = Mathf.Min(56f, Mathf.Min(spotlightBaseHalfSize.x, spotlightBaseHalfSize.y));
        }

        spotlightMat.SetVector("_CanvasSize", new Vector4(cr.width, cr.height, 0f, 0f));
        spotlightMat.SetVector("_HoleCenter", new Vector4(center.x, center.y, 0f, 0f));
        spotlightMat.SetVector("_HoleHalfSize", new Vector4(spotlightBaseHalfSize.x, spotlightBaseHalfSize.y, 0f, 0f));
        spotlightMat.SetFloat("_CornerRadius", spotlightBaseCornerRadius);
    }

    private void BuildUI()
    {
        overlayCanvas = RuntimeUIFactory.CreateCanvas("TutorialOverlayCanvas", transform, 90);
        var scaler = overlayCanvas.GetComponent<UnityEngine.UI.CanvasScaler>();
        if (scaler != null) scaler.matchWidthOrHeight = 1f;
        canvasRect = overlayCanvas.GetComponent<RectTransform>();

        // Dairesel SDF Spotlight karartma katmanı (raycastTarget = false -> oyuncunun elini asla kilitlemez)
        var dimRoot = RuntimeUIFactory.CreateRect("DimRoot", overlayCanvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dimGroup = dimRoot.gameObject.AddComponent<CanvasGroup>();
        dimGroup.alpha = 0f;
        dimGroup.blocksRaycasts = false;
        dimGroup.interactable = false;

        var overlayRt = RuntimeUIFactory.CreateRect("CircleSpotlightOverlay", dimRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        spotlightOverlayImg = overlayRt.gameObject.AddComponent<Image>();
        spotlightOverlayImg.color = Color.white;
        spotlightOverlayImg.raycastTarget = false;

        Material baseMat = Resources.Load<Material>("UI/Mat_TutorialSpotlight");
        if (baseMat != null)
        {
            spotlightMat = new Material(baseMat);
        }
        else
        {
            Shader s = Shader.Find("UI/TutorialCircleSpotlight");
            if (s != null) spotlightMat = new Material(s);
        }

        if (spotlightMat != null)
        {
            spotlightMat.SetColor("_DimColor", new Color(0.03f, 0.05f, 0.10f, 0.64f));
            spotlightMat.SetColor("_RingColor", new Color(1f, 0.88f, 0.35f, 0.96f));
            spotlightMat.SetFloat("_Feather", 4.5f);
            spotlightMat.SetFloat("_RingWidth", 7.5f);
            spotlightOverlayImg.material = spotlightMat;
        }
        else
        {
            spotlightOverlayImg.color = new Color(0.03f, 0.05f, 0.10f, 0.45f);
        }

        // KUTUSUZ, büyük ve yüksek kontrastlı yüzen üst yönlendirme
        bannerCard = RuntimeUIFactory.CreateRect(
            "TutorialFloatingHeader", overlayCanvas.transform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(1180f, 180f), new Vector2(0f, -170f));

        // 6 aşamalı yüzen ilerleme noktaları (● ● ○ ○ ○ ○)
        progressDots = new Image[6];
        const float dotSpacing = 36f;
        float startX = -((progressDots.Length - 1) * dotSpacing) * 0.5f;
        for (int i = 0; i < progressDots.Length; i++)
        {
            RectTransform dotRt = RuntimeUIFactory.CreateRect(
                "StepDot_" + i, bannerCard,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(18f, 18f), new Vector2(startX + i * dotSpacing, -10f));
            var img = dotRt.gameObject.AddComponent<Image>();
            img.sprite = RuntimeUIFactory.CircleSprite();
            img.color = new Color(1f, 1f, 1f, 0.42f);
            img.raycastTarget = false;
            var dotShadow = dotRt.gameObject.AddComponent<Shadow>();
            dotShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            dotShadow.effectDistance = new Vector2(0f, -2.5f);
            progressDots[i] = img;
        }
        RefreshProgressDots((int)currentStage);

        stageBadgeText = RuntimeUIFactory.CreateLabel(
            "StageBadge", bannerCard, Loc.F("EĞİTİM  •  AŞAMA {0}/6", 1), 22, RuntimeUIFactory.Gold,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(820f, 30f), new Vector2(0f, -36f));
        var badgeOutline = stageBadgeText.gameObject.AddComponent<Outline>();
        badgeOutline.effectColor = new Color(0.03f, 0.06f, 0.12f, 0.92f);
        badgeOutline.effectDistance = new Vector2(1.8f, -1.8f);

        titleText = RuntimeUIFactory.CreateLabel(
            "StageTitle", bannerCard, Loc.T("1. HAREKET ETME"), 44, Color.white,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(1060f, 52f), new Vector2(0f, -76f));
        var titleOutline = titleText.gameObject.AddComponent<Outline>();
        titleOutline.effectColor = new Color(0.03f, 0.06f, 0.12f, 0.95f);
        titleOutline.effectDistance = new Vector2(2.6f, -2.6f);
        var titleShadow = titleText.gameObject.AddComponent<Shadow>();
        titleShadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
        titleShadow.effectDistance = new Vector2(0f, -4.5f);

        bodyText = RuntimeUIFactory.CreateLabel(
            "StageBody", bannerCard, "", 30, new Color(0.97f, 0.98f, 1f, 1f),
            TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(1080f, 76f), new Vector2(0f, -126f));
        bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
        bodyText.verticalOverflow = VerticalWrapMode.Truncate;
        bodyText.lineSpacing = 1.12f;
        bodyText.resizeTextForBestFit = true;
        bodyText.resizeTextMinSize = 22;
        bodyText.resizeTextMaxSize = 30;
        var bodyOutline = bodyText.gameObject.AddComponent<Outline>();
        bodyOutline.effectColor = new Color(0.03f, 0.06f, 0.12f, 0.95f);
        bodyOutline.effectDistance = new Vector2(2.2f, -2.2f);
        var bodyShadow = bodyText.gameObject.AddComponent<Shadow>();
        bodyShadow.effectColor = new Color(0f, 0f, 0f, 0.70f);
        bodyShadow.effectDistance = new Vector2(0f, -3.5f);

        // Sağ üstte Pause/Güneş satırının ALTINDA çakışmasız "Eğitimi Geç →" butonu
        RuntimeUIFactory.CreateButton(
            "SkipTutorialButton", overlayCanvas.transform, Loc.T("Eğitimi Geç →"),
            new Vector2(1f, 1f), new Vector2(244f, 58f), new Vector2(-190f, -142f),
            UIButtonStyle.Secondary, () =>
            {
                GameAudioManager.PlayUi(SoundId.UiConfirm);
                SceneManager.LoadScene(LevelCatalog.FirstLevelSceneName);
            }, 22);
    }
}
