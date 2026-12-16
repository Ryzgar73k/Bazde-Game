using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Sol üstte Zagros Low-Poly fasetli kalp can barı ve can bitince
/// stilize "Baştan Başla / Reklam İzle" paneli.
/// </summary>
public class LivesUI : MonoBehaviour
{
    private RespawnManager rm;
    private Image[] hearts;
    private GameObject heartsCanvas;
    private GameObject gameOverCanvas;
    private Text infoText;
    private Button adButton;
    private int lastLives = -1;

    private static Sprite fullHeartSprite;
    private static Sprite emptyHeartSprite;

    void Start()
    {
        // Eğitim bölümünde can göstergesi olmaz.
        if (LevelCatalog.IsTutorialScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name))
        {
            Destroy(this);
            return;
        }

        rm = RespawnManager.Instance != null ? RespawnManager.Instance : GetComponent<RespawnManager>();
        if (rm == null) { Destroy(this); return; }

        fullHeartSprite = RuntimeUIFactory.LoadUiSprite("ui_icon_heart_full") ?? BuildFallbackHeartSprite(true);
        emptyHeartSprite = RuntimeUIFactory.LoadUiSprite("ui_icon_heart_empty") ?? BuildFallbackHeartSprite(false);

        BuildHearts();
        BuildGameOverPanel();
        RuntimeUIFactory.EnsureEventSystem();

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
        bool lostLife = lastLives >= 0 && lives < lastLives;
        bool gainedLife = lastLives >= 0 && lives > lastLives;
        lastLives = lives;

        for (int i = 0; i < hearts.Length; i++)
        {
            bool active = i < lives;
            hearts[i].sprite = active ? fullHeartSprite : emptyHeartSprite;
            hearts[i].color = active ? Color.white : new Color(0.85f, 0.85f, 0.90f, 0.72f);

            if (lostLife && i == lives)
                StartCoroutine(PulseHeartRoutine(hearts[i].rectTransform, true));
            else if (gainedLife && active)
                StartCoroutine(PulseHeartRoutine(hearts[i].rectTransform, false));
        }

        if (gameOverCanvas != null && lives > 0) gameOverCanvas.SetActive(false);
    }

    private IEnumerator PulseHeartRoutine(RectTransform rt, bool isDamage)
    {
        if (rt == null) yield break;
        Vector2 origin = rt.anchoredPosition;
        float t = 0f;
        const float dur = 0.34f;
        while (t < dur && rt != null)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / dur);
            if (isDamage)
            {
                float shake = Mathf.Sin(p * Mathf.PI * 5f) * (1f - p) * 10f;
                rt.anchoredPosition = origin + new Vector2(shake, 0f);
                rt.localScale = Vector3.one * (1f - Mathf.Sin(p * Mathf.PI) * 0.28f);
            }
            else
            {
                rt.localScale = Vector3.one * (1f + Mathf.Sin(p * Mathf.PI) * 0.32f);
            }
            yield return null;
        }
        if (rt != null)
        {
            rt.anchoredPosition = origin;
            rt.localScale = Vector3.one;
        }
    }

    private void BuildHearts()
    {
        heartsCanvas = new GameObject("LivesCanvas", typeof(Canvas), typeof(CanvasScaler));
        heartsCanvas.transform.SetParent(transform, false);
        var canvas = heartsCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55;

        var scaler = heartsCanvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        int max = Mathf.Max(1, rm.maxLives);
        hearts = new Image[max];
        const float size = 48f, gap = 10f;
        float trayW = max * size + (max - 1) * gap;

        RectTransform tray = RuntimeUIFactory.CreateRect(
            "HeartsTray", heartsCanvas.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(trayW, 56f), new Vector2(48f + trayW * 0.5f, -56f));

        for (int i = 0; i < max; i++)
        {
            RectTransform rt = RuntimeUIFactory.CreateRect(
                "Heart" + i, tray,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(size, size),
                new Vector2(size * 0.5f + i * (size + gap), 0f));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = fullHeartSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            shadow.effectDistance = new Vector2(0f, -2.5f);

            hearts[i] = img;
        }
    }

    private void BuildGameOverPanel()
    {
        Canvas canvas = RuntimeUIFactory.CreateCanvas("GameOverCanvas", transform, 200);
        gameOverCanvas = canvas.gameObject;

        RectTransform dim = RuntimeUIFactory.CreateRect("Dim", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RuntimeUIFactory.CreateImage(dim, new Color(0f, 0f, 0f, 0.76f), false, true);

        RectTransform panel = RuntimeUIFactory.CreateRect(
            "Panel", canvas.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(800f, 480f), Vector2.zero);
        RuntimeUIFactory.CreateImage(panel, RuntimeUIFactory.PanelColor, true, true);

        RuntimeUIFactory.CreateLabel(
            "Title", panel, Loc.T("CANLARIN BİTTİ!"), 46, RuntimeUIFactory.Red, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(740f, 78f), new Vector2(0f, -64f));

        infoText = RuntimeUIFactory.CreateLabel(
            "Info", panel, "", 22, RuntimeUIFactory.TextLight, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(720f, 72f), new Vector2(0f, -142f));

        adButton = RuntimeUIFactory.CreateButton(
            "ReklamIzle", panel, Loc.T("REKLAM İZLE (+2 CAN)\nSon checkpoint'ten devam"),
            new Vector2(0.5f, 1f), new Vector2(600f, 92f), new Vector2(0f, -254f),
            UIButtonStyle.Primary, OnWatchAdClicked, 24);

        RuntimeUIFactory.CreateButton(
            "Restart", panel, Loc.T("BÖLÜMÜ BAŞTAN OYNA"),
            new Vector2(0.5f, 1f), new Vector2(600f, 76f), new Vector2(0f, -366f),
            UIButtonStyle.Danger, OnRestartClicked, 24);

        gameOverCanvas.SetActive(false);
    }

    private void ShowGameOver()
    {
        if (gameOverCanvas == null) return;
        GameAudioManager.SetMusicDuck(true);
        GameAudioManager.PlaySfx(SoundId.GameOver);
        int reward = rm != null ? rm.continueRewardLives : 2;
        infoText.text = Loc.F("Reklam izleyerek {0} can kazan ve son checkpoint'ten devam et\nya da bölümü baştan oyna.", reward);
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
                GameAudioManager.SetMusicDuck(false);
                gameOverCanvas.SetActive(false);
                rm.ContinueAfterReward();
            }
            else
            {
                infoText.text = Loc.T("Reklam şu an hazır değil. Daha sonra tekrar dene\nveya bölümü baştan oyna.");
                adButton.interactable = true;
            }
        });
    }

    private void OnRestartClicked()
    {
        GameAudioManager.SetMusicDuck(false);
        if (rm != null) rm.RestartLevel();
        else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private static Sprite BuildFallbackHeartSprite(bool filled)
    {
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
                float v = a * a * a - fx * fx * fy * fy * fy;
                if (v <= 0f)
                {
                    px[y * n + x] = filled ? new Color32(232, 42, 54, 255) : new Color32(36, 40, 52, 180);
                }
                else px[y * n + x] = new Color32(0, 0, 0, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }
}
