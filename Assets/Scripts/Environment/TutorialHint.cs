using UnityEngine;

/// <summary>
/// Tutorial bölümünde oyuncu belirli bir noktaya geldiğinde HUD üzerinden
/// kısa bir yönlendirme mesajı gösterir. Aynı ipucu varsayılan olarak bir kez çalışır.
/// </summary>
[RequireComponent(typeof(Collider))]
public class TutorialHint : MonoBehaviour
{
    [Header("Mesaj")]
    [TextArea(2, 3)]
    public string message = "";
    public float duration = 4.5f;

    [Header("Davranış")]
    [Tooltip("Kapalıysa ipucu yalnızca ilk girişte gösterilir.")]
    public bool repeatOnReenter = false;

    private bool shown;

    void Reset()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    void Awake()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (shown && !repeatOnReenter) return;

        var player = other.GetComponentInParent<PlayerController>();
        if (player == null && !other.CompareTag("Player")) return;

        shown = true;
        if (LevelHUD.Instance != null && !string.IsNullOrEmpty(message))
            LevelHUD.Instance.ShowToast(Loc.T(message), duration);
    }
}
