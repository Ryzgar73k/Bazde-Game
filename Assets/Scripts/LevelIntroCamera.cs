using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Bölüme özel sinematik giriş kamerası.
/// Yol tamamen kodda sabit tanımlıdır; sahneye waypoint eklemek gerekmez.
/// Yolu tanımlı bölüm yüklenince kendini kurar, yol boyunca ilerler ve oyuncuya devreder.
/// Herhangi bir tuşa/dokunmaya basınca atlanabilir.
/// </summary>
[DefaultExecutionOrder(60)]
public class LevelIntroCamera : MonoBehaviour
{
    [Serializable]
    public struct PathKey
    {
        public Vector3 position;
        public Vector3 lookAt;
        public float duration; // önceki noktadan bu noktaya varış süresi (saniye)

        public PathKey(Vector3 position, Vector3 lookAt, float duration)
        {
            this.position = position;
            this.lookAt = lookAt;
            this.duration = duration;
        }
    }

    // ─── BÖLÜM BAŞINA SABİT KAMERA YOLLARI ────────────────────────────────────
    // Anahtar: sahne adı. Her yol checkpoint hattını takip eder; kamera yolun
    // biraz üstünde/yanında süzülür ve ileriye bakar.
    static readonly Dictionary<string, PathKey[]> Paths =
        new Dictionary<string, PathKey[]>(StringComparer.OrdinalIgnoreCase)
    {
        // Level1: başlangıç → CP1 (z≈53) → CP2 (x≈-17) → CP3 (z≈8) → hedef (z≈-7)
        {
            "Level1", new[]
            {
                new PathKey(new Vector3(   0.0f,  4.0f,  -8.0f), new Vector3(   0.0f,  2.0f,   4.0f), 0f),
                new PathKey(new Vector3(   3.0f,  8.0f,  25.0f), new Vector3(   0.0f,  3.0f,  45.0f), 2.2f),
                new PathKey(new Vector3(   3.0f, 10.0f,  50.0f), new Vector3(   0.0f,  2.4f,  52.6f), 2.0f),
                new PathKey(new Vector3( -10.0f, 11.0f,  60.0f), new Vector3( -16.8f,  3.0f,  51.8f), 1.8f),
                new PathKey(new Vector3( -24.0f, 13.0f,  40.0f), new Vector3( -16.8f,  4.0f,  25.0f), 2.2f),
                new PathKey(new Vector3( -24.0f, 16.0f,  12.0f), new Vector3( -16.8f,  7.8f,   7.6f), 2.0f),
                new PathKey(new Vector3( -16.8f, 21.0f, -14.0f), new Vector3( -16.8f, 12.3f,  -6.7f), 2.0f),
            }
        },
        // Level2: başlangıç → CP1 (x≈0) → CP2 (x≈31) → CP3 (x≈65) → hedef (z≈74)
        {
            "Level2", new[]
            {
                new PathKey(new Vector3(   0.0f,  4.0f,  -8.0f), new Vector3(   0.0f,  2.0f,   4.0f), 0f),
                new PathKey(new Vector3(   0.0f,  7.0f,  20.0f), new Vector3(   0.0f,  3.0f,  36.0f), 2.0f),
                new PathKey(new Vector3(  16.0f,  9.0f,  44.0f), new Vector3(  31.4f,  4.4f,  37.6f), 2.2f),
                new PathKey(new Vector3(  40.0f, 10.0f,  44.0f), new Vector3(  55.0f,  5.0f,  37.6f), 2.0f),
                new PathKey(new Vector3(  58.0f, 12.0f,  50.0f), new Vector3(  65.4f,  5.1f,  37.6f), 1.8f),
                new PathKey(new Vector3(  65.4f, 17.0f,  60.0f), new Vector3(  65.4f,  8.0f,  45.0f), 1.8f),
                new PathKey(new Vector3(  65.4f, 22.0f,  80.0f), new Vector3(  65.4f, 13.0f,  74.1f), 1.8f),
            }
        },
        // Level3: checkpoint hattı z ≈ 0 → 36 → 93 → 133 → 182 → hedef 213
        {
            "Level3", new[]
            {
                new PathKey(new Vector3(  0.0f,  3.2f,  -8.0f), new Vector3( 0.0f,  2.0f,   4.0f), 0f),
                new PathKey(new Vector3(  3.5f,  7.0f,  22.0f), new Vector3( 0.0f,  4.5f,  40.0f), 2.4f),
                new PathKey(new Vector3( -4.0f, 10.0f,  60.0f), new Vector3( 0.0f,  7.0f,  85.0f), 2.4f),
                new PathKey(new Vector3(  4.0f, 16.0f, 105.0f), new Vector3( 0.0f, 10.0f, 125.0f), 2.2f),
                new PathKey(new Vector3( -4.0f, 24.0f, 145.0f), new Vector3( 0.0f, 20.0f, 165.0f), 2.0f),
                new PathKey(new Vector3(  3.0f, 27.0f, 185.0f), new Vector3( 0.0f, 22.0f, 205.0f), 1.8f),
                new PathKey(new Vector3(  0.0f, 32.0f, 208.0f), new Vector3( 0.0f, 26.0f, 220.0f), 1.8f),
            }
        },
    };

