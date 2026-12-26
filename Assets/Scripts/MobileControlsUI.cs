using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Çalışma anında mobil kontrolleri oluşturur:
/// - Solda (içe doğru konumlandırılmış) Kürdistan kartallı analog joystick + dönen 21 ışınlı Güneş kolu
/// - Sağda (içe doğru konumlandırılmış) büyük Hilavêtin (tam zıplama) ve küçük Hilavêtin (kısa zıplama) butonları
/// - Sağ alanda çoklu dokunuşlu kamera döndürme
/// </summary>
public class MobileControlsUI : MonoBehaviour
{
    public bool showOnDesktop = true; // Editörde test için açık bırak

    private RectTransform bigJumpRect;
    private RectTransform smallJumpRect;
    private VirtualJoystick joystick;
    private RectTransform dynamicTouchArea;
    private RectTransform lookAreaRect;
    private Image joystickBgImage;

    private bool tutorialShowJoystick = true;
    private bool tutorialShowSmallJump = true;
    private bool tutorialShowBigJump = true;

    public RectTransform BigJumpRect => bigJumpRect;
    public RectTransform SmallJumpRect => smallJumpRect;
    public RectTransform JoystickRect => joystick != null ? joystick.background : null;
    public RectTransform LookAreaRect => lookAreaRect;

    /// <summary>Tutorial aşamalarına göre ekrandaki dokunmatik tuşları kademeli görünür yapar.</summary>
    public void SetTutorialVisibility(bool showJoystick, bool showSmallJump, bool showBigJump)
    {
        tutorialShowJoystick = showJoystick;
        tutorialShowSmallJump = showSmallJump;
        tutorialShowBigJump = showBigJump;
        ApplyControlSettings();
    }

    void OnEnable()
    {
        // Ayarlar değiştiği anda (Pause sırasında timeScale = 0 olsa bile) düzeni uygula.
        ControlSettings.OnSettingsChanged += ApplyControlSettings;
        // Duraklatma sırasında kaçırılan değişiklikleri devam ederken aynı karede uygula.
        ApplyControlSettings();
    }

    void OnDisable()
    {
        ControlSettings.OnSettingsChanged -= ApplyControlSettings;
    }

    /// <summary>Zıplama/joystick modu değişince düzeni aynı karede günceller.</summary>
    void ApplyControlSettings()
    {
        bool single = ControlSettings.UsesSingleJumpButton;
        if (smallJumpRect != null) smallJumpRect.gameObject.SetActive(!single && tutorialShowSmallJump);
        if (bigJumpRect != null) bigJumpRect.gameObject.SetActive(tutorialShowBigJump);

        bool dynamicJoy = ControlSettings.UsesDynamicJoystick;
        if (joystick != null)
        {
            joystick.dynamicJoystick = dynamicJoy;
            if (joystick.background != null)
                joystick.background.gameObject.SetActive(tutorialShowJoystick);
        }
        if (dynamicTouchArea != null) dynamicTouchArea.gameObject.SetActive(dynamicJoy && tutorialShowJoystick);
        if (joystickBgImage != null) joystickBgImage.raycastTarget = !dynamicJoy && tutorialShowJoystick;
        if (joystick != null && !dynamicJoy && joystick.background != null)
            joystick.background.anchoredPosition = joystick.homeAnchoredPosition;
    }

    private const string LeftJoystickSpritePath = "UI/Mobile/left-joystick";
    private const string SunHandleSpritePath = "UI/Mobile/sun";
    private const string BigJumpSpritePath = "UI/Mobile/high-jump";
    private const string SmallJumpSpritePath = "UI/Mobile/jump2";

    void Awake()
    {
        EnsureEventSystem();
    }

