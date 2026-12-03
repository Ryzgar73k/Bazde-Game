using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Ana menü, Pause ve Ayarlar ekranlarının ortak çalışma zamanı UI üreticisi.
/// Tüm paneller New Input System'in InputSystemUIInputModule'ünü kullanır.
/// </summary>
public static class RuntimeUIFactory
{
    public static readonly Color PanelColor = new Color(0.12f, 0.14f, 0.22f, 1f);
    public static readonly Color PanelSoftColor = new Color(0.08f, 0.10f, 0.16f, 0.96f);
    public static readonly Color Gold = new Color(1f, 0.84f, 0.15f, 1f);
    public static readonly Color Green = new Color(0.15f, 0.75f, 0.35f, 1f);
    public static readonly Color Red = new Color(0.84f, 0.14f, 0.16f, 1f);
    public static readonly Color Blue = new Color(0.18f, 0.52f, 0.92f, 1f);
    public static readonly Color TextLight = new Color(0.93f, 0.95f, 0.98f, 1f);
    public static readonly Color TextMuted = new Color(0.62f, 0.68f, 0.78f, 1f);
    public static readonly Color ButtonDark = new Color(0.18f, 0.22f, 0.32f, 0.98f);
    public static readonly Color ButtonLocked = new Color(0.10f, 0.11f, 0.15f, 0.88f);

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

        // Projede eski StandaloneInputModule kalırsa iki modül çakışır; temizle.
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

    public static Image CreateImage(RectTransform rect, Color color, bool rounded = false, bool raycastTarget = true)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        if (rounded)
        {
            image.sprite = RoundedSprite();
            image.type = Image.Type.Sliced;
        }
        return image;
    }

    public static Text CreateText(RectTransform rect, string content, int fontSize, Color color, TextAnchor alignment)
    {
        var text = rect.gameObject.AddComponent<Text>();
        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
            ?? Font.CreateDynamicFontFromOSFont("Arial", fontSize);
        text.raycastTarget = false;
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
        Image image = CreateImage(rect, color, true, true);

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = Color.white;
        button.colors = colors;

        if (onClick != null)
            button.onClick.AddListener(onClick);

        RectTransform labelRect = CreateRect("Label", rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        CreateText(labelRect, label, fontSize, TextLight, TextAnchor.MiddleCenter);

        return button;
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
            "Background", root, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 12f), Vector2.zero);
        CreateImage(backgroundRect, new Color(0.05f, 0.07f, 0.11f, 1f), true, true);

        RectTransform fillArea = CreateRect(
            "Fill Area", root, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 12f), Vector2.zero);
        RectTransform fill = CreateRect("Fill", fillArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        CreateImage(fill, Gold, true, false);

        RectTransform handleArea = CreateRect(
            "Handle Slide Area", root, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), Vector2.zero);
        RectTransform handle = CreateRect(
            "Handle", handleArea, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 36f), Vector2.zero);
        Image handleImage = CreateImage(handle, new Color(1f, 0.94f, 0.72f, 1f), false, true);
        handleImage.sprite = CircleSprite();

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

    public static void SetButtonLabel(Button button, string label)
    {
        if (button == null) return;
        var text = button.GetComponentInChildren<Text>();
        if (text != null) text.text = label;
    }

    public static void SetButtonColors(Button button, Color normal, Color highlighted, Color pressed)
    {
        if (button == null) return;
        ColorBlock colors = button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = highlighted;
        colors.pressedColor = pressed;
        button.colors = colors;
    }

    private static Sprite roundedSprite;
    private static Sprite circleSprite;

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