    public static bool HasPath(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName) && Paths.ContainsKey(sceneName);
    }

    PathKey[] path;

    [Header("Zamanlama")]
    public float startDelay = 0.35f;
    public float skipGrace = 0.4f;
    public float handoffFade = 0.3f;

    [Header("Atla")]
    public bool allowSkip = true;

    [Header("Yükseklik / Çarpışma")]
    [Tooltip("Kamera, altındaki en üst cismin en az bu kadar üzerinde tutulur.")]
    public float heightClearance = 2.0f;
    [Tooltip("Yükseklik ölçümü için yukarıdan aşağı ışın başlangıcı.")]
    public float heightProbeHeight = 150f;
    public LayerMask collisionMask = ~0;

    ThirdPersonCamera followCamera;
    PlayerController player;
    Camera cam;

    bool previousInputBlocked;
    bool previousCanControl;
    GameObject mobileControls;
    bool mobileControlsWereActive;
    LevelHUD hud;

    GameObject fadeRoot;
    CanvasGroup fadeGroup;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (!HasPath(SceneManager.GetActiveScene().name))
            return;
        if (UnityEngine.Object.FindAnyObjectByType<LevelIntroCamera>() != null)
            return;

        var go = new GameObject("Level Intro Camera");
        go.AddComponent<LevelIntroCamera>();
    }

    IEnumerator Start()
    {
        if (!Paths.TryGetValue(SceneManager.GetActiveScene().name, out path) || path.Length < 2)
        {
            Destroy(gameObject);
            yield break;
        }

        // Sahne yüklenirken kamera ve oyuncu henüz oluşmamış olabilir.
        float wait = 0f;
        while (wait < 5f && (Camera.main == null || FindAnyObjectByType<PlayerController>() == null))
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }

        cam = Camera.main;
        player = FindAnyObjectByType<PlayerController>();
        if (cam == null || player == null)
        {
            Destroy(gameObject);
            yield break;
        }

        followCamera = cam.GetComponent<ThirdPersonCamera>();
        if (followCamera == null) followCamera = FindAnyObjectByType<ThirdPersonCamera>();

        BeginIntro();

        // İlk karelerde sahne ışıkları/materyalleri otursun, sonra kısa bir bekleme.
        yield return null;
        yield return null;

        float delay = 0f;
        while (delay < startDelay)
        {
            if (PauseMenuUI.IsPaused) { yield return null; continue; }
            delay += Time.unscaledDeltaTime;
            yield return null;
        }

        float total = TotalDuration();
        float t = 0f;
        bool skipped = false;

        while (t < total)
        {
            if (PauseMenuUI.IsPaused) { yield return null; continue; }

            if (allowSkip && t > skipGrace && SkipPressed())
            {
                skipped = true;
                break;
            }

            t += Time.deltaTime;
            ApplyPose(Mathf.Min(t, total));
            yield return null;
        }

        ApplyPose(total);

        if (!skipped)
            yield return FadeToGameplay();
        else
            SnapToGameplay();

        FinishIntro();
        Destroy(gameObject);
    }

    void BeginIntro()
    {
        previousInputBlocked = PlayerInputState.InputBlocked;
        PlayerInputState.InputBlocked = true;

        previousCanControl = player.canControl;
        player.canControl = false;

        if (followCamera != null) followCamera.enabled = false;

        if (!Application.isMobilePlatform)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        var mobile = FindAnyObjectByType<MobileControlsUI>();
        if (mobile != null)
        {
            mobileControls = mobile.gameObject;
            mobileControlsWereActive = mobileControls.activeSelf;
            mobileControls.SetActive(false);
        }

        hud = LevelHUD.Instance != null ? LevelHUD.Instance : FindAnyObjectByType<LevelHUD>();
        if (hud != null) hud.SetHudVisible(false);

        ApplyPose(0f);
    }

    void FinishIntro()
    {
        PlayerInputState.InputBlocked = previousInputBlocked;
        if (player != null) player.canControl = previousCanControl;
        if (followCamera != null) followCamera.enabled = true;
        if (mobileControls != null) mobileControls.SetActive(mobileControlsWereActive);
        if (hud != null) hud.SetHudVisible(true);
        if (fadeRoot != null) Destroy(fadeRoot);
    }

    float TotalDuration()
    {
        float total = 0f;
        for (int i = 1; i < path.Length; i++) total += path[i].duration;
        return total;
    }

    void ApplyPose(float t)
    {
        if (path == null || path.Length < 2) return;

        int seg = 1;
        float acc = 0f;
        while (seg < path.Length - 1 && t > acc + path[seg].duration)
        {
            acc += path[seg].duration;
            seg++;
        }

        float u = path[seg].duration > 0.0001f
            ? Mathf.Clamp01((t - acc) / path[seg].duration)
            : 1f;

        int i0 = Mathf.Max(0, seg - 2);
        int i1 = seg - 1;
        int i2 = seg;
        int i3 = Mathf.Min(path.Length - 1, seg + 1);

        Vector3 pos = CatmullRom(
            path[i0].position, path[i1].position,
            path[i2].position, path[i3].position, u);

        Vector3 look = Vector3.Lerp(path[i1].lookAt, path[i2].lookAt, SmoothStep(u));

        pos = ResolveCameraHeight(pos);

        Vector3 forward = look - pos;
        Quaternion rot = forward.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(forward.normalized, Vector3.up)
            : cam.transform.rotation;

        // Pozu boş intro nesnesine değil, gerçek kameraya uygula.
        cam.transform.SetPositionAndRotation(pos, rot);
    }

    /// <summary>
    /// Kameranın altındaki en üst cismi bulur ve kamera yüksekliğini onun üzerine taşır.
    /// Böylece kaya/ağaç gibi nesnelerin içinden geçmek yerine üstlerinden süzülür.
    /// </summary>
    Vector3 ResolveCameraHeight(Vector3 desired)
    {
        Vector3 origin = desired + Vector3.up * heightProbeHeight;
        float maxDistance = heightProbeHeight * 2f;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, maxDistance,
                collisionMask, QueryTriggerInteraction.Ignore))
        {
            float minY = hit.point.y + heightClearance;
            if (desired.y < minY) desired.y = minY;
        }

        return desired;
    }

    static float SmoothStep(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * (
            2f * p1 +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    static bool SkipPressed()
    {
        var kb = Keyboard.current;
        if (kb != null)
        {
            // ESC duraklatmaya gitsin, sinematiği atlamasın.
            if (kb.escapeKey.wasPressedThisFrame) return false;
            if (kb.anyKey.wasPressedThisFrame) return true;
        }

        var mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            return true;

        var touch = Touchscreen.current;
        if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            return true;

        var gamepad = Gamepad.current;
        if (gamepad != null && (gamepad.buttonSouth.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame))
            return true;

        return false;
    }

    IEnumerator FadeToGameplay()
    {
        CreateFadeOverlay();

        yield return Fade(0f, 1f, handoffFade);

        SnapToGameplay();

        yield return Fade(1f, 0f, handoffFade * 1.2f);
    }

    void SnapToGameplay()
    {
        if (followCamera == null) return;
        followCamera.ResetView();
    }

    void CreateFadeOverlay()
    {
        if (fadeRoot != null) return;

        fadeRoot = new GameObject("Level Intro Fade", typeof(Canvas), typeof(CanvasGroup));
        var canvas = fadeRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;

        fadeGroup = fadeRoot.GetComponent<CanvasGroup>();
        fadeGroup.alpha = 0f;
        fadeGroup.blocksRaycasts = false;
        fadeGroup.interactable = false;

        var imageGO = new GameObject("Black", typeof(Image));
        imageGO.transform.SetParent(fadeRoot.transform, false);
        var image = imageGO.GetComponent<Image>();
        image.color = Color.black;

        var rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        if (fadeGroup == null) yield break;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duration);
            fadeGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t));
            yield return null;
        }
        fadeGroup.alpha = to;
    }
}