    void Start()
    {
        if (!showOnDesktop && !Application.isMobilePlatform) return;

        EnsureEventSystem();

        var canvasGO = new GameObject("MobileControlsCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.transform.SetParent(transform, false);

        // Kamera döndürme alanı (ekranın sağ yarısı, çoklu dokunuş destekli)
        lookAreaRect = CreateRect("LookArea", canvasGO.transform, new Vector2(0.5f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        AddImage(lookAreaRect.gameObject, new Color(0, 0, 0, 0));
        lookAreaRect.gameObject.AddComponent<LookPad>();

        // 1. SOL ANALOG JOYSTICK (daha içe ve yukarı konumlandırılmış, kartallı arka plan + dönen güneş kolu)
        Sprite joyBgSprite = LoadMobileSprite(LeftJoystickSpritePath);
        Sprite sunSprite = LoadMobileSprite(SunHandleSpritePath);

        var joyBg = CreateRect("Joystick", canvasGO.transform, Vector2.zero, Vector2.zero, new Vector2(340, 340), new Vector2(315, 325));
        joyBg.anchorMin = joyBg.anchorMax = Vector2.zero;
        joyBg.pivot = new Vector2(0.5f, 0.5f);
        var joyBgImg = AddSpriteOrCircleImage(joyBg.gameObject, joyBgSprite, new Color(1, 1, 1, 0.96f), new Color(1, 1, 1, 0.22f));
        joyBgImg.preserveAspect = true;

        var handle = CreateRect("SunHandle", joyBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(148, 148), Vector2.zero);
        var handleImg = AddSpriteOrCircleImage(handle.gameObject, sunSprite, Color.white, new Color(1, 0.85f, 0.15f, 0.9f));
        handleImg.preserveAspect = true;
        handleImg.raycastTarget = false;

        // Dinamik modda dokunma alanı: ekranın SOL YARISI (0,0)-(0.5,1).
        // Sabit modda joystick kendi görselinin üzerinden dokunma alır.
        // Not: stretch anchor'da offset'ler zaten sıfır; localPosition atamak alanı kaydırır.
        var dynamicTouchArea = CreateRect("DynamicJoystickArea", canvasGO.transform,
            new Vector2(0f, 0f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
        var dynAreaImg = AddImage(dynamicTouchArea.gameObject, new Color(0, 0, 0, 0));
        dynAreaImg.raycastTarget = true;

        var joy = joyBg.gameObject.AddComponent<VirtualJoystick>();
        joy.handle = handle;
        joy.radius = 122f;
        joy.idleSpinSpeed = 16f;
        joy.activeSpinSpeed = 165f;
        joy.background = joyBg;
        joy.dynamicTouchArea = dynamicTouchArea;
        joy.homeAnchoredPosition = new Vector2(315f, 325f);
        joy.dynamicJoystick = ControlSettings.UsesDynamicJoystick;

        var dynArea = dynamicTouchArea.gameObject.AddComponent<DynamicJoystickArea>();
        dynArea.joystick = joy;

        dynamicTouchArea.gameObject.SetActive(joy.dynamicJoystick);
        joyBgImg.raycastTarget = !joy.dynamicJoystick;
        joystick = joy;
        this.dynamicTouchArea = dynamicTouchArea;
        joystickBgImage = joyBgImg;

        // 2. SAĞ BÜYÜK ZIPLAMA BUTONU (Hilavêtin - Tam / Yüksek Zıplama, daha içe doğru)
        Sprite bigJumpSprite = TrailOptions.Arrow(true);
        var bigJump = CreateImageButton("BigJumpButton", canvasGO.transform, bigJumpSprite, "Hilavêtin", new Vector2(-315, 365), new Vector2(245, 245));
        var bigJumpHb = bigJump.gameObject.AddComponent<HoldButton>();
        bigJumpHb.pressScale = 0.92f;
        bigJumpHb.onDown = () =>
        {
            TrailOptions.Tap();
            PlayerInputState.LastJumpFromTouch = true;
            PlayerInputState.LastJumpWasSmall = false;
            PlayerInputState.TouchJumpPressed = true;
            PlayerInputState.TouchJumpHeld = true;
        };
        bigJumpHb.onUp = () => PlayerInputState.TouchJumpHeld = false;
        bigJumpRect = bigJump;

        // 3. SAĞ KÜÇÜK ZIPLAMA BUTONU (Hilavêtin - Kısa / Alçak Zıplama, büyük butonun sol altında)
        Sprite smallJumpSprite = TrailOptions.Arrow(false);
        var smallJump = CreateImageButton("SmallJumpButton", canvasGO.transform, smallJumpSprite, "Hilavêtin", new Vector2(-470, 225), new Vector2(128, 128));
        var smallJumpHb = smallJump.gameObject.AddComponent<HoldButton>();
        smallJumpHb.pressScale = 0.90f;
        smallJumpHb.onDown = () =>
        {
            TrailOptions.Tap();
            PlayerInputState.LastJumpFromTouch = true;
            PlayerInputState.LastJumpWasSmall = true;
            PlayerInputState.TouchJumpPressed = true;
            PlayerInputState.TouchJumpHeld = false;
        };
        smallJumpHb.onUp = () => PlayerInputState.TouchJumpHeld = false;
        smallJumpRect = smallJump;
        TrailScenery.Ensure();
        layoutRoot = (RectTransform)canvasGO.transform;
        ApplyLayout();

        ApplyControlSettings();
    }

    RectTransform layoutRoot;
    Rect lastSafe;
    int revision = -1;
    void LateUpdate()
    {
        if(layoutRoot && (lastSafe != Screen.safeArea || revision != TrailOptions.Revision)) ApplyLayout();
    }

    void ApplyLayout()
    {
        lastSafe = Screen.safeArea;
        revision = TrailOptions.Revision;
        float scale = TrailOptions.Size;
        float units = 1f / Mathf.Max(.01f, layoutRoot.GetComponent<Canvas>().scaleFactor);
        float bottom = lastSafe.yMin * units + TrailOptions.Height;
        float inset = TrailOptions.Inset;
        float x = lastSafe.xMin * units + inset;
        float right = (Screen.width - lastSafe.xMax) * units + inset;
        joystick.homeAnchoredPosition = new Vector2(x + 234*scale, bottom + 227*scale);
        joystick.background.anchoredPosition = joystick.homeAnchoredPosition;
        joystick.background.sizeDelta = Vector2.one * (276 * scale);
        joystick.handle.sizeDelta = Vector2.one * (124 * scale);
        joystick.radius = 98 * scale;
        joystickBgImage.color = new Color(1,1,1,TrailOptions.Alpha * .56f);
        bigJumpRect.sizeDelta = Vector2.one * (209*scale);
        smallJumpRect.sizeDelta = Vector2.one * (158*scale);
        bigJumpRect.anchoredPosition = new Vector2(-right - 184*scale, bottom + 265*scale);
        smallJumpRect.anchoredPosition = new Vector2(-right - 358*scale, bottom + 139*scale);
        foreach (var rect in new[]{smallJumpRect,bigJumpRect,joystick.handle})
            rect.GetComponent<Image>().color = new Color(1,1,1,TrailOptions.Alpha);
    }

    static Sprite LoadMobileSprite(string resourcePath)
    {
        var sp = Resources.Load<Sprite>(resourcePath);
        if (sp != null) return sp;

        var tex = Resources.Load<Texture2D>(resourcePath);
        if (tex != null)
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));

        return null;
    }

    static void EnsureEventSystem()
    {
        var es = Object.FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            var esGO = new GameObject("EventSystem", typeof(EventSystem));
            es = esGO.GetComponent<EventSystem>();
        }

        var inputModule = es.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
            inputModule = es.gameObject.AddComponent<InputSystemUIInputModule>();

        if (inputModule.actionsAsset == null)
            inputModule.AssignDefaultActions();
    }

    // ---------- yardımcılar ----------
    static RectTransform CreateRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        if (aMin == aMax || size != Vector2.zero) { rt.sizeDelta = size; rt.anchoredPosition = pos; }
        else { rt.offsetMin = rt.offsetMax = Vector2.zero; }
        return rt;
    }

    static Image AddImage(GameObject go, Color c, bool circle = false)
    {
        var img = go.AddComponent<Image>();
        img.color = c;
        if (circle) img.sprite = CircleSprite();
        return img;
    }

    static Image AddSpriteOrCircleImage(GameObject go, Sprite sprite, Color spriteTint, Color fallbackColor)
    {
        var img = go.AddComponent<Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
            img.color = spriteTint;
        }
        else
        {
            img.sprite = CircleSprite();
            img.color = fallbackColor;
        }
        return img;
    }

