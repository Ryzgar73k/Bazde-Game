using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 8 (Zagros Bakır Kanyon Geçidi): Level 7'ye yakın dengeli zorlukta, zengin araç çeşitliliğiyle
/// (hızlandıran konveyör, devriye diken küpü, döner silindir, delikli süpürücü arena, yana iten bant,
/// trambolin, düğme-köprü-kapı bulmacası, zamanlı diken, çark, sarkaç balta, kaybolan platform, çift testere).
/// Rota: +Z -> +X (doğu) -> +Z (kuzey) -> -X (batı) -> +Z (kuzey final).
/// </summary>
[InitializeOnLoad]
public static class Level8Builder
{
    private const string PendingBuildMarker = "Assets/Environment/Generated/.pending_build_level8";

    static Level8Builder()
    {
        EditorApplication.delayCall += TryRunPendingAutoBuild;
    }

    static void TryRunPendingAutoBuild()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(PendingBuildMarker)) return;

        try { File.Delete(PendingBuildMarker); } catch { return; }

        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && active.isDirty)
        {
            bool ok = EditorUtility.DisplayDialog(
                "Level 8 Hazır",
                "Level 8 sahnesi ve Biyom 8 prefabları üretilecek.\nAçık sahnedeki değişiklikler önce kaydedilsin mi?",
                "Kaydet ve Level 8'i Üret",
                "İptal (Daha Sonra Menüden Üret)");
            if (!ok) return;
            EditorSceneManager.SaveScene(active);
        }

        UpdatePreviousGoalToLevel8Safely();
        BuildLevel8Scene();
    }

    /// <summary>Level 7'deki manuel düzenlemelere dokunmadan yalnızca bitiş hedefini Level8 yapar.</summary>
    static void UpdatePreviousGoalToLevel8Safely()
    {
        const string path = "Assets/Scenes/Level7.unity";
        if (!File.Exists(path)) return;

        Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        if (!s.IsValid()) return;

        bool changed = false;
        foreach (var root in s.GetRootGameObjects())
            foreach (var goal in root.GetComponentsInChildren<LevelGoal>(true))
                if (goal != null && goal.nextSceneName != "Level8")
                {
                    goal.nextSceneName = "Level8";
                    EditorUtility.SetDirty(goal);
                    changed = true;
                }

        if (changed) EditorSceneManager.SaveScene(s);
    }

    [MenuItem("Tools/Parkur/Level 8 Sahnesini Olustur")]
    public static void BuildLevel8Scene()
    {
        var ctx = KayKitLevelKit.CreateSceneContext(
            "Assets/Scenes/Level8.unity",
            "LEVEL 8",
            new Vector3(0f, 1.05f, -1.5f),
            Quaternion.identity,
            -14f,
            new Vector3(10f, -18f, 76f),
            new Vector3(320f, 8f, 340f));

        Section1_BoostConveyorRollerAndPatrolSpike(ctx.LevelRoot, ctx.BeaconMat);
        Section2_EastRampHoleSweeperBlinkAndDrift(ctx.LevelRoot, ctx.BeaconMat);
        Section3_TrampolineSwitchBridgeSpikesAndWheel(ctx.LevelRoot, ctx.BeaconMat);
        Section4_WestHammerConveyorSpikeAndBlinkZigzag(ctx.LevelRoot, ctx.BeaconMat);
        Section5_NorthRampRollerBlinkAndDoubleSaw(ctx.LevelRoot);

        KayKitLevelKit.SaveSceneAndRegisterBuild(ctx);
        Debug.Log("[Level8Builder] Level 8 (Zagros Bakır Kanyon Geçidi) oluşturuldu!");
    }

    static Transform Sec(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    // BÖLÜM 1 (+Z): İleri hızlandıran konveyör -> döner boru silindir -> devriye diken küpü -> Checkpoint 1
    static void Section1_BoostConveyorRollerAndPatrolSpike(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Section1_BoostConveyorRollerAndPatrolSpike");

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "StartIsland", new Vector3(0f, -1f, 0f), Vector3.one, s);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "WelcomeArch", new Vector3(0f, 1f, 2.4f), Quaternion.identity, Vector3.one, s);

        // İleri hızlandıran yeşil konveyör + atlama barı
        KayKitLevelKit.PlaceConveyorBelt("green/conveyor_4x8x1_green", "BoostConveyor_1A",
            new Vector3(0f, 0.0f, 9.2f), Quaternion.identity, beltSpeed: 2.6f, s);
        KayKitLevelKit.PlaceHurdleBar("yellow/barrier_4x1x1_yellow", "BoostHurdle_1A",
            new Vector3(0f, 1.0f, 9.2f), Quaternion.identity, new Vector3(0.95f, 0.55f, 0.65f), s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_1", new Vector3(0f, 2.7f, 9.2f), s);

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "LandingPad_1B", new Vector3(0f, 0.2f, 17.6f), Vector3.one, s);

        // Döner boru silindir köprüsü
        KayKitLevelKit.PlaceRollingCylinder("RollingCylinder_1C", new Vector3(0f, 0.25f, 25.4f), 4, 1.15f, 150f, s, alongZ: true, pushMultiplier: 0.58f);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_2", new Vector3(0f, 3.0f, 25.4f), s);

        // YENİ ARAÇ: Devriye gezen dikenli küp arenası
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "PatrolDeck_1D", new Vector3(0f, 0.5f, 34.4f), new Vector3(1.15f, 1f, 1.15f), s);
        KayKitLevelKit.PlacePatrollingSpikeBlock("PatrolSpike_1D", new Vector3(-2.4f, 1.5f, 34.4f), new Vector3(4.8f, 0f, 0f), s, patrolSpeed: 3.1f, spinSpeedDeg: 60f);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint1_Island", new Vector3(0f, 0.8f, 43.2f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(1, new Vector3(0f, 1.8f, 43.2f), Quaternion.Euler(0f, 90f, 0f), beacon, s, new Vector3(-2.0f, 0f, 2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnEastSign_1", new Vector3(0f, 1.8f, 45.6f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // BÖLÜM 2 (+X): Rampa -> delikli 4 kollu süpürücü -> kaybolan platform -> yana iten dar bant -> Checkpoint 2
    static void Section2_EastRampHoleSweeperBlinkAndDrift(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Section2_EastRampHoleSweeperBlinkAndDrift");

        KayKitLevelKit.PlaceSlope("yellow/platform_slope_4x6x4_yellow", "EastRamp_2A",
            new Vector3(6.0f, 0.8f, 43.2f), Quaternion.Euler(0f, -90f, 0f), Vector3.one, s);
        KayKitLevelKit.PlaceProp("blue/hoop_blue", "JumpHoop_2A", new Vector3(9.6f, 5.0f, 43.2f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 0.9f, s);

        // Delikli Arena + 4 Kollu Süpürücü
        KayKitLevelKit.PlaceHolePlatform("blue/platform_hole_6x6x1_blue", "HoleSweeperArena_2B",
            new Vector3(15.2f, 3.8f, 43.2f), new Vector3(1.35f, 1f, 1.35f), s);
        KayKitLevelKit.PlaceHighSweeper("red/swiper_quad_red", "HighSweeper_2B",
            new Vector3(15.2f, 4.8f, 43.2f), new Vector3(1.35f, 1.4f, 1.35f), 48f, isQuad: true, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_3", new Vector3(15.2f, 6.6f, 46.6f), s);

        // Risk/Ödül Elmas #1 (güneye file köprü)
        KayKitLevelKit.PlacePlatform("green/floor_net_4x4x1_green", "NetBridge_2", new Vector3(15.2f, 4.0f, 35.0f), Vector3.one, s);
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_1", new Vector3(15.2f, 4.2f, 29.8f), new Vector3(1.3f, 1f, 1.3f), s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_1", new Vector3(15.2f, 6.0f, 29.8f), s);

        // Kaybolan basamak -> Yana iten dar bant
        KayKitLevelKit.PlaceBlinkingPlatform("yellow/platform_4x4x1_yellow", "Blink_2C",
            new Vector3(23.4f, 4.0f, 43.2f), s, 2.1f, 0.6f, 0.9f, 0.2f);

        KayKitLevelKit.PlaceConveyorBelt("yellow/conveyor_2x8x1_yellow", "DriftBeam_2D",
            new Vector3(31.6f, 4.2f, 43.2f), Quaternion.Euler(0f, 90f, 0f), 2.0f, s, null, Vector3.right);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_4", new Vector3(31.6f, 6.6f, 43.2f), s);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint2_Island", new Vector3(40.8f, 4.4f, 43.2f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(2, new Vector3(40.8f, 5.4f, 43.2f), Quaternion.identity, beacon, s, new Vector3(2.0f, 0f, -2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnNorthSign_2", new Vector3(43.2f, 5.4f, 43.2f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // BÖLÜM 3 (+Z): Trambolin tırmanışı -> düğme & yükselen köprü + kapı -> zamanlı diken -> dönen çark -> Checkpoint 3
    static void Section3_TrampolineSwitchBridgeSpikesAndWheel(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Section3_TrampolineSwitchBridgeSpikesAndWheel");

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "TrampolineBase_3A", new Vector3(40.8f, 4.6f, 50.2f), Vector3.one, s);
        KayKitLevelKit.PlaceSpringPad("SpringPad_3A", new Vector3(40.8f, 4.85f, 50.2f), 10.6f, s);

        // Düğme Meydanı + Yükselen Köprüler + Kapı Bulmacası
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "SwitchPlaza_3B", new Vector3(40.8f, 10.8f, 58.0f), Vector3.one, s);
        KayKitLevelKit.PlacePlatform("green/platform_4x4x1_green", "ButtonAlcove_3B", new Vector3(48.0f, 11.0f, 58.0f), Vector3.one, s);

        var bridge1 = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "ActivatedBridge_8A",
            new Vector3(40.8f, 5.0f, 65.2f), new Vector3(0f, 6.0f, 0f), 6.5f, s);
        var bridge2 = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "ActivatedBridge_8B",
            new Vector3(40.8f, 5.0f, 71.4f), new Vector3(0f, 6.2f, 0f), 6.5f, s);
        var gate = KayKitLevelKit.PlaceActivatedBridge("red/barrier_4x1x2_red", "ActivatedGate_8",
            new Vector3(40.8f, 11.8f, 60.6f), new Vector3(0f, -3.2f, 0f), 5.0f, s, Quaternion.identity, new Vector3(1.5f, 1f, 1f));

        KayKitLevelKit.PlacePressureButton("BridgeButton_8", new Vector3(48.0f, 12.0f, 58.0f),
            new List<ActivatedBridge> { bridge1, bridge2, gate }, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_5", new Vector3(40.8f, 14.0f, 71.4f), s);

        // Zamanlı diken + Dönen çark
        KayKitLevelKit.PlaceTimedSpikeTrap("TimedSpikes_3C", new Vector3(40.8f, 11.4f, 77.6f), 0.3f, s);
        KayKitLevelKit.PlaceSpinningWheelDeck("SpinWheel_3D", new Vector3(40.8f, 11.8f, 86.2f), 1.15f, -36f, s);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint3_Island", new Vector3(40.8f, 12.0f, 96.0f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(3, new Vector3(40.8f, 13.0f, 96.0f), Quaternion.Euler(0f, -90f, 0f), beacon, s, new Vector3(2.0f, 0f, 2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnWestSign_3", new Vector3(40.8f, 13.0f, 98.4f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // BÖLÜM 4 (-X): Sarkaç balta -> ters konveyör + devriye diken küpü -> kaybolan zikzak -> hareketli platform -> Checkpoint 4
    static void Section4_WestHammerConveyorSpikeAndBlinkZigzag(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Section4_WestHammerConveyorSpikeAndBlinkZigzag");

        KayKitLevelKit.PlacePlatform("neutral/floor_wood_2x6", "HammerBridge_4A", new Vector3(32.6f, 12.5f, 96.0f), Vector3.one, s);
        KayKitLevelKit.PlaceSwingingHammer("SwingingHammer_4A", new Vector3(32.6f, 13.0f, 96.0f), s, speedRad: 1.35f, swingAngleDeg: 120f, phaseOffset: 0f);

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "MidPad_4B", new Vector3(25.4f, 12.0f, 96.0f), Vector3.one, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_6", new Vector3(25.4f, 14.6f, 96.0f), s);

        // Risk/Ödül Elmas #2 (kuzeye kaybolan platformla)
        KayKitLevelKit.PlaceBlinkingPlatform("green/platform_4x4x1_green", "Blink_4Side", new Vector3(25.4f, 12.2f, 102.2f), s, 2.0f, 0.6f, 0.9f, 0.4f);
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_2", new Vector3(25.4f, 12.4f, 107.4f), new Vector3(1.3f, 1f, 1.3f), s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_2", new Vector3(25.4f, 14.2f, 107.4f), s);

        // Ters konveyör + enine devriye atan diken küpü
        KayKitLevelKit.PlaceConveyorBelt("red/conveyor_4x8x1_red", "ReverseConveyor_4C",
            new Vector3(17.2f, 12.2f, 96.0f), Quaternion.Euler(0f, -90f, 0f), beltSpeed: -2.4f, s);
        KayKitLevelKit.PlacePatrollingSpikeBlock("PatrolSpike_4C", new Vector3(17.2f, 13.2f, 94.6f), new Vector3(0f, 0f, 2.8f), s, patrolSpeed: 2.5f, spinSpeedDeg: -65f, scale: 0.62f);

        // Çapraz kaybolan platformlar
        KayKitLevelKit.PlaceBlinkingPlatform("yellow/platform_4x4x1_yellow", "Blink_4D",
            new Vector3(9.0f, 12.4f, 98.0f), s, 1.9f, 0.6f, 1.0f, 0.3f);
        KayKitLevelKit.PlaceBlinkingPlatform("blue/platform_4x4x1_blue", "Blink_4E",
            new Vector3(2.8f, 12.6f, 94.0f), s, 1.9f, 0.6f, 1.0f, 1.6f);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_7", new Vector3(2.8f, 15.2f, 94.0f), s);

        // Yükselen hareketli platform
        KayKitLevelKit.PlaceMovingPlatform("yellow/platform_4x4x1_yellow", "MovingPlatform_4F",
            new Vector3(-3.4f, 12.8f, 96.0f), new Vector3(-5.6f, 0.8f, 0f), 3.0f, 0.55f, s);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint4_Island", new Vector3(-16.2f, 13.6f, 96.0f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(4, new Vector3(-16.2f, 14.6f, 96.0f), Quaternion.identity, beacon, s, new Vector3(-2.0f, 0f, -2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnNorthSign_4", new Vector3(-18.6f, 14.6f, 96.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // BÖLÜM 5 (+Z): Rampa -> döner silindir -> kaybolan zikzak -> çift bıçaklı testere arenası -> Zafer
    static void Section5_NorthRampRollerBlinkAndDoubleSaw(Transform parent)
    {
        var s = Sec(parent, "Section5_NorthRampRollerBlinkAndDoubleSaw");

        KayKitLevelKit.PlaceSlope("blue/platform_slope_4x6x4_blue", "NorthRamp_5A",
            new Vector3(-16.2f, 13.6f, 102.0f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, s);
        KayKitLevelKit.PlaceProp("yellow/hoop_yellow", "JumpHoop_5A", new Vector3(-16.2f, 17.9f, 105.6f), Quaternion.identity, Vector3.one * 0.9f, s);

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "Landing_5B", new Vector3(-16.2f, 16.6f, 109.2f), Vector3.one, s);

        // Risk/Ödül Elmas #3 (batıya kaybolan platform)
        KayKitLevelKit.PlaceBlinkingPlatform("green/platform_4x4x1_green", "Blink_5Side", new Vector3(-22.4f, 16.8f, 109.2f), s, 2.0f, 0.6f, 0.9f, 0.9f);
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_3", new Vector3(-27.6f, 17.0f, 109.2f), new Vector3(1.3f, 1f, 1.3f), s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_3", new Vector3(-27.6f, 18.8f, 109.2f), s);

        // Final döner boru silindir
        KayKitLevelKit.PlaceRollingCylinder("FinalRoller_5C", new Vector3(-16.2f, 16.75f, 117.0f), 4, 1.15f, -158f, s, alongZ: true, pushMultiplier: 0.58f);

        // Zikzak kaybolan platformlar
        KayKitLevelKit.PlaceBlinkingPlatform("yellow/platform_4x4x1_yellow", "Blink_5D",
            new Vector3(-14.2f, 17.0f, 125.0f), s, 1.85f, 0.6f, 1.0f, 0.2f);
        KayKitLevelKit.PlaceBlinkingPlatform("blue/platform_4x4x1_blue", "Blink_5E",
            new Vector3(-18.2f, 17.4f, 131.2f), s, 1.85f, 0.6f, 1.0f, 1.5f);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_8", new Vector3(-18.2f, 20.0f, 131.2f), s);

        // Çift bıçaklı testere arenası
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "DoubleSawArena_5F", new Vector3(-16.2f, 17.8f, 139.4f), new Vector3(1.35f, 1f, 1.35f), s);
        KayKitLevelKit.PlaceDoubleSlidingSawTrap("DoubleSaw_5F", new Vector3(-16.2f, 18.95f, 136.6f), new Vector3(0f, 0f, 5.6f), Quaternion.identity, s, 3.8f);

        // Zafer Zirvesi Arenası (Level 9'a geçiş)
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "VictorySummitArena", new Vector3(-16.2f, 16.8f, 150.6f), new Vector3(1.7f, 1f, 1.7f), s);
        KayKitLevelKit.PlaceVictoryZone(new Vector3(-16.2f, 18.8f, 150.6f), Quaternion.identity, "Level9", s);
    }
}
