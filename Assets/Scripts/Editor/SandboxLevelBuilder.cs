using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Merkezî 12x12 Güvenli Meydan (Hub) etrafına kompakt olarak dizilmiş bağımsız Sandbox test arenası.
/// Oyuncu merkezden sadece birkaç adımda her engele doğrudan ulaşabilir:
///   - Merkez (0, 0): 12x12 Güvenli Meydan + 3 Güneş + Checkpoint
///   - Kuzey (+Z): Dönen Balon Silindir & Dönen Çark
///   - Doğu (+X): Zamanlı Diken, Kayan Testere & Sallanan Çekiç
///   - Batı (-X): Engel Zıplama, Kenar Tutma (Auto Mantle) Bloğu & Trambolin
///   - Güney (-Z): Yüksek Düşme & Ragdoll Uçurumu (doğrudan açık suya atla)
///   - Kuzeydoğu (+X, +Z): Basınç Butonu -> Açılan Köprü, Konveyör, Yanıp Sönen & Hareketli Platform
/// </summary>
public static class SandboxLevelBuilder
{
    private const string ScenePath = "Assets/Scenes/Sandbox.unity";

    public static void BuildSandboxScene()
    {
        var ctx = KayKitLevelKit.CreateSceneContext(
            ScenePath,
            "SANDBOX ARENA",
            new Vector3(0f, 1.15f, 0f),
            Quaternion.identity,
            -10f,
            new Vector3(0f, -13f, 0f),
            new Vector3(140f, 8f, 140f));

        var managerGO = new GameObject("SandboxManager");
        var sandbox = managerGO.AddComponent<SandboxController>();

        void AddSafe(string id, string label, Vector3 pos, float yawDeg, Transform parent)
        {
            var go = new GameObject($"SafePoint_{id}");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            sandbox.safePoints.Add(go.transform);
            sandbox.stationLabels.Add(label);
        }

        // ==================== MERKEZ: 12x12 GÜVENLİ MEYDAN (topY = 1.0) ====================
        var hub = new GameObject("Hub_MerkezMeydan").transform;
        hub.SetParent(ctx.LevelRoot, false);
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Hub_NW", new Vector3(-3f, 0f,  3f), Vector3.one, hub);
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Hub_NE", new Vector3( 3f, 0f,  3f), Vector3.one, hub);
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Hub_SW", new Vector3(-3f, 0f, -3f), Vector3.one, hub);
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Hub_SE", new Vector3( 3f, 0f, -3f), Vector3.one, hub);
        AddSafe("1_Hub", "1: MERKEZ MEYDAN", new Vector3(0f, 1.15f, 0f), 0f, hub);

        // Kuzeybatı köşede hemen testlik 3 Güneş + Checkpoint
        KayKitLevelKit.PlaceCollectible("SandboxGunes_1", new Vector3(-4.5f, 2.2f, 4.5f), hub);
        KayKitLevelKit.PlaceCollectible("SandboxGunes_2", new Vector3(-2.5f, 2.2f, 4.5f), hub);
        KayKitLevelKit.PlaceCollectible("SandboxGunes_3", new Vector3(-4.5f, 2.2f, 2.5f), hub);
        KayKitLevelKit.PlaceCheckpoint(1, new Vector3(-4.0f, 1.02f, -4.0f), Quaternion.identity, ctx.BeaconMat, hub, new Vector3(-1.6f, 0f, -1.6f));

        // ==================== KUZEY (+Z): DÖNEN BALON SİLİNDİR & ÇARK ====================
        var north = new GameObject("North_SilindirVeCark").transform;
        north.SetParent(ctx.LevelRoot, false);
        AddSafe("2_North", "2: BALON SİLİNDİR & ÇARK", new Vector3(0f, 1.15f, 4.8f), 0f, north);
        KayKitLevelKit.PlaceRollingCylinder("SandboxCylinder", new Vector3(0f, 1.15f, 11.5f), 4, 1.15f, 55f, north, alongZ: true, pushMultiplier: 0.72f);
        KayKitLevelKit.PlaceSpinningWheelDeck("SandboxWheel", new Vector3(0f, 0.2f, 20.5f), 1.15f, 38f, north);

        // ==================== DOĞU (+X): DİKEN, TESTERE & ÇEKİÇ ====================
        var east = new GameObject("East_DikenTestereCekic").transform;
        east.SetParent(ctx.LevelRoot, false);
        AddSafe("3_East", "3: DİKEN, TESTERE & ÇEKİÇ", new Vector3(4.8f, 1.15f, 0f), 90f, east);
        // Diken kendi 4x4x1 tabanına sahip -> y=0 -> topY=1.0 (meydanla tam aynı hiza!)
        KayKitLevelKit.PlaceTimedSpikeTrap("SandboxSpikes", new Vector3(9.5f, 0f, 0f), 0.5f, east);
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "EastTrapDeck", new Vector3(16.0f, 0f, 0f), new Vector3(1.4f, 1f, 1f), east);
        KayKitLevelKit.PlaceSlidingSawTrap("SandboxSaw", new Vector3(14.0f, 1.05f, -2.0f), new Vector3(0f, 0f, 4.0f), east, 3.0f);
        KayKitLevelKit.PlaceSwingingHammer("SandboxHammer", new Vector3(17.5f, 1.0f, 0f), east, 1.4f, 120f, 0f, 90f);

