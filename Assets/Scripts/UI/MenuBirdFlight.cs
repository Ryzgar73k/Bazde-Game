using UnityEngine;
using UnityEngine.Scripting;

/// <summary>
/// Gökyüzündeki Zagros kartalını ve stilize kuşları eliptik yörüngede kanat yatırarak uçurur.
/// </summary>
[Preserve]
public class MenuBirdFlight : MonoBehaviour
{
    public Vector3 orbitCenter = new Vector3(-4.5f, 7.8f, 24f);
    public float radiusX = 12f;
    public float radiusZ = 8f;
    public float angularSpeed = 0.36f;
    public float bobAmplitude = 0.85f;
    public float bobSpeed = 1.25f;
    public float phase = 0f;
    public float bankAngle = 18f;

    private void Update()
    {
        float t = Time.time;
        float angle = phase + t * angularSpeed;
        float cos = Mathf.Cos(angle);
        float sin = Mathf.Sin(angle);

        Vector3 pos = orbitCenter + new Vector3(
            cos * radiusX,
            Mathf.Sin(t * bobSpeed + phase) * bobAmplitude,
            sin * radiusZ);

        Vector3 tangent = new Vector3(-sin * radiusX, 0f, cos * radiusZ) * Mathf.Sign(angularSpeed);
        transform.position = pos;
        if (tangent.sqrMagnitude > 0.0001f)
        {
            Quaternion look = Quaternion.LookRotation(tangent.normalized, Vector3.up);
            float bank = -Mathf.Sign(angularSpeed) * bankAngle;
            transform.rotation = look * Quaternion.Euler(0f, 0f, bank);
        }
    }
}
