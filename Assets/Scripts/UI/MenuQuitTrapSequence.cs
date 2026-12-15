using UnityEngine;
using UnityEngine.Scripting;

/// <summary>
/// Çıkış onaylandığında kahramanın altındaki kayayı ve üzerindeki tüm prop'ları
/// kısa bir titremeyle birlikte aşağı düşürür, ardından oyunu kapatır.
/// </summary>
[Preserve]
public class MenuQuitTrapSequence : MonoBehaviour
{
    private static bool running;

    private struct FallingProp
    {
        public Transform transform;
        public Vector3 velocity;
        public Vector3 angularVelocity;
    }

    public static bool TryStart(System.Action onFinished)
    {
        if (running) return true;
        var hero = GameObject.Find("BazdeHero_Showcase");
        var islandGroup = GameObject.Find("HeroIslandGroup") ?? GameObject.Find("HeroShowcaseIsland");
        if (hero == null || islandGroup == null)
            return false;

        running = true;
        var runnerGO = new GameObject("MenuQuitTrapRunner");
        var seq = runnerGO.AddComponent<MenuQuitTrapSequence>();
        seq.StartCoroutine(seq.RunRoutine(hero.transform, islandGroup.transform, onFinished));
        return true;
    }

    private System.Collections.IEnumerator RunRoutine(Transform hero, Transform islandGroup, System.Action onFinished)
    {
        Vector3 groupOrigin = islandGroup.position;
        MenuHeroShowcaseAnimator.SetSad(true);

        const float shakeDur = 0.24f;
        float t = 0f;
        while (t < shakeDur)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / shakeDur);
            float mag = Mathf.Lerp(0.05f, 0.20f, p * p);
            Vector3 jitter = new Vector3(
                Random.Range(-mag, mag),
                Random.Range(-mag * 0.4f, mag * 0.4f),
                Random.Range(-mag, mag));

            if (islandGroup != null)
                islandGroup.position = groupOrigin + jitter;
            yield return null;
        }

        if (islandGroup != null)
            islandGroup.position = groupOrigin;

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
                            ? new Vector3(0f, -4.2f, 0f)
                            : new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(-2.5f, -0.5f), Random.Range(-1.5f, 1.5f)),
                        angularVelocity = isMainIsland
                            ? new Vector3(Random.Range(-14f, 14f), 0f, Random.Range(-14f, 14f))
                            : new Vector3(Random.Range(-95f, 95f), Random.Range(-80f, 80f), Random.Range(-95f, 95f))
                    });
                }
            }
            else
            {
                props.Add(new FallingProp
                {
                    transform = islandGroup,
                    velocity = new Vector3(0f, -4.2f, 0f),
                    angularVelocity = new Vector3(14f, 0f, -12f)
                });
            }
        }

        var showcaseAnim = hero != null ? hero.GetComponent<MenuHeroShowcaseAnimator>() : null;
        if (showcaseAnim != null) showcaseAnim.enabled = false;

        float heroVelY = -2.4f;
        const float gravity = 40f;
        const float fallDur = 0.44f;
        t = 0f;
        while (t < fallDur)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;

            for (int i = 0; i < props.Count; i++)
            {
                FallingProp fp = props[i];
                if (fp.transform == null) continue;
                fp.velocity.y -= gravity * dt;
                fp.transform.position += fp.velocity * dt;
                fp.transform.Rotate(fp.angularVelocity * dt, Space.Self);
                props[i] = fp;
            }

            heroVelY -= gravity * dt;
            if (hero != null)
            {
                hero.position += new Vector3(0f, heroVelY * dt, 0f);
                hero.Rotate(new Vector3(48f, 24f, -32f) * dt, Space.Self);
            }

            yield return null;
        }

        running = false;
        onFinished?.Invoke();
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        running = false;
    }
}
