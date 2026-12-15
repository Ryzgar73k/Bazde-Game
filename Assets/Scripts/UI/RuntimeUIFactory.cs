using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Ana menü, Pause, Ayarlar, HUD, Victory ve Tutorial ekranlarının ortak Zagros / Newroz Low-Poly UI üreticisi.
/// Tüm paneller New Input System'in InputSystemUIInputModule'ünü kullanır.
/// </summary>
public static class RuntimeUIFactory
{
    public static readonly Color PanelColor = new Color(0.12f, 0.14f, 0.22f, 1f);
    public static readonly Color Gold = new Color(1f, 0.84f, 0.15f, 1f);
    public static readonly Color Green = new Color(0.15f, 0.75f, 0.35f, 1f);
    public static readonly Color Red = new Color(0.84f, 0.14f, 0.16f, 1f);
    public static readonly Color Blue = new Color(0.18f, 0.52f, 0.92f, 1f);
    public static readonly Color TextLight = new Color(0.96f, 0.95f, 0.91f, 1f);
    public static readonly Color TextDark = new Color(0.12f, 0.09f, 0.04f, 1f);
    public static readonly Color TextMuted = new Color(0.70f, 0.74f, 0.82f, 1f);
    public static readonly Color ButtonDark = new Color(0.18f, 0.22f, 0.32f, 0.98f);
    public static readonly Color ButtonLocked = new Color(0.10f, 0.11f, 0.15f, 0.88f);

    private static readonly Dictionary<string, Sprite> uiSpriteCache = new Dictionary<string, Sprite>();
    private static Sprite roundedSprite;
    private static Sprite circleSprite;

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
        if (rounded)
        {
            // Panel rengi koyu ise otomatik Zagros obsidian panelini uygula
            bool isDarkPanel = color.r < 0.22f && color.g < 0.24f && color.b < 0.34f && color.a > 0.7f;
            Sprite panelSprite = isDarkPanel ? LoadUiSprite("ui_panel_obsidian", 36) : null;
            if (panelSprite != null)
            {
                image.sprite = panelSprite;
                image.type = Image.Type.Sliced;
                image.color = new Color(1f, 1f, 1f, color.a);
            }
            else
            {
                image.sprite = RoundedSprite();
                image.type = Image.Type.Sliced;
                image.color = color;
            }
        }
        else
        {
            image.color = color;
        }
        return image;
    }

    public static Image CreateHudPanel(RectTransform rect, float alpha = 0.94f)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        Sprite spr = LoadUiSprite("ui_panel_hud", 26);
        if (spr != null)
        {
            image.sprite = spr;
            image.type = Image.Type.Sliced;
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
        text.fontStyle = FontStyle.Bold;
        text.color = color;
        text.alignment = alignment;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
            ?? Font.CreateDynamicFontFromOSFont("Arial", fontSize);
        text.raycastTarget = false;

        var shadow = rect.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.58f);
        shadow.effectDistance = new Vector2(1.5f, -1.8f);
        return text;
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
        RectTransform rect = CreateRect(name, parent, anchor, anchor, size, position);
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = true;

        string btnSpriteName = PickButtonSpriteName(color);
        Sprite btnSprite = LoadUiSprite(btnSpriteName, 28);
        bool isGoldBtn = btnSpriteName == "ui_btn_gold";

        if (btnSprite != null)
        {
            image.sprite = btnSprite;
            image.type = Image.Type.Sliced;
            image.color = new Color(1f, 1f, 1f, color.a);
        }
        else
        {
            image.sprite = RoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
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

        RectTransform labelRect = CreateRect("Label", rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        labelRect.offsetMin = new Vector2(14f, 6f);
        labelRect.offsetMax = new Vector2(-14f, -6f);
        Text txt = CreateText(labelRect, label, fontSize, isGoldBtn ? TextDark : TextLight, TextAnchor.MiddleCenter);
        if (isGoldBtn)
        {
            var sh = txt.GetComponent<Shadow>();
            if (sh != null) sh.effectColor = new Color(1f, 0.96f, 0.72f, 0.45f);
        }

        return button;
    }

    private static string PickButtonSpriteName(Color c)
    {
        if (c.r > 0.75f && c.g > 0.60f && c.b < 0.35f) return "ui_btn_gold";
        if (c.g > 0.48f && c.g > c.r * 1.3f) return "ui_btn_emerald";
        if (c.r > 0.48f && c.r > c.g * 1.4f && c.r > c.b * 1.4f) return "ui_btn_crimson";
        return "ui_btn_slate";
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
            "Background", root, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 14f), Vector2.zero);
        var bgImg = backgroundRect.gameObject.AddComponent<Image>();
        bgImg.sprite = RoundedSprite();
        bgImg.type = Image.Type.Sliced;
        bgImg.color = new Color(0.06f, 0.08f, 0.13f, 0.95f);

        RectTransform fillArea = CreateRect(
            "Fill Area", root, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 14f), Vector2.zero);
        RectTransform fill = CreateRect("Fill", fillArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var fillImg = fill.gameObject.AddComponent<Image>();
        fillImg.sprite = RoundedSprite();
        fillImg.type = Image.Type.Sliced;
        fillImg.color = Gold;
        fillImg.raycastTarget = false;

        RectTransform handleArea = CreateRect(
            "Handle Slide Area", root, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), Vector2.zero);
        RectTransform handle = CreateRect(
            "Handle", handleArea, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(38f, 38f), Vector2.zero);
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
