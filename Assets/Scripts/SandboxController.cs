using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Sandbox test sahnesi kontrolcüsü (DeepSeek taslağı + orkestratör entegrasyonu).
/// - Sınırsız can (Game Over testi bölmez).
/// - Her ölümde otomatik olarak en yakın güvenli bölgede yeniden doğar.
/// - [R] tuşu ile anında en yakın güvenli bölgede doğar.
/// - [1-6] tuşları ile doğrudan ilgili engel istasyonuna ışınlanır.
/// </summary>
[DisallowMultipleComponent]
public class SandboxController : MonoBehaviour
{
    public List<Transform> safePoints = new List<Transform>();
    public List<string> stationLabels = new List<string>();

    private PlayerController player;
    private Transform nearestSafe;
    private Transform dynamicSpawnAnchor;

    private void Start()
    {
        player = FindAnyObjectByType<PlayerController>();

        var rm = RespawnManager.Instance != null ? RespawnManager.Instance : FindAnyObjectByType<RespawnManager>();
        if (rm != null)
        {
            rm.SetSandboxInfiniteLives();
            rm.defaultSpawnOffset = Vector3.zero;
            var anchorGO = new GameObject("SandboxDynamicSafeAnchor");
            dynamicSpawnAnchor = anchorGO.transform;
            if (safePoints.Count > 0 && safePoints[0] != null)
                dynamicSpawnAnchor.SetPositionAndRotation(safePoints[0].position, safePoints[0].rotation);
            rm.defaultSpawnPoint = dynamicSpawnAnchor;
        }

        BuildHud();
    }

    private void Update()
    {
        if (player == null)
        {
            player = FindAnyObjectByType<PlayerController>();
            if (player == null) return;
        }

        UpdateNearestSafe();

        // Oyuncu yerdeyken güvenli doğma noktasını en yakın istasyona kaydır
        if (nearestSafe != null && dynamicSpawnAnchor != null && player.IsGrounded)
            dynamicSpawnAnchor.SetPositionAndRotation(nearestSafe.position, nearestSafe.rotation);

        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.rKey.wasPressedThisFrame)
            RespawnAtNearest();

        for (int i = 0; i < 6; i++)
        {
            if (DigitPressed(kb, i))
                TeleportToStation(i);
        }
    }

    private void UpdateNearestSafe()
    {
        if (safePoints.Count == 0) return;
        nearestSafe = null;
        float best = float.MaxValue;
        Vector3 p = player.GetWorldFootPosition();

        for (int i = 0; i < safePoints.Count; i++)
        {
            var sp = safePoints[i];
            if (sp == null) continue;
            float d = (sp.position - p).sqrMagnitude;
            if (d < best) { best = d; nearestSafe = sp; }
        }
    }

    private void RespawnAtNearest()
    {
        if (nearestSafe == null || player == null) return;
        var ragdoll = player.GetComponent<PlayerRagdollController>();
        if (ragdoll != null) ragdoll.DeactivateAndReset();

        player.canControl = true;
        player.Teleport(nearestSafe.position, nearestSafe.rotation, true);
        LevelHUD.Instance?.ShowToast(Loc.T("GÜVENLİ BÖLGEDE DOĞULDU (R)"), 1.3f, RuntimeUIFactory.Gold);
    }

    private void TeleportToStation(int index)
    {
        if (index < 0 || index >= safePoints.Count || player == null) return;
        var sp = safePoints[index];
        if (sp == null) return;

        var ragdoll = player.GetComponent<PlayerRagdollController>();
        if (ragdoll != null) ragdoll.DeactivateAndReset();

        player.canControl = true;
        player.Teleport(sp.position, sp.rotation, true);

        if (dynamicSpawnAnchor != null)
            dynamicSpawnAnchor.SetPositionAndRotation(sp.position, sp.rotation);
        if (RespawnManager.Instance != null)
        {
            RespawnManager.Instance.ClearActiveCheckpoint();
            RespawnManager.Instance.SetSandboxInfiniteLives();
        }

        string label = (index < stationLabels.Count && !string.IsNullOrEmpty(stationLabels[index]))
            ? stationLabels[index]
            : Loc.F("İSTASYON {0}", index + 1);
        LevelHUD.Instance?.ShowToast(label, 1.5f, RuntimeUIFactory.Gold);
    }

    private static bool DigitPressed(Keyboard kb, int index)
    {
        switch (index)
        {
            case 0: return kb.digit1Key.wasPressedThisFrame;
            case 1: return kb.digit2Key.wasPressedThisFrame;
            case 2: return kb.digit3Key.wasPressedThisFrame;
            case 3: return kb.digit4Key.wasPressedThisFrame;
            case 4: return kb.digit5Key.wasPressedThisFrame;
            case 5: return kb.digit6Key.wasPressedThisFrame;
            default: return false;
        }
    }

    private void BuildHud()
    {
        Canvas canvas = RuntimeUIFactory.CreateCanvas("SandboxHUDCanvas", transform, 60);
        RectTransform strip = RuntimeUIFactory.CreateRect(
            "SandboxStrip", canvas.transform,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(820f, 52f), new Vector2(0f, 38f));
        RuntimeUIFactory.CreateHudPanel(strip, 0.90f);

        RuntimeUIFactory.CreateLabel(
            "SandboxHint", strip,
            Loc.T("SANDBOX  •  [R] Yakın Güvenli Bölge  •  [1-6] İstasyonlara Işınlan"),
            20, RuntimeUIFactory.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(790f, 40f), Vector2.zero);
    }
}