    static RectTransform CreateImageButton(string name, Transform parent, Sprite sprite, string fallbackLabel, Vector2 pos, Vector2 size)
    {
        var rt = CreateRect(name, parent, new Vector2(1, 0), new Vector2(1, 0), size, pos);
        rt.pivot = new Vector2(0.5f, 0.5f);

        var img = AddSpriteOrCircleImage(rt.gameObject, sprite, new Color(1, 1, 1, 0.96f), new Color(1, 1, 1, 0.35f));
        img.preserveAspect = true;

        // Görsel yüklendiyse üzerindeki yazı zaten mevcut; yalnızca fallback durumunda metin oluştur
        if (sprite == null)
        {
            var textRT = CreateRect("Label", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var txt = textRT.gameObject.AddComponent<Text>();
            txt.text = fallbackLabel;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = Mathf.RoundToInt(size.x * 0.18f);
            txt.color = Color.white;
            txt.raycastTarget = false;
        }
        return rt;
    }

    static Sprite circleSprite;
    static Sprite CircleSprite()
    {
        if (circleSprite != null) return circleSprite;
        const int s = 128;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        float r = s / 2f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d)));
            }
        tex.Apply();
        circleSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        return circleSprite;
    }
}

/// <summary>Sanal joystick: PlayerInputState.TouchMove değerini yazar ve güneş kolunu döndürür.</summary>
public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform handle;
    public float radius = 122f;
    public float idleSpinSpeed = 16f;
    public float activeSpinSpeed = 165f;

    [Header("Dinamik Mod")]
    public RectTransform background;             // Dokunuşla taşınacak arka plan (joystick gövdesi)
    public RectTransform dynamicTouchArea;       // Sol yarıdaki görünmez dokunma alanı
    public Vector2 homeAnchoredPosition;         // Bırakınca dönülecek dinlenme konumu
    public bool dynamicJoystick;

    RectTransform rt;
    int activePointerId = int.MinValue;
    Vector2 currentInput;
    Vector2 dynamicCenterOffset;

    /// <summary>Bu joystick şu anda bir parmak tarafından sahiplenilmiş mi?</summary>
    public bool IsHeld => activePointerId != int.MinValue;

    void Awake()
    {
        rt = (RectTransform)transform;
        if (homeAnchoredPosition == Vector2.zero)
            homeAnchoredPosition = rt.anchoredPosition;
    }

    void Update()
    {
        if (handle == null) return;
        float mag = currentInput.magnitude;
        float dir = Mathf.Abs(currentInput.x) > 0.08f ? -Mathf.Sign(currentInput.x) : -1f;
        float spin = mag > 0.05f ? activeSpinSpeed * mag * dir : -idleSpinSpeed;
        handle.Rotate(0f, 0f, spin * Time.unscaledDeltaTime);
    }

    void OnDisable()
    {
        activePointerId = int.MinValue;
        currentInput = Vector2.zero;
        if (handle != null) handle.anchoredPosition = Vector2.zero;
        PlayerInputState.TouchMove = Vector2.zero;
        if (dynamicJoystick && background != null) background.anchoredPosition = homeAnchoredPosition;
    }

    public void OnPointerDown(PointerEventData e)
    {
        // Dinamik modda dokunma alanı yönetir; gövde kendi başına dokunma almaz.
        if (dynamicJoystick) return;
        if (activePointerId != int.MinValue) return;
        activePointerId = e.pointerId;
        OnDrag(e);
    }

    public void OnDrag(PointerEventData e)
    {
        if (dynamicJoystick) return;
        if (e.pointerId != activePointerId) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out Vector2 local);
        Vector2 v = Vector2.ClampMagnitude(local, radius);
        handle.anchoredPosition = v;
        currentInput = v / radius;
        PlayerInputState.TouchMove = currentInput;
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (dynamicJoystick) return;
        if (e.pointerId != activePointerId) return;
        activePointerId = int.MinValue;
        currentInput = Vector2.zero;
        handle.anchoredPosition = Vector2.zero;
        PlayerInputState.TouchMove = Vector2.zero;
    }

    // ---------- Dinamik mod API (DynamicJoystickArea tarafından çağrılır) ----------

    /// <summary>Dinamik dokunuş başlatır: joystick gövdesini dokunulan noktaya taşır.</summary>
    public bool DynamicBegin(Vector2 screenPoint, Camera cam, int pointerId)
    {
        if (activePointerId != int.MinValue) return false;
        activePointerId = pointerId;
        MoveBackgroundTo(screenPoint, cam);
        DynamicUpdate(screenPoint, cam);
        return true;
    }

    /// <summary>Dokunuş sürüklendiğinde yönü günceller.</summary>
    public void DynamicUpdate(Vector2 screenPoint, Camera cam)
    {
        if (background == null || handle == null) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(background, screenPoint, cam, out Vector2 local);
        Vector2 v = Vector2.ClampMagnitude(local - dynamicCenterOffset, radius);
        handle.anchoredPosition = v;
        currentInput = v / radius;
        PlayerInputState.TouchMove = currentInput;
    }

    /// <summary>Dokunuş bittiğinde gövdeyi dinlenme konumuna döndürür.</summary>
    public void DynamicEnd(int pointerId)
    {
        if (pointerId != activePointerId) return;
        activePointerId = int.MinValue;
        currentInput = Vector2.zero;
        if (handle != null) handle.anchoredPosition = Vector2.zero;
        PlayerInputState.TouchMove = Vector2.zero;
        if (background != null) background.anchoredPosition = homeAnchoredPosition;
    }

    void MoveBackgroundTo(Vector2 screenPoint, Camera cam)
    {
        if (background == null) return;
        RectTransform parentRt = background.parent as RectTransform;
        if (parentRt == null) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, screenPoint, cam, out Vector2 pLocal))
        {
            // background anchori (0,0) sol-alt kose -> anchoredPosition = yerel nokta - kose
            Vector2 anchorPos = pLocal - parentRt.rect.min;
            Vector2 half = background.sizeDelta * 0.5f;
            Rect pr = parentRt.rect;
            anchorPos.x = Mathf.Clamp(anchorPos.x, half.x, pr.width - half.x);
            anchorPos.y = Mathf.Clamp(anchorPos.y, half.y, pr.height - half.y);
            background.anchoredPosition = anchorPos;
        }

        // Kenara sınırlandığı için merkez kaydıysa, kaymayı sakla: ilk dokunuş yine tam sıfır olsun.
        RectTransformUtility.ScreenPointToLocalPointInRectangle(background, screenPoint, cam, out Vector2 inBg);
        dynamicCenterOffset = inBg;
    }
}

