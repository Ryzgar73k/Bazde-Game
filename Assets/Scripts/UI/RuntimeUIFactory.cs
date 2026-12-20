using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Zagros / Newroz Low-Poly UI için standart buton stilleri.
/// </summary>
public enum UIButtonStyle
{
    Primary,
    Highlight,
    Secondary,
    Danger
}

/// <summary>
/// Ana menü, Pause, Ayarlar, HUD, Victory ve Tutorial ekranlarının ortak Zagros / Newroz Low-Poly UI üreticisi.
/// Tüm paneller New Input System'in InputSystemUIInputModule'ünü kullanır.
/// </summary>
public static class RuntimeUIFactory
{
    public static readonly Color PanelColor = new Color(0.09f, 0.12f, 0.18f, 0.96f);
    public static readonly Color SubCardColor = new Color(0.13f, 0.17f, 0.25f, 0.96f);
    public static readonly Color Gold = new Color(0.98f, 0.78f, 0.22f, 1f);
    public static readonly Color Green = new Color(0.16f, 0.73f, 0.38f, 1f);
    public static readonly Color Red = new Color(0.85f, 0.26f, 0.29f, 1f);
    public static readonly Color Blue = new Color(0.22f, 0.56f, 0.90f, 1f);
    public static readonly Color TextLight = new Color(0.98f, 0.99f, 1.00f, 1f);
    public static readonly Color TextDark = new Color(0.11f, 0.07f, 0.01f, 1f);
    public static readonly Color TextMuted = new Color(0.84f, 0.88f, 0.95f, 1f);
    public static readonly Color ButtonDark = new Color(0.20f, 0.26f, 0.36f, 1f);
    public static readonly Color ButtonLocked = new Color(0.11f, 0.14f, 0.20f, 0.88f);

    public const float SafeMarginX = 72f;
    public const float SafeMarginY = 52f;

    private static readonly Dictionary<string, Sprite> uiSpriteCache = new Dictionary<string, Sprite>();
    private static Sprite roundedSprite;
    private static Sprite circleSprite;
    private static Font cachedGameFont;
    private static bool fontLookupDone;
    private static Font cachedBodyFont;
    private static bool bodyFontLookupDone;

    public static Font GameFont
    {
        get
        {
            if (!fontLookupDone)
            {
                fontLookupDone = true;
                cachedGameFont = Resources.Load<Font>("Fonts/BazdeGameFont");
            }
            return cachedGameFont
                ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                ?? Font.CreateDynamicFontFromOSFont("Arial", 28);
        }
    }

    public static Font BodyFont
    {
        get
        {
            if (!bodyFontLookupDone)
            {
                bodyFontLookupDone = true;
                cachedBodyFont = Resources.Load<Font>("Fonts/BazdeBodyFont");
            }
            return cachedBodyFont ?? GameFont;
        }
    }

    public static void EnsureEventSystem()
    {
        EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            var eventSystemGO = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem = eventSystemGO.GetComponent<EventSystem>();
        }

        var inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
            inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();

        if (inputModule.actionsAsset == null)
            inputModule.AssignDefaultActions();

