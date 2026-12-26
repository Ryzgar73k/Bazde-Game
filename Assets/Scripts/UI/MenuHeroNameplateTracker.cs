using UnityEngine;
using UnityEngine.Scripting;

/// <summary>
/// Ana menüdeki oyuncu isim rozetini 3D kahramanın (BazdeHero_Showcase) kafa kemiğiyle
/// birebir aynı karede (kamera hareket ettikten hemen sonra) takip ettirir.
/// </summary>
[Preserve]
[DefaultExecutionOrder(200)]
public class MenuHeroNameplateTracker : MonoBehaviour
{
    public Transform heroTarget;
    public Vector3 worldOffset = new Vector3(0f, 1.98f, 0f);
    public float headBoneVerticalOffset = 0.56f;

    private Transform headBone;
    private RectTransform rectTransform;
    private RectTransform canvasRect;
    private Canvas parentCanvas;
    private CanvasGroup canvasGroup;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
            canvasRect = parentCanvas.GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    private void LateUpdate()
    {
        UpdatePositionNow();
    }

    public void RebindHero(GameObject heroGO, float verticalOffset)
    {
        headBoneVerticalOffset = verticalOffset;
        heroTarget = heroGO != null ? heroGO.transform : null;
        headBone = null;
        if (heroGO != null)
        {
            var anim = heroGO.GetComponentInChildren<Animator>(true);
            if (anim != null && anim.isHuman)
                headBone = anim.GetBoneTransform(HumanBodyBones.Head);
        }
        UpdatePositionNow();
    }

    public static void RefreshAllTargets(GameObject heroGO, float verticalOffset)
    {
        var trackers = FindObjectsByType<MenuHeroNameplateTracker>(FindObjectsSortMode.None);
        for (int i = 0; i < trackers.Length; i++)
            trackers[i].RebindHero(heroGO, verticalOffset);
    }

    public void UpdatePositionNow()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
        if (canvasRect == null && parentCanvas != null) canvasRect = parentCanvas.GetComponent<RectTransform>();

        if (heroTarget == null)
        {
            var heroGO = GameObject.Find("BazdeHero_Showcase");
            if (heroGO != null)
            {
                heroTarget = heroGO.transform;
                var anim = heroGO.GetComponentInChildren<Animator>(true);
                if (anim != null && anim.isHuman)
                    headBone = anim.GetBoneTransform(HumanBodyBones.Head);
            }
        }
        if (heroTarget == null || rectTransform == null || canvasRect == null) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 worldPos = headBone != null
            ? headBone.position + new Vector3(0f, headBoneVerticalOffset, 0f)
            : heroTarget.position + worldOffset;

        Vector3 vp = cam.WorldToViewportPoint(worldPos);
        if (vp.z <= 0.01f)
        {
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            return;
        }
        if (canvasGroup != null) canvasGroup.alpha = 1f;

        Vector2 size = canvasRect.rect.size;
        float x = (vp.x - 0.5f) * size.x;
        float y = (vp.y - 0.5f) * size.y;
        rectTransform.anchoredPosition = new Vector2(x, y);
    }
}
