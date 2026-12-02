using UnityEngine;

/// <summary>
/// KayKit konveyör platformları üzerinde yürüyen oyuncuyu bant yönünde
/// sabit ve pürüzsüz bir hızla iten/çeken hafif parkur bileşeni.
/// </summary>
public class ConveyorBelt : MonoBehaviour
{
    [Tooltip("Bant yönündeki itme hızı (m/sn). Pozitif = transform.forward, Negatif = ters yön.")]
    public float speed = 2.8f;

    [Tooltip("Yerel eksen yönü (varsayılan +Z)")]
    public Vector3 localDirection = Vector3.forward;

    public Vector3 WorldVelocity
    {
        get
        {
            Vector3 dir = transform.TransformDirection(localDirection);
            dir.y = 0f;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized * speed : Vector3.zero;
        }
    }
}
