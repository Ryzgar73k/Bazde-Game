using UnityEngine;
using UnityEngine.Scripting;

/// <summary>
/// Çıkış butonuna 1. basışta ana menüdeki zemini (HeroIslandGroup) sürekli titretip
/// karakteri Panic animasyonuna geçirir; 2. basışta SweepFall animasyonuyla
/// zemin + tüm prop'ları ve karakteri birlikte aşağı düşürüp oyunu kapatır.
/// </summary>
[Preserve]
public class MenuQuitTrapSequence : MonoBehaviour
{
    private static bool running;
    private static MenuQuitTrapSequence armedShaker;

    private Transform armedIsland;
    private Vector3 armedOrigin;
    private Transform armedHero;
    private Vector3 armedHeroOrigin;
    private bool isArmedShaker;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        running = false;
        armedShaker = null;
    }

    private struct FallingProp
    {
        public Transform transform;
        public Vector3 velocity;
        public Vector3 angularVelocity;
    }

    /// <summary>
    /// 1. dokunuşta zemini sürekli titretir ve Panic animasyonunu başlatır;
    /// iptal/zaman aşımında zemini orijinal konumuna oturtup Panic'i kapatır.
    /// </summary>
    public static void SetArmedShake(bool armed)
    {
        if (running) return;

        if (!armed)
        {
            StopArmedShake(restorePosition: true);
            MenuHeroShowcaseAnimator.SetPanic(false);
            return;
        }

        MenuHeroShowcaseAnimator.SetPanic(true);

        if (armedShaker != null) return;

        var islandGroup = GameObject.Find("HeroIslandGroup") ?? GameObject.Find("HeroShowcaseIsland");
        if (islandGroup == null) return;

        var hero = GameObject.Find("BazdeHero_Showcase");

        var go = new GameObject("MenuQuitArmedShaker");
        armedShaker = go.AddComponent<MenuQuitTrapSequence>();
        armedShaker.isArmedShaker = true;
        armedShaker.armedIsland = islandGroup.transform;
        armedShaker.armedOrigin = islandGroup.transform.position;
        if (hero != null)
        {
            armedShaker.armedHero = hero.transform;
            armedShaker.armedHeroOrigin = hero.transform.position;
        }
    }

    private static Vector3? StopArmedShake(bool restorePosition)
    {
        Vector3? origin = null;
        if (armedShaker != null)
        {
            origin = armedShaker.armedOrigin;
            if (restorePosition)
            {
                if (armedShaker.armedIsland != null)
                    armedShaker.armedIsland.position = armedShaker.armedOrigin;
                if (armedShaker.armedHero != null)
                    armedShaker.armedHero.position = armedShaker.armedHeroOrigin;
            }
            Destroy(armedShaker.gameObject);
            armedShaker = null;
        }
        return origin;
    }

    private void Update()
    {
        if (!isArmedShaker || armedIsland == null) return;

        float t = Time.unscaledTime;
        float x = (Mathf.Sin(t * 47f) * 0.65f + Mathf.Cos(t * 73f) * 0.35f) * 0.08f;
        float z = (Mathf.Cos(t * 53f) * 0.65f + Mathf.Sin(t * 67f) * 0.35f) * 0.08f;
        float y = Mathf.Sin(t * 61f) * 0.032f;
        Vector3 shakeOffset = new Vector3(x, y, z);
        armedIsland.position = armedOrigin + shakeOffset;

        // BazdeHero_Showcase HeroIslandGroup'un alt objesi olmadigi icin
        // zeminle birebir ayni titresimi uygulayarak ayaklarinin kayaya basili kalmasini sagla.
        if (armedHero != null)
            armedHero.position = armedHeroOrigin + shakeOffset;
    }

    public static bool TryStart(System.Action onFinished)
    {
        if (running) return true;
        var hero = GameObject.Find("BazdeHero_Showcase");
        var islandGroup = GameObject.Find("HeroIslandGroup") ?? GameObject.Find("HeroShowcaseIsland");
        if (hero == null || islandGroup == null)
            return false;

        Vector3? cachedOrigin = StopArmedShake(restorePosition: true);
        if (cachedOrigin.HasValue)
            islandGroup.transform.position = cachedOrigin.Value;

        running = true;
        var runnerGO = new GameObject("MenuQuitTrapRunner");
        var seq = runnerGO.AddComponent<MenuQuitTrapSequence>();
        seq.StartCoroutine(seq.RunRoutine(hero.transform, islandGroup.transform, onFinished));
        return true;
    }

    private System.Collections.IEnumerator RunRoutine(Transform hero, Transform islandGroup, System.Action onFinished)
    {
        // 2. basış: anında SweepFall animasyonu + tüm kaya/prop'lar ile birlikte düşüş!
        MenuHeroShowcaseAnimator.TriggerSweepFall();
        GameAudioManager.PlaySfx(SoundId.UiBack);

        var props = new System.Collections.Generic.List<FallingProp>();
        if (islandGroup != null)
        {
            if (islandGroup.childCount > 0)
            {
                for (int i = 0; i < islandGroup.childCount; i++)
                {
                    Transform child = islandGroup.GetChild(i);
                    bool isMainIsland = child.name == "HeroShowcaseIsland" || child.name == "HeroIslandRockRoot";
                    props.Add(new FallingProp
                    {
                        transform = child,
                        velocity = isMainIsland
                            ? new Vector3(0f, -3.6f, 0f)
                            : new Vector3(Random.Range(-1.7f, 1.7f), Random.Range(-2.2f, -0.4f), Random.Range(-1.4f, 1.4f)),
                        angularVelocity = isMainIsland
                            ? new Vector3(Random.Range(-14f, 14f), 0f, Random.Range(-14f, 14f))
                            : new Vector3(Random.Range(-85f, 85f), Random.Range(-70f, 70f), Random.Range(-85f, 85f))
                    });
                }
            }
            else
            {
                props.Add(new FallingProp
                {
                    transform = islandGroup,
                    velocity = new Vector3(0f, -3.6f, 0f),
                    angularVelocity = new Vector3(14f, 0f, -12f)
                });
            }
        }

        float heroVelY = 0.55f;
        const float islandGravity = 22f;
        const float hangPhaseDur = 0.40f;
        const float hangGravity = 6.5f;
        const float fallGravity = 24f;
        const float fallDur = 1.28f;
        float t = 0f;
        while (t < fallDur)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;

            for (int i = 0; i < props.Count; i++)
            {
                FallingProp fp = props[i];
                if (fp.transform == null) continue;
                fp.velocity.y -= islandGravity * dt;
                fp.transform.position += fp.velocity * dt;
                fp.transform.Rotate(fp.angularVelocity * dt, Space.Self);
                props[i] = fp;
            }

            // Ilk 0.40 sn hafif asili kalma / kayma fazinda SweepFall'un ayak kesilme pozu
            // kamerada net gorunur, ardindan tam yercekimiyle asagi duser.
            float g = t < hangPhaseDur ? hangGravity : fallGravity;
            heroVelY -= g * dt;
            if (hero != null)
            {
                hero.position += new Vector3(0f, heroVelY * dt, 0f);
                hero.Rotate(new Vector3(8f, 0f, 0f) * dt, Space.Self);
            }

            yield return null;
        }

        running = false;
        onFinished?.Invoke();
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (armedShaker == this)
        {
            if (armedIsland != null)
                armedIsland.position = armedOrigin;
            if (armedHero != null)
                armedHero.position = armedHeroOrigin;
            armedShaker = null;
        }
        if (!isArmedShaker)
            running = false;
    }
}
