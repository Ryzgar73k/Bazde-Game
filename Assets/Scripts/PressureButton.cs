using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyuncu bastığında hedeflenen köprü veya kapıyı aktive eden yer düğmesi (KayKit button_base_green).
/// </summary>
[UnityEngine.Scripting.Preserve]
[RequireComponent(typeof(Collider))]
public class PressureButton : MonoBehaviour
{
    [Header("Görsel ve Hedefler")]
    public Transform buttonCap;
    public Light indicatorLight;
    public float pressDepth = 0.09f;
    public string toastMessage = "KÖPRÜ AKTİF EDİLDİ!";
    public List<ActivatedBridge> targets = new List<ActivatedBridge>();

    public bool IsPressed { get; private set; }

    private Vector3 capRestPos;
    private Color lightRestColor;
    private float lightRestIntensity;

    void Awake()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        if (buttonCap == null && transform.childCount > 0)
            buttonCap = transform.GetChild(0);

        EnsureSolidFootColliders();

        if (buttonCap != null)
            capRestPos = buttonCap.localPosition;

        if (indicatorLight != null)
        {
            lightRestColor = indicatorLight.color;
            lightRestIntensity = indicatorLight.intensity;
        }
    }

    void EnsureSolidFootColliders()
    {
        var rootMeshFilter = GetComponent<MeshFilter>();
        if (rootMeshFilter != null && rootMeshFilter.sharedMesh != null)
        {
            Transform existing = transform.Find("ButtonBaseSolid");
            GameObject baseSolid;
            if (existing != null)
            {
                baseSolid = existing.gameObject;
            }
            else
            {
                baseSolid = new GameObject("ButtonBaseSolid");
                baseSolid.transform.SetParent(transform, false);
            }

            var box = baseSolid.GetComponent<BoxCollider>();
            if (box == null) box = baseSolid.AddComponent<BoxCollider>();
            box.isTrigger = false;

            Bounds bounds = rootMeshFilter.sharedMesh.bounds;
            box.center = bounds.center;
            box.size = bounds.size;
        }

        if (buttonCap != null)
        {
            var capMeshFilter = buttonCap.GetComponent<MeshFilter>();
            if (capMeshFilter != null && capMeshFilter.sharedMesh != null)
            {
                bool hasSolidCollider = false;
                var colliders = buttonCap.GetComponents<Collider>();
                for (int i = 0; i < colliders.Length; i++)
                {
                    if (colliders[i] != null && !colliders[i].isTrigger)
                    {
                        hasSolidCollider = true;
                        break;
                    }
                }

                if (!hasSolidCollider)
                {
                    var capBox = buttonCap.gameObject.AddComponent<BoxCollider>();
                    capBox.isTrigger = false;

                    Bounds capBounds = capMeshFilter.sharedMesh.bounds;
                    capBox.center = capBounds.center;
                    capBox.size = capBounds.size;
                }
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other)) return;
        TryPress();
    }

    /// <summary>
    /// Oyuncu plakadan ayrılınca buton görsel olarak eski hâline döner ve
    /// yeniden basılabilir hale gelir. Köprünün süresinin dolmasını beklemez;
    /// böylece oyuncu tekrar basmak için plakaya geri çıkabilir.
    /// </summary>
    void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other)) return;
        Release();
    }

    bool IsPlayer(Collider other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        return player != null || other.CompareTag("Player");
    }

    /// <summary>
    /// Köprü hâlâ açık/iniyorken tekrar basmayı engeller; boştayken bastırır.
    /// Kalıcı açık kalan kapılar (süreli inişi olmayanlar) bu kontrolü atlar.
    /// </summary>
    void TryPress()
    {
        if (IsPressed) return;
        if (!IsReady) return;
        Activate();
    }

    /// <summary>
    /// Süreli hedeflerin hepsi kapalı ve hareketsizken buton yeniden basılabilir.
    /// <para>
    /// Kalıcı hedefler (holdDuration = 0, örn. tek yönlü açılan kapılar) hiç
    /// kapanmadığı için burada atlanır. Atlanmazlarsa buton sonsuza kadar
    /// "basılı" kalır ve köprü bir daha açılamaz.
    /// </para>
    /// </summary>
    bool IsReady
    {
        get
        {
            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (target == null) continue;
                if (target.holdDuration <= 0f) continue;
                if (target.IsActivated || target.IsLowering) return false;
            }
            return true;
        }
    }

    public void Activate()
    {
        if (IsPressed) return;
        IsPressed = true;

        if (buttonCap != null)
        {
            buttonCap.localPosition = capRestPos - new Vector3(0f, pressDepth, 0f);
            Physics.SyncTransforms();
        }

        if (indicatorLight != null)
        {
            indicatorLight.color = new Color(0.2f, 1f, 0.4f);
            indicatorLight.intensity = 3.2f;
        }

        foreach (var target in targets)
        {
            if (target != null) target.Activate();
        }

        GameAudioManager.PlaySfx(SoundId.PressureButtonPress, 1f);

        if (LevelHUD.Instance != null && !string.IsNullOrEmpty(toastMessage))
            LevelHUD.Instance.ShowToast(Loc.T(toastMessage));
    }

    /// <summary>Butonu görsel olarak eski hâline döndürür ve yeniden basılabilir yapar.</summary>
    void Release()
    {
        if (!IsPressed) return;
        IsPressed = false;

        if (buttonCap != null)
        {
            buttonCap.localPosition = capRestPos;
            Physics.SyncTransforms();
        }

        if (indicatorLight != null)
        {
            indicatorLight.color = lightRestColor;
            indicatorLight.intensity = lightRestIntensity;
        }
        GameAudioManager.PlaySfx(SoundId.PressureButtonRelease, 0.85f);
    }

    /// <summary>
    /// Emniyet agi: oyuncu plakada kalip hic ayrilmasa bile, kopruler geri indikten
    /// sonra buton kendini birakir. Plakadan cikip tekrar basmak yeterli olur.
    /// </summary>
    void Update()
    {
        if (!IsPressed) return;
        if (!IsReady) return;
        Release();
    }
}