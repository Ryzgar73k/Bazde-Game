using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Sol üstte kırmızı kalp can barı ve can bitince "Baştan Başla / Reklam İzle" paneli.
/// RespawnManager tarafından otomatik eklenir.
/// </summary>
public class LivesUI : MonoBehaviour
{
    private RespawnManager rm;
    private Image[] hearts;
    private GameObject heartsCanvas;
    private GameObject gameOverCanvas;
    private Text infoText;
    private Button adButton;

    private static Sprite heartSprite;

    void Start()
    {
        rm = RespawnManager.Instance != null ? RespawnManager.Instance : GetComponent<RespawnManager>();
        if (rm == null) { Destroy(this); return; }

        BuildHearts();
        BuildGameOverPanel();
        EnsureEventSystem();
        rm.OnLivesChanged += HandleLivesChanged;
        rm.OnGameOver += ShowGameOver;
        HandleLivesChanged(rm.Lives, rm.maxLives);
    }

    void OnDestroy()
    {
        if (rm != null)
        {
            rm.OnLivesChanged -= HandleLivesChanged;
            rm.OnGameOver -= ShowGameOver;
        }
    }

    void Update()
    {
        if (heartsCanvas != null)
        {
            bool show = !VictoryUI.IsAnyVictoryVisible;
            if (heartsCanvas.activeSelf != show) heartsCanvas.SetActive(show);
        }
    }

    private void HandleLivesChanged(int lives, int max)
    {
        if (hearts == null) return;
        for (int i = 0; i < hearts.Length; i++)
            hearts[i].color = i < lives ? Color.white : new Color(0.15f, 0.15f, 0.15f, 0.55f);

        if (gameOverCanvas != null && lives > 0) gameOverCanvas.SetActive(false);
    }

    // ---------- Kalpler ----------
    private void BuildHearts()
    {
        heartsCanvas = new GameObject("LivesCanvas", typeof(Canvas), typeof(CanvasScaler));
        heartsCanvas.transform.SetParent(transform, false);
        var canvas = heartsCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55;
        ConfigureScaler(heartsCanvas.GetComponent<CanvasScaler>());

        int max = Mathf.Max(1, rm.maxLives);
        hearts = new Image[max];
        const float size = 56f, gap = 8f;
        // Sol üst köşe (LevelHUD paneli altında kalacak şekilde)
        for (int i = 0; i < max; i++)
        {
            var go = new GameObject("Heart" + i, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(heartsCanvas.transform, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(24f + i * (size + gap), -140f);
            var img = go.GetComponent<Image>();
            img.sprite = GetHeartSprite();
            img.raycastTarget = false;
            hearts[i] = img;
        }
    }

    private static Sprite GetHeartSprite()
    {
        if (heartSprite != null) return heartSprite;
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float fx = (x / (n - 1f) - 0.5f) * 2.6f;
                float fy = (y / (n - 1f) - 0.45f) * 2.6f;
                float a = fx * fx + fy * fy - 1f;
                float v = a * a * a - fx * fx * fy * fy * fy; // kalp eğrisi
                if (v <= 0f)
                {
                    // Üstte hafif parlak, altta koyu kırmızı
                    float t = y / (n - 1f);
                    byte r = (byte)Mathf.Lerp(190, 255, t);
                    byte g = (byte)Mathf.Lerp(10, 70, Mathf.Clamp01((t - 0.6f) * 2.5f));
                    px[y * n + x] = new Color32(r, g, (byte)(g * 0.8f), 255);
                }
                else px[y * n + x] = new Color32(0, 0, 0, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        heartSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return heartSprite;
    }

    // ---------- Game over paneli ----------
    private void BuildGameOverPanel()
    {
        gameOverCanvas = new GameObject("GameOverCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        gameOverCanvas.transform.SetParent(transform, false);
        var canvas = gameOverCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        ConfigureScaler(gameOverCanvas.GetComponent<CanvasScaler>());

        var dim = MakeRect("Dim", gameOverCanvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

        var panel = MakeRect("Panel", gameOverCanvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(760, 460), Vector2.zero);
        panel.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.11f, 0.18f, 0.96f);

        var title = MakeRect("Title", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(700, 80), new Vector2(0, -60));
        MakeText(title.gameObject, "CANLARIN BİTTİ!", 52, new Color(1f, 0.35f, 0.35f));

        var info = MakeRect("Info", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(700, 70), new Vector2(0, -135));
        infoText = MakeText(info.gameObject, "", 28, Color.white);

        adButton = MakeButton(panel, "ReklamIzle", "REKLAM İZLE  (+2 CAN)\nSon checkpoint'ten devam", new Vector2(0, -230),
            new Color(0.15f, 0.6f, 0.3f), OnWatchAdClicked);
        MakeButton(panel, "Restart", "BÖLÜMÜ BAŞTAN OYNA", new Vector2(0, -345),
            new Color(0.7f, 0.25f, 0.25f), OnRestartClicked);

        gameOverCanvas.SetActive(false);
    }

    private void ShowGameOver()
    {
        if (gameOverCanvas == null) return;
        int reward = rm != null ? rm.continueRewardLives : 2;
        infoText.text = $"Reklam izleyerek {reward} can kazan ve son checkpoint'ten devam et\nya da bölümü baştan oyna.";
        adButton.interactable = true;
        gameOverCanvas.SetActive(true);
    }

    private void OnWatchAdClicked()
    {
        adButton.interactable = false;
        AdManager.ShowRewardedAd(success =>
        {
            if (this == null || rm == null) return;
            if (success)
            {
                gameOverCanvas.SetActive(false);
                rm.ContinueAfterReward();
            }
            else
            {
                infoText.text = "Reklam şu an hazır değil. Daha sonra tekrar dene\nveya bölümü baştan oyna.";
                adButton.interactable = true;
            }
        });
    }

    private void OnRestartClicked()
    {
        if (rm != null) rm.RestartLevel();
        else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private static void EnsureEventSystem()
    {
        var es = Object.FindAnyObjectByType<EventSystem>();
        if (es == null) es = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        var module = es.GetComponent<InputSystemUIInputModule>();
        if (module == null) module = es.gameObject.AddComponent<InputSystemUIInputModule>();
        if (module.actionsAsset == null) module.AssignDefaultActions();
    }

    // ---------- UI yardımcıları ----------
    private static void ConfigureScaler(CanvasScaler s)
    {
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        s.matchWidthOrHeight = 0.5f;
    }

    private static RectTransform MakeRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        if (aMin == aMax) { rt.sizeDelta = size; rt.anchoredPosition = pos; }
        else rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static Text MakeText(GameObject go, string content, int size, Color col)
    {
        var t = go.AddComponent<Text>();
        t.text = content;
        t.fontSize = size;
        t.color = col;
        t.alignment = TextAnchor.MiddleCenter;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Font.CreateDynamicFontFromOSFont("Arial", size);
        t.raycastTarget = false;
        return t;
    }

    private static Button MakeButton(RectTransform parent, string name, string label, Vector2 pos, Color color, UnityEngine.Events.UnityAction onClick)
    {
        var rt = MakeRect(name, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(560, 90), pos);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        var lbl = MakeRect("Label", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        MakeText(lbl.gameObject, label, 26, Color.white);
        return btn;
    }
}
