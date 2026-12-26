using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// BazdeHero_Mobile_Humanoid için çalışma zamanı Humanoid Ragdoll yöneticisi.
/// - Normal oynanışta tüm kemik Rigidbody'leri kinematic ve çarpışmasız durur (sıfır fizik yükü).
/// - Diken, tehlike veya kesin suya düşüş anında Animator ve CharacterController kapatılır,
///   kemik fiziği darbe yönünde itkiyle açılır (donmuş düşüş karesi sorunu tamamen biter).
/// - Respawn anında kemik yerel pozisyon/rotasyonları sıfırlanır ve Animator/Controller geri açılır.
/// </summary>
public class PlayerRagdollController : MonoBehaviour
{
    private struct BoneRig
    {
        public Transform bone;
        public Rigidbody rb;
        public Collider col;
        public Vector3 restLocalPos;
        public Quaternion restLocalRot;
    }

    private readonly List<BoneRig> bones = new List<BoneRig>();
    private Transform hipsTransform;
    private Animator animator;
    private CharacterController characterController;
    private bool initialized;
    public bool IsRagdollActive { get; private set; }

    public Vector3 GetRagdollWorldPosition()
    {
        return hipsTransform != null ? hipsTransform.position : transform.position;
    }

    public static PlayerRagdollController EnsureOn(PlayerController player)
    {
        if (player == null) return null;
        var ctrl = player.GetComponent<PlayerRagdollController>();
        if (ctrl == null) ctrl = player.gameObject.AddComponent<PlayerRagdollController>();
        ctrl.EnsureInitialized();
        return ctrl;
    }

    void Awake()
    {
        EnsureInitialized();
    }

    public void RebindToCurrentAnimator()
    {
        if (IsRagdollActive)
            DeactivateAndReset();
        bones.Clear();
        hipsTransform = null;
        animator = null;
        initialized = false;
        EnsureInitialized();
    }

    public void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        characterController = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>(true);
        if (animator == null || !animator.isHuman)
            return;

        Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        if (hips == null) return;
        hipsTransform = hips;

        // Kök (Hips)
        Rigidbody hipsRb = AddBone(hips, null, 18f, 0.16f, 0.28f, isSphere: true, lowTwist: 0, highTwist: 0, swing: 0);

