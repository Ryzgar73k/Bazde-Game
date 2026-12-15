using UnityEngine;
using UnityEngine.Scripting;

/// <summary>
/// Gökyüzündeki low-poly bulutları çok yumuşak hızda yatayda süzerek sahneye canlılık katar.
/// </summary>
[Preserve]
public class MenuCloudDrift : MonoBehaviour
{
    public float speed = 0.45f;
    public float wrapLimitX = 36f;

    private void Update()
    {
        Vector3 p = transform.localPosition;
        p.x += speed * Time.deltaTime;
        if (p.x > wrapLimitX) p.x = -wrapLimitX;
        else if (p.x < -wrapLimitX) p.x = wrapLimitX;
        transform.localPosition = p;
    }
}