/// <summary>
/// Dinamik joystick dokunma alanı: sol taraftaki görünmez alanı kaplar,
/// ilk dokunuşu sahiplenir ve ilgili <see cref="VirtualJoystick"/>'i yönetir.
/// Sabit modda tüm olayları yok sayar (joystick kendi gövdesinden çalışır).
/// </summary>
public class DynamicJoystickArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public VirtualJoystick joystick;
    int activePointerId = int.MinValue;

    void OnDisable()
    {
        if (joystick != null && activePointerId != int.MinValue)
            joystick.DynamicEnd(activePointerId);
        activePointerId = int.MinValue;
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (joystick == null || !joystick.dynamicJoystick) return;
        if (activePointerId != int.MinValue) return;
        if (joystick.DynamicBegin(e.position, e.pressEventCamera, e.pointerId))
            activePointerId = e.pointerId;
    }

    public void OnDrag(PointerEventData e)
    {
        if (joystick == null || !joystick.dynamicJoystick) return;
        if (e.pointerId != activePointerId) return;
        joystick.DynamicUpdate(e.position, e.pressEventCamera);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (joystick == null) return;
        if (e.pointerId != activePointerId) return;
        joystick.DynamicEnd(activePointerId);
        activePointerId = int.MinValue;
    }
}

/// <summary>Kamera döndürmek için çoklu dokunuş destekli sürükleme alanı.</summary>
public class LookPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    int activePointerId = int.MinValue;

    void OnDisable()
    {
        activePointerId = int.MinValue;
        PlayerInputState.TouchLookHeld = false;
    }

    public void OnPointerDown(PointerEventData e)
    {
        // Yalnızca boştayken tek parmak sahiplenir; diğer parmaklar kamera alanını kullanabilir.
        if (activePointerId != int.MinValue) return;
        activePointerId = e.pointerId;
        PlayerInputState.TouchLookHeld = true;
    }

    public void OnDrag(PointerEventData e)
    {
        // Sıkı takip: yalnızca bu alanı sahiplenen parmağın sürüklemesi kameraya gider.
        if (e.pointerId == activePointerId) PlayerInputState.TouchLookDelta += e.delta;
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId != activePointerId) return;
        activePointerId = int.MinValue;
        PlayerInputState.TouchLookHeld = false;
    }
}

/// <summary>Basma/bırakma olaylarını bildiren tek parmak izlemeli buton (basış ölçek efektli).</summary>
public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public System.Action onDown, onUp;
    public float pressScale = 0.92f;
    int activePointerId = int.MinValue;
    Vector3 baseScale = Vector3.one;

    void Awake() { baseScale = transform.localScale; }

    void OnDisable()
    {
        if (activePointerId != int.MinValue)
        {
            activePointerId = int.MinValue;
            transform.localScale = baseScale;
            onUp?.Invoke();
        }
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (activePointerId != int.MinValue) return;
        activePointerId = e.pointerId;
        transform.localScale = baseScale * pressScale;
        onDown?.Invoke();
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId != activePointerId) return;
        activePointerId = int.MinValue;
        transform.localScale = baseScale;
        onUp?.Invoke();
    }
}