        // ==================== BATI (-X): ZIPLAMA, KENAR TUTMA & TRAMBOLİN ====================
        var west = new GameObject("West_ZiplamaMantleTrambolin").transform;
        west.SetParent(ctx.LevelRoot, false);
        AddSafe("4_West", "4: ZIPLAMA, KENAR TUTMA & TRAMBOLİN", new Vector3(-4.8f, 1.15f, 0f), -90f, west);
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "WestJumpDeck", new Vector3(-11.0f, 0f, 0f), new Vector3(1.6f, 1f, 1f), west);
        KayKitLevelKit.PlaceHurdleBar("yellow/barrier_4x1x1_yellow", "SandboxHurdle", new Vector3(-9.0f, 1.0f, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.5f, 0.45f, 0.6f), west);
        // Kenara tutunma (Auto Mantle) test duvarı (topY = 2.55, 1.55m fark)
        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x2_yellow", "MantleTestBlock", new Vector3(-14.5f, 0.55f, 0f), Vector3.one, west);
        // Yanında hemen Trambolin & Konveyör
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "WestTrampolinePad", new Vector3(-11.0f, 0f, 7.0f), Vector3.one, west);
        KayKitLevelKit.PlaceSpringPad("SandboxTrampoline", new Vector3(-11.0f, 1.02f, 7.0f), 14.5f, west, 1.45f);
        KayKitLevelKit.PlaceConveyorBelt("yellow/platform_6x6x1_yellow", "SandboxConveyor", new Vector3(-11.0f, 0f, -7.0f), Quaternion.identity, 4.5f, west);

        // ==================== KUZEYDOĞU (+X, +Z): BUTON-KÖPRÜ, BLINK & MOVING ====================
        var ne = new GameObject("NE_ButonKopruPlatformlar").transform;
        ne.SetParent(ctx.LevelRoot, false);
        AddSafe("5_NE", "5: BUTON-KÖPRÜ & HAREKETLİ PLATFORMLAR", new Vector3(4.2f, 1.15f, 4.2f), 45f, ne);
        var br1 = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "SandboxBridge_1", new Vector3(9.5f, -5f, 7.5f), new Vector3(0f, 5f, 0f), 5.0f, ne);
        var br2 = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "SandboxBridge_2", new Vector3(14.5f, -5f, 7.5f), new Vector3(0f, 5f, 0f), 5.0f, ne);
        if (br1 != null) br1.holdDuration = 12f;
        if (br2 != null) br2.holdDuration = 12f;
        KayKitLevelKit.PlacePressureButton("SandboxButton", new Vector3(4.2f, 1.0f, 4.5f), new List<ActivatedBridge> { br1, br2 }, ne);
        KayKitLevelKit.PlaceBlinkingPlatform("yellow/platform_4x4x1_yellow", "SandboxBlink", new Vector3(9.5f, 0f, 13.5f), ne);
        KayKitLevelKit.PlaceMovingPlatform("blue/platform_4x4x1_blue", "SandboxMover", new Vector3(15.5f, 0f, 13.5f), new Vector3(0f, 0f, 5.0f), 2.2f, 0.5f, ne);

        // ==================== GÜNEY (-Z): YÜKSEK DÜŞME & RAGDOLL UÇURUMU ====================
        var south = new GameObject("South_RagdollUcurumu").transform;
        south.SetParent(ctx.LevelRoot, false);
        // Merkezden merdiven/basamakla hemen çıkılan yüksek atlama balkonu (topY = 4.2) -> önünde derin açık su!
        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "AbyssStep_1", new Vector3(0f, 1.2f, -8.0f), Vector3.one, south);
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "AbyssDivingDeck", new Vector3(0f, 3.2f, -13.5f), Vector3.one, south);
        AddSafe("6_Abyss", "6: DÜŞME & RAGDOLL UÇURUMU", new Vector3(0f, 4.35f, -13.5f), 180f, south);

        EditorSceneManager.SaveScene(ctx.Scene, ScenePath);
        Debug.Log("[SandboxLevelBuilder] Merkezî Hub Sandbox Arena oluşturuldu -> " + ScenePath);
    }
}