        // Gövde & Baş
        Transform spine = animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.Spine);
        Rigidbody spineRb = spine != null ? AddBone(spine, hipsRb, 16f, 0.15f, 0.34f, false, -25, 25, 30) : hipsRb;

        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        if (head != null) AddBone(head, spineRb, 6f, 0.13f, 0.24f, true, -35, 35, 35);

        // Kollar
        BuildLimb(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, spineRb, 4f, 3f, 0.065f);
        BuildLimb(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, spineRb, 4f, 3f, 0.065f);

        // Bacaklar
        BuildLimb(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, hipsRb, 7f, 5f, 0.085f);
        BuildLimb(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, hipsRb, 7f, 5f, 0.085f);

        // Başlangıçta tüm ragdoll kemikleri kapalı (normal animasyon)
        SetRagdollPhysics(false);
    }

    private void BuildLimb(HumanBodyBones upperId, HumanBodyBones lowerId, Rigidbody parentRb, float upperMass, float lowerMass, float radius)
    {
        Transform upper = animator.GetBoneTransform(upperId);
        Transform lower = animator.GetBoneTransform(lowerId);
        if (upper == null) return;

        float upperLen = lower != null ? Mathf.Clamp(Vector3.Distance(upper.position, lower.position), 0.22f, 0.55f) : 0.35f;
        Rigidbody upperRb = AddBone(upper, parentRb, upperMass, radius, upperLen, false, -45, 45, 55);
        if (lower != null)
            AddBone(lower, upperRb, lowerMass, radius * 0.88f, upperLen * 0.92f, false, -10, 90, 20);
    }

    private Rigidbody AddBone(
        Transform bone,
        Rigidbody connectedBody,
        float mass,
        float radius,
        float height,
        bool isSphere,
        float lowTwist,
        float highTwist,
        float swing)
    {
        var rb = bone.GetComponent<Rigidbody>();
        if (rb == null) rb = bone.gameObject.AddComponent<Rigidbody>();
        rb.mass = mass;
        rb.linearDamping = 0.25f;
        rb.angularDamping = 0.65f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        Collider col = bone.GetComponent<Collider>();
        if (col == null)
        {
            if (isSphere)
            {
                var sc = bone.gameObject.AddComponent<SphereCollider>();
                sc.radius = radius;
                col = sc;
            }
            else
            {
                var cc = bone.gameObject.AddComponent<CapsuleCollider>();
                cc.radius = radius;
                cc.height = Mathf.Max(radius * 2f + 0.02f, height);
                cc.direction = 1;
                col = cc;
            }
        }

        if (connectedBody != null && bone.GetComponent<CharacterJoint>() == null)
        {
            var joint = bone.gameObject.AddComponent<CharacterJoint>();
            joint.connectedBody = connectedBody;
            joint.enableProjection = true;
            joint.lowTwistLimit = new SoftJointLimit { limit = lowTwist };
            joint.highTwistLimit = new SoftJointLimit { limit = highTwist };
            joint.swing1Limit = new SoftJointLimit { limit = swing };
            joint.swing2Limit = new SoftJointLimit { limit = swing };
        }

        if (bone.GetComponent<RagdollImpactAudioRelay>() == null)
            bone.gameObject.AddComponent<RagdollImpactAudioRelay>();

        bones.Add(new BoneRig
        {
            bone = bone,
            rb = rb,
            col = col,
            restLocalPos = bone.localPosition,
            restLocalRot = bone.localRotation
        });

        return rb;
    }

    /// <summary>
    /// Ragdoll fiziğini aktif eder ve başlangıç hızı + çarpma itkisi uygular.
    /// </summary>
    public bool ActivateRagdoll(Vector3 initialVelocity, Vector3 impulse)
    {
        EnsureInitialized();
        if (bones.Count == 0) return false;
        if (IsRagdollActive) return true;

        // Güncel animasyon pozunu yedekle ki respawn'da eksiksiz dönsün
        for (int i = 0; i < bones.Count; i++)
        {
            var rig = bones[i];
            if (rig.bone == null) continue;
            rig.restLocalPos = rig.bone.localPosition;
            rig.restLocalRot = rig.bone.localRotation;
            bones[i] = rig;
        }

        IsRagdollActive = true;
        if (animator != null) animator.enabled = false;
        if (characterController != null) characterController.enabled = false;

        SetRagdollPhysics(true);

        Vector3 spin = Random.insideUnitSphere * 6.5f;
        for (int i = 0; i < bones.Count; i++)
        {
            var rb = bones[i].rb;
            if (rb == null) continue;
            rb.linearVelocity = initialVelocity;
            rb.angularVelocity = spin;
            if (impulse.sqrMagnitude > 0.001f)
                rb.AddForce(impulse, ForceMode.VelocityChange);
        }

        return true;
    }

    /// <summary>
    /// Respawn sırasında ragdoll'u kapatır, kemikleri eski pozuna döndürür ve Animator'ı açar.
    /// </summary>
    public void DeactivateAndReset()
    {
        if (!IsRagdollActive && bones.Count == 0) return;
        IsRagdollActive = false;

        SetRagdollPhysics(false);

        for (int i = 0; i < bones.Count; i++)
        {
            var rig = bones[i];
            if (rig.bone == null) continue;
            rig.bone.localPosition = rig.restLocalPos;
            rig.bone.localRotation = rig.restLocalRot;
        }

        if (characterController != null) characterController.enabled = true;
        if (animator != null)
        {
            animator.enabled = true;
            animator.Rebind();
            animator.Update(0f);
        }
    }

    private void SetRagdollPhysics(bool enabled)
    {
        for (int i = 0; i < bones.Count; i++)
        {
            var rig = bones[i];
            if (rig.rb != null)
            {
                if (!enabled)
                {
                    rig.rb.linearVelocity = Vector3.zero;
                    rig.rb.angularVelocity = Vector3.zero;
                }
                rig.rb.isKinematic = !enabled;
                rig.rb.detectCollisions = enabled;
                rig.rb.useGravity = enabled;
            }
            if (rig.col != null)
                rig.col.enabled = enabled;
        }
    }

    private class RagdollImpactAudioRelay : MonoBehaviour
    {
        void OnCollisionEnter(Collision collision)
        {
            if (collision.relativeVelocity.sqrMagnitude > 9f)
                GameAudioManager.PlaySfx(SoundId.RagdollImpact, Mathf.Clamp01(collision.relativeVelocity.magnitude / 12f));
        }
    }
}