        var legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
        if (legacyModule != null)
            Object.Destroy(legacyModule);
    }

    public static Canvas CreateCanvas(string name, Transform parent, int sortingOrder)
    {
        var canvasGO = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        if (parent != null)
            canvasGO.transform.SetParent(parent, false);

        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        return canvas;
    }

    public static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;

        if (anchorMin == anchorMax || size != Vector2.zero)
        {
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }
        else
        {
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        return rect;
    }

    /// <summary>
    /// Assets/Resources/UI altındaki Zagros Low-Poly sprite'larını yükler.
    /// Unity TextureImporter henüz Sprite'a çevirmemişse Texture2D'den 9-slice Sprite üretir.
    /// </summary>
    public static Sprite LoadUiSprite(string resourceName, int sliceBorder = 0)
    {
        if (string.IsNullOrEmpty(resourceName)) return null;
        string cacheKey = resourceName + "_" + sliceBorder;
        if (uiSpriteCache.TryGetValue(cacheKey, out Sprite cached) && cached != null)
            return cached;

        Sprite sprite = Resources.Load<Sprite>("UI/" + resourceName);
        if (sprite == null)
        {
            Texture2D tex = Resources.Load<Texture2D>("UI/" + resourceName);
            if (tex != null)
            {
                Vector4 border = sliceBorder > 0
                    ? new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder)
                    : Vector4.zero;
                sprite = Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0,
                    SpriteMeshType.FullRect,
                    border);
            }
        }

        if (sprite != null)
            uiSpriteCache[cacheKey] = sprite;
        return sprite;
    }

    public static Image CreateImage(RectTransform rect, Color color, bool rounded = false, bool raycastTarget = true)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = raycastTarget;

        if (!rounded)
        {
            image.color = color;
            return image;
        }

        bool isDarkPanel = color.r < 0.22f && color.g < 0.24f && color.b < 0.34f && color.a > 0.7f;
        bool isLargeModal = rect.sizeDelta.x >= 500f && rect.sizeDelta.y >= 300f;

        // Sadece büyük koyu modallar obsidian panel + pop-in animasyonu alır.
        if (isDarkPanel && isLargeModal)
        {
            Sprite panelSprite = LoadUiSprite("ui_panel_obsidian", 36);
            if (panelSprite != null)
            {
                image.sprite = panelSprite;
                image.type = Image.Type.Sliced;
                image.color = new Color(1f, 1f, 1f, color.a);
                if (rect.GetComponent<UIPanelPopIn>() == null)
                    rect.gameObject.AddComponent<UIPanelPopIn>();
                return image;
            }
        }

        // Küçük koyu kartlar: temiz HUD paneli, animasyonsuz.
        if (isDarkPanel)
        {
            Sprite hudSprite = LoadUiSprite("ui_panel_hud", 26);
            if (hudSprite != null)
            {
                image.sprite = hudSprite;
                image.type = Image.Type.Sliced;
                image.color = new Color(1f, 1f, 1f, color.a);
                return image;
            }
        }

        image.sprite = RoundedSprite();
        image.type = Image.Type.Sliced;
        image.color = color;
        return image;
    }

    /// <summary>
    /// Modal panellerin içindeki alt kartlar için hafif, animasyonsuz yüzey.
    /// </summary>
    public static Image CreateSubCard(RectTransform rect, float alpha = 0.96f, bool raycastTarget = true)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = raycastTarget;

        Sprite spr = LoadUiSprite("ui_panel_hud", 22);
        if (spr != null)
        {
            image.sprite = spr;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = new Color(1f, 1f, 1f, alpha);
        }
        else
        {
            image.sprite = RoundedSprite();
            image.type = Image.Type.Sliced;
            Color fallback = SubCardColor;
            fallback.a = alpha;
            image.color = fallback;
        }

        return image;
    }

    public static Image CreateHudPanel(RectTransform rect, float alpha = 0.94f)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        Sprite spr = LoadUiSprite("ui_panel_hud", 22);
        if (spr != null)
        {
            image.sprite = spr;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = new Color(1f, 1f, 1f, alpha);
        }
        else
        {
            image.sprite = RoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = new Color(0.08f, 0.11f, 0.18f, alpha);
        }
        return image;
    }

    public static Image CreateIcon(string name, Transform parent, string spriteName, Vector2 anchor, Vector2 size, Vector2 position, Color? tint = null)
    {
        RectTransform rect = CreateRect(name, parent, anchor, anchor, size, position);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = LoadUiSprite(spriteName);
        image.preserveAspect = true;
        image.color = tint ?? Color.white;
        image.raycastTarget = false;
        return image;
    }

    public static Text CreateText(RectTransform rect, string content, int fontSize, Color color, TextAnchor alignment)
    {
        var text = rect.gameObject.AddComponent<Text>();
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Normal;
        text.color = color;
        text.alignment = alignment;
        // Çift font hiyerarşisi: büyük başlıklar/sayılar Display (ExtraBold), gövde/etiketler SemiBold BodyFont.
        text.font = fontSize >= 26 ? GameFont : BodyFont;
        text.raycastTarget = false;
        // Kanit'in satır yüksekliği geniştir; Truncate olursa büyük başlıklar/numaralar tamamen gizlenir.
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;

        ApplyReadabilityEffects(text, color, fontSize);
        return text;
    }

    /// <summary>
    /// Metin okunabilirliğini algılanan parlaklığa ve punto boyutuna göre ayarlar.
    /// Küçük metinlerde Outline yoktur (harfleri kirletir), sadece keskin gölge kullanılır.
    /// </summary>
    private static void ApplyReadabilityEffects(Text text, Color color, int fontSize)
    {
        if (text == null) return;

        float luminance = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;

        Outline outline = text.GetComponent<Outline>();
        Shadow shadow = GetPlainShadow(text);

        bool wantOutline;
        Color outlineColor = Color.clear;
        Vector2 outlineDistance = Vector2.zero;
        Color shadowColor;
        Vector2 shadowDistance;

        if (luminance < 0.32f)
        {
            // Parlak altın buton üzerinde koyu metin: Outline yok, çok hafif sıcak alt ışık.
            wantOutline = false;
            shadowColor = new Color(1f, 0.96f, 0.78f, 0.28f);
            shadowDistance = new Vector2(0f, -1f);
        }
        else if (fontSize >= 42)
        {
            // Büyük başlık / logo: belirgin ama temiz derinlik gölgesi (çamur outline yok).
            wantOutline = true;
            outlineColor = new Color(0.04f, 0.06f, 0.12f, 0.65f);
            outlineDistance = new Vector2(1.2f, -1.2f);
            shadowColor = new Color(0f, 0f, 0f, 0.55f);
            shadowDistance = new Vector2(0f, -2.5f);
        }
        else
        {
            // Butonlar, etiketler, alt yazılar: Outline YOK — jilet gibi keskin tipografi + net gölge.
            wantOutline = false;
            shadowColor = new Color(0f, 0f, 0f, 0.62f);
            shadowDistance = new Vector2(0f, -1.6f);
        }

        if (wantOutline)
        {
            if (outline == null)
                outline = text.gameObject.AddComponent<Outline>();
            outline.enabled = true;
            outline.effectColor = outlineColor;
            outline.effectDistance = outlineDistance;
        }
        else if (outline != null)
        {
            outline.enabled = false;
        }

        if (shadow == null)
            shadow = text.gameObject.AddComponent<Shadow>();
        shadow.enabled = true;
        shadow.effectColor = shadowColor;
        shadow.effectDistance = shadowDistance;
    }

    /// <summary>
    /// Outline, Shadow'ın alt sınıfı olduğu için GetComponent&lt;Shadow&gt; yanlış bileşeni döndürebilir.
    /// Bu yardımcı sadece saf Shadow bileşenini bulur.
    /// </summary>
    private static Shadow GetPlainShadow(Text text)
    {
        var shadows = text.GetComponents<Shadow>();
        for (int i = 0; i < shadows.Length; i++)
        {
            if (!(shadows[i] is Outline))
                return shadows[i];
        }
        return null;
    }

    public static Text CreateLabel(
        string name,
        Transform parent,
        string content,
        int fontSize,
        Color color,
        TextAnchor alignment,
        Vector2 anchor,
        Vector2 size,
        Vector2 position)
    {
        RectTransform rect = CreateRect(name, parent, anchor, anchor, size, position);
        return CreateText(rect, content, fontSize, color, alignment);
    }

    public static Button CreateButton(
        string name,
        Transform parent,
        string label,
        Vector2 anchor,
        Vector2 size,
        Vector2 position,
        Color color,
        UnityAction onClick,
        int fontSize = 28)
    {
        return CreateButtonInternal(
            name, parent, label, anchor, size, position,
            StyleFromColor(color), onClick, fontSize, color.a);
    }

    public static Button CreateButton(
        string name,
        Transform parent,
        string label,
        Vector2 anchor,
        Vector2 size,
        Vector2 position,
        UIButtonStyle style,
        UnityAction onClick,
        int fontSize = 28)
    {
        return CreateButtonInternal(
            name, parent, label, anchor, size, position,
            style, onClick, fontSize, 1f);
    }

    private static Button CreateButtonInternal(
        string name,
        Transform parent,
        string label,
        Vector2 anchor,
        Vector2 size,
        Vector2 position,
        UIButtonStyle style,
        UnityAction onClick,
        int fontSize,
        float alpha)
    {
        RectTransform rect = CreateRect(name, parent, anchor, anchor, size, position);
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = true;

        Sprite btnSprite = LoadUiSprite(GetButtonSpriteName(style), 26);
        if (btnSprite != null)
        {
            image.sprite = btnSprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = new Color(1f, 1f, 1f, alpha);
        }
        else
        {
            image.sprite = RoundedSprite();
            image.type = Image.Type.Sliced;
            Color fallback = GetButtonFallbackColor(style);
            fallback.a = alpha;
            image.color = fallback;
        }

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.10f, 1.10f, 1.10f, 1f);
        colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.55f, 0.55f, 0.58f, 0.78f);
        button.colors = colors;

        button.onClick.AddListener(() => GameAudioManager.PlayUi(SoundId.UiClick));
        if (onClick != null)
            button.onClick.AddListener(onClick);

        if (rect.GetComponent<UIButtonJuice>() == null)
            rect.gameObject.AddComponent<UIButtonJuice>();

        RectTransform labelRect = CreateRect("Label", rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        labelRect.offsetMin = new Vector2(20f, 12f);
        labelRect.offsetMax = new Vector2(-20f, -4f);

        Text txt = CreateText(labelRect, label, fontSize, GetButtonTextColor(style), TextAnchor.MiddleCenter);
        txt.font = GameFont;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Truncate;
        txt.resizeTextForBestFit = true;
        txt.resizeTextMinSize = 15;
        txt.resizeTextMaxSize = fontSize;

        return button;
    }

    /// <summary>
    /// Butonun yazısının soluna küçük bir simge ekler ve yazı + simgeyi birlikte ortalar.
    /// Simge rengi varsayılan olarak buton yazısının rengiyle eşleşir.
    /// </summary>
    public static Image AddButtonIcon(
        Button button,
        string spriteName,
        float iconSize = 32f,
        float gap = 12f,
        float horizontalPadding = 26f,
        Color? tint = null)
    {
        if (button == null) return null;
        Sprite sprite = LoadUiSprite(spriteName);
        if (sprite == null) return null;

        Transform labelTransform = button.transform.Find("Label");
        Text label = labelTransform != null
            ? labelTransform.GetComponent<Text>()
            : button.GetComponentInChildren<Text>();
        if (label == null) return null;

        RectTransform buttonRect = button.GetComponent<RectTransform>();
        RectTransform labelRect = label.rectTransform;
        float buttonWidth = buttonRect != null && buttonRect.sizeDelta.x > 0f
            ? buttonRect.sizeDelta.x
            : 300f;

        float availableTextWidth = Mathf.Max(40f, buttonWidth - horizontalPadding * 2f - iconSize - gap);
        float textWidth = Mathf.Min(Mathf.Max(0f, label.preferredWidth), availableTextWidth);
        float groupWidth = iconSize + gap + textWidth;
        float startX = Mathf.Max(horizontalPadding, (buttonWidth - groupWidth) * 0.5f);

        RectTransform iconRect = CreateRect(
            "Icon", button.transform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(iconSize, iconSize),
            new Vector2(startX + iconSize * 0.5f, 1f));
        var icon = iconRect.gameObject.AddComponent<Image>();
        icon.sprite = sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.color = tint ?? label.color;

        labelRect.offsetMin = new Vector2(startX + iconSize + gap, labelRect.offsetMin.y);
        labelRect.offsetMax = new Vector2(-startX, labelRect.offsetMax.y);
        return icon;
    }

    /// <summary>
    /// Var olan bir butonun sprite'ını, rengini ve metin efektlerini stile göre günceller.
    /// </summary>
    public static void SetButtonStyle(Button button, UIButtonStyle style)
    {
        if (button == null) return;

        var image = button.targetGraphic as Image;
        if (image == null)
            image = button.GetComponent<Image>();

        if (image != null)
        {
            Sprite spr = LoadUiSprite(GetButtonSpriteName(style), 26);
            if (spr != null)
            {
                image.sprite = spr;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1f;
                image.color = Color.white;
            }
            else
            {
                image.sprite = RoundedSprite();
                image.type = Image.Type.Sliced;
                image.color = GetButtonFallbackColor(style);
            }
        }

        Text txt = button.GetComponentInChildren<Text>();
        if (txt != null)
        {
            Color textColor = GetButtonTextColor(style);
            txt.color = textColor;
            ApplyReadabilityEffects(txt, textColor, txt.fontSize);
        }
    }

    private static string GetButtonSpriteName(UIButtonStyle style)
    {
        switch (style)
        {
            case UIButtonStyle.Primary: return "ui_btn_emerald";
            case UIButtonStyle.Highlight: return "ui_btn_gold";
            case UIButtonStyle.Danger: return "ui_btn_crimson";
            default: return "ui_btn_slate";
        }
    }

    private static Color GetButtonTextColor(UIButtonStyle style)
    {
        return style == UIButtonStyle.Highlight ? TextDark : TextLight;
    }

    private static Color GetButtonFallbackColor(UIButtonStyle style)
    {
        switch (style)
        {
            case UIButtonStyle.Primary: return Green;
            case UIButtonStyle.Highlight: return Gold;
            case UIButtonStyle.Danger: return Red;
            default: return ButtonDark;
        }
    }

    private static UIButtonStyle StyleFromColor(Color color)
    {
        if (Approximately(color, Gold)) return UIButtonStyle.Highlight;
        if (Approximately(color, Green)) return UIButtonStyle.Primary;
        if (Approximately(color, Red)) return UIButtonStyle.Danger;
        return UIButtonStyle.Secondary;
    }

    private static bool Approximately(Color a, Color b)
    {
        const float tolerance = 0.08f;
        return Mathf.Abs(a.r - b.r) <= tolerance
            && Mathf.Abs(a.g - b.g) <= tolerance
            && Mathf.Abs(a.b - b.b) <= tolerance;
    }

    public static Slider CreateSlider(
        string name,
        Transform parent,
        Vector2 anchor,
        Vector2 size,
        Vector2 position,
        float minValue,
        float maxValue,
        float value,
        UnityAction<float> onChanged)
    {
        RectTransform root = CreateRect(name, parent, anchor, anchor, size, position);
        var slider = root.gameObject.AddComponent<Slider>();

        RectTransform backgroundRect = CreateRect(
            "Background", root, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 18f), Vector2.zero);
        var bgImg = backgroundRect.gameObject.AddComponent<Image>();
        bgImg.sprite = RoundedSprite();
        bgImg.type = Image.Type.Sliced;
        bgImg.color = new Color(0.06f, 0.08f, 0.13f, 0.95f);

        RectTransform fillArea = CreateRect(
            "Fill Area", root, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-32f, 18f), Vector2.zero);
        RectTransform fill = CreateRect("Fill", fillArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var fillImg = fill.gameObject.AddComponent<Image>();
        fillImg.sprite = RoundedSprite();
        fillImg.type = Image.Type.Sliced;
        fillImg.color = Gold;
        fillImg.raycastTarget = false;

        RectTransform handleArea = CreateRect(
            "Handle Slide Area", root, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-32f, 0f), Vector2.zero);
        RectTransform handle = CreateRect(
            "Handle", handleArea, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(46f, 46f), Vector2.zero);
        var handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.sprite = LoadUiSprite("ui_icon_sun") ?? CircleSprite();
        handleImage.color = Color.white;

        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = minValue;
        slider.maxValue = maxValue;
        slider.value = value;

        if (onChanged != null)
            slider.onValueChanged.AddListener(onChanged);

        return slider;
    }

    public static InputField CreateInputField(
        string name,
        Transform parent,
        string placeholderText,
        Vector2 anchor,
        Vector2 size,
        Vector2 position,
        int characterLimit = 16,
        int fontSize = 28)
    {
        RectTransform rect = CreateRect(name, parent, anchor, anchor, size, position);
        Image bg = rect.gameObject.AddComponent<Image>();
        bg.sprite = LoadUiSprite("ui_panel_hud", 26) ?? RoundedSprite();
        bg.type = Image.Type.Sliced;
        bg.color = Color.white;

        var input = rect.gameObject.AddComponent<InputField>();
        input.characterLimit = characterLimit;
        input.lineType = InputField.LineType.SingleLine;
        input.contentType = InputField.ContentType.Standard;
        input.selectionColor = new Color(1f, 0.84f, 0.15f, 0.35f);
        input.caretColor = Gold;

        RectTransform textArea = CreateRect("Text", rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        textArea.offsetMin = new Vector2(20f, 8f);
        textArea.offsetMax = new Vector2(-20f, -8f);
        Text textComp = CreateText(textArea, "", fontSize, TextLight, TextAnchor.MiddleLeft);
        textComp.supportRichText = false;

        RectTransform phArea = CreateRect("Placeholder", rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        phArea.offsetMin = new Vector2(20f, 8f);
        phArea.offsetMax = new Vector2(-20f, -8f);
        Text phComp = CreateText(phArea, placeholderText, fontSize, TextMuted, TextAnchor.MiddleLeft);
        phComp.fontStyle = FontStyle.Italic;

        input.textComponent = textComp;
        input.placeholder = phComp;
        return input;
    }

    public static void SetButtonLabel(Button button, string label)
    {
        if (button == null) return;
        var text = button.GetComponentInChildren<Text>();
        if (text != null) text.text = label;
    }

    public static Sprite RoundedSprite()
    {
        if (roundedSprite != null) return roundedSprite;

        const int size = 128;
        const int radius = 42;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - size * 0.5f) - (size * 0.5f - radius));
                float dy = Mathf.Max(0f, Mathf.Abs(y - size * 0.5f) - (size * 0.5f - radius));
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        roundedSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(radius, radius, radius, radius));
        return roundedSprite;
    }

    public static Sprite CircleSprite()
    {
        if (circleSprite != null) return circleSprite;

        const int size = 128;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float radius = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - distance)));
            }
        }

        texture.Apply();
        circleSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        return circleSprite;
    }
}
