using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 7 (Zagros Alacakaranlık Geçidi): Level 6'dan bir tık daha zor.
/// YENİ MEKANİKLER: Kaybolan/yanıp sönen platformlar (BlinkingPlatform, zikzak dizilimli),
/// yana doğru iten dar konveyör köprü (kenara sürükler), spike -> bant -> balta kombinasyonları.
/// Rota: +Z -> -X (batı) -> +Z -> +X (doğu) -> +Z (kuzey final).
/// </summary>
[InitializeOnLoad]
public static class Level7Builder
{
    private const string PendingBuildMarker = "Assets/Environment/Generated/.pending_build_level7";

    static Level7Builder()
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
                "Level 7 Hazır",
                "Level 7 sahnesi ve Biyom 7 prefabları üretilecek.\nAçık sahnedeki değişiklikler önce kaydedilsin mi?",
                "Kaydet ve Level 7'yi Üret",
                "İptal (Daha Sonra Menüden Üret)");
            if (!ok) return;
            EditorSceneManager.SaveScene(active);
        }

        UpdatePreviousGoalToLevel7Safely();
        BuildLevel7Scene();
    }

    /// <summary>Level 6'daki manuel düzenlemelere dokunmadan yalnızca bitiş hedefini Level7 yapar.</summary>
    static void UpdatePreviousGoalToLevel7Safely()
    {
        const string path = "Assets/Scenes/Level6.unity";
        if (!File.Exists(path)) return;

        Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        if (!s.IsValid()) return;

        bool changed = false;
        foreach (var root in s.GetRootGameObjects())
            foreach (var goal in root.GetComponentsInChildren<LevelGoal>(true))
                if (goal != null && goal.nextSceneName != "Level7")
                {
                    goal.nextSceneName = "Level7";
                    EditorUtility.SetDirty(goal);
                    changed = true;
                }

        if (changed) EditorSceneManager.SaveScene(s);
    }

    [MenuItem("Tools/Parkur/Level 7 Sahnesini Olustur")]
    public static void BuildLevel7Scene()
    {
        var ctx = KayKitLevelKit.CreateSceneContext(
            "Assets/Scenes/Level7.unity",
            "LEVEL 7",
            new Vector3(0f, 1.05f, -1.5f),
            Quaternion.identity,
            -14f,
            new Vector3(0f, -18f, 70f),
            new Vector3(300f, 8f, 300f));

        Section1_BlinkingStaircase(ctx.LevelRoot, ctx.BeaconMat);
        Section2_WestRampSpikesAndDriftBeam(ctx.LevelRoot, ctx.BeaconMat);
        Section3_BlinkingZigzagAndWheel(ctx.LevelRoot, ctx.BeaconMat);
        Section4_EastTwinAxesAndMover(ctx.LevelRoot, ctx.BeaconMat);
        Section5_NorthRampBlinkChainAndDoubleSaw(ctx.LevelRoot);

        KayKitLevelKit.SaveSceneAndRegisterBuild(ctx);
        Debug.Log("[Level7Builder] Level 7 (Zagros Alacakaranlık Geçidi) oluşturuldu!");
    }

    static Transform Sec(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    // BÖLÜM 1 (+Z): Zikzak dizilimli kaybolan platform merdiveni -> Checkpoint 1
    static void Section1_BlinkingStaircase(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Section1_BlinkingStaircase");

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "StartIsland", new Vector3(0f, -1f, 0f), Vector3.one, s);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "WelcomeArch", new Vector3(0f, 1f, 2.4f), Quaternion.identity, Vector3.one, s);

        float[] xs = { 0f, 2.2f, -2.2f, 0f };
        float[] phases = { 0f, 1.2f, 2.4f, 0.6f };
        for (int i = 0; i < 4; i++)
        {
            KayKitLevelKit.PlaceBlinkingPlatform("blue/platform_4x4x1_blue", $"Blink_1{(char)('A' + i)}",
                new Vector3(xs[i], 0.2f + i * 0.2f, 7.6f + i * 6.4f), s, 2.2f, 0.6f, 0.8f, phases[i]);
        }
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_1", new Vector3(-2.2f, 2.6f, 20.4f), s);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint1_Island", new Vector3(0f, 1.0f, 34.6f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(1, new Vector3(0f, 2.0f, 34.6f), Quaternion.Euler(0f, -90f, 0f), beacon, s, new Vector3(2.0f, 0f, 2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnWestSign_1", new Vector3(-2.4f, 2.0f, 37.0f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // BÖLÜM 2 (-X): Rampa -> güvenli pad -> zamanlı diken -> YANA İTEN dar bant -> Checkpoint 2
    static void Section2_WestRampSpikesAndDriftBeam(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Section2_WestRampSpikesAndDriftBeam");

        KayKitLevelKit.PlaceSlope("blue/platform_slope_4x6x4_blue", "WestRamp_2A",
            new Vector3(-6.0f, 1.0f, 34.6f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, s);

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "SafePad_2B", new Vector3(-11.4f, 4.0f, 34.6f), Vector3.one, s);

        // Risk/Ödül Elmas #1 (güneye file köprü)
        KayKitLevelKit.PlacePlatform("green/floor_net_4x4x1_green", "NetBridge_2", new Vector3(-11.4f, 4.0f, 29.2f), Vector3.one, s);
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_1", new Vector3(-11.4f, 4.2f, 24.0f), new Vector3(1.3f, 1f, 1.3f), s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_1", new Vector3(-11.4f, 6.0f, 24.0f), s);

        KayKitLevelKit.PlaceTimedSpikeTrap("TimedSpikes_2C", new Vector3(-17.6f, 4.0f, 34.6f), 0.4f, s);

        // YENİ: Dar (2m) bant, yürüyüş yönüne DİK (güneye) iter -> kenara sürükler, sürekli düzeltme gerekir
        KayKitLevelKit.PlaceConveyorBelt("yellow/conveyor_2x8x1_yellow", "DriftBeam_2D",
            new Vector3(-26.2f, 4.0f, 34.6f), Quaternion.Euler(0f, 90f, 0f), 2.0f, s, null, Vector3.right);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_2", new Vector3(-26.2f, 6.4f, 34.6f), s);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint2_Island", new Vector3(-35.6f, 4.0f, 34.6f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(2, new Vector3(-35.6f, 5.0f, 34.6f), Quaternion.identity, beacon, s, new Vector3(-2.0f, 0f, -2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnNorthSign_2", new Vector3(-33.4f, 5.0f, 32.2f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // BÖLÜM 3 (+Z): Çapraz zikzak kaybolan platformlar -> dönen çark -> Checkpoint 3
    static void Section3_BlinkingZigzagAndWheel(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Section3_BlinkingZigzagAndWheel");

        float[] xs = { -33.4f, -37.8f, -33.4f, -37.8f };
        float[] phases = { 0.3f, 1.7f, 0.9f, 2.5f };
        for (int i = 0; i < 4; i++)
        {
            KayKitLevelKit.PlaceBlinkingPlatform("yellow/platform_4x4x1_yellow", $"Blink_3{(char)('A' + i)}",
                new Vector3(xs[i], 4.4f + i * 0.4f, 40.2f + i * 6.4f), s, 1.9f, 0.6f, 1.0f, phases[i]);
        }
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_3", new Vector3(-33.4f, 7.6f, 53.0f), s);

        KayKitLevelKit.PlaceSpinningWheelDeck("SpinWheel_3", new Vector3(-35.6f, 6.0f, 67.8f), 1.15f, 34f, s);

        KayKitLevelKit.PlacePlatform("blue/platform_4x4x1_blue", "WheelExit_3", new Vector3(-35.6f, 6.2f, 76.2f), Vector3.one, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_4", new Vector3(-35.6f, 8.6f, 76.2f), s);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint3_Island", new Vector3(-35.6f, 6.2f, 83.6f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(3, new Vector3(-35.6f, 7.2f, 83.6f), Quaternion.Euler(0f, 90f, 0f), beacon, s, new Vector3(-2.0f, 0f, 2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnEastSign_3", new Vector3(-37.6f, 7.2f, 86.2f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // BÖLÜM 4 (+X): Zıt fazlı çift balta köprüsü -> kaybolan yan platformlu elmas -> hareketli platform -> Checkpoint 4
    static void Section4_EastTwinAxesAndMover(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Section4_EastTwinAxesAndMover");

        KayKitLevelKit.PlacePlatform("neutral/floor_wood_2x6", "HammerBridge_4A", new Vector3(-28.6f, 6.7f, 83.6f), Vector3.one, s);
        KayKitLevelKit.PlaceSwingingHammer("SwingingHammer_4A", new Vector3(-28.6f, 7.2f, 83.6f), s, speedRad: 1.35f, swingAngleDeg: 120f, phaseOffset: 0f);

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "MidPad_4", new Vector3(-21.2f, 6.2f, 83.6f), Vector3.one, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_5", new Vector3(-21.2f, 8.8f, 83.6f), s);

        // Risk/Ödül Elmas #2: kaybolan platformla kuzeye
        KayKitLevelKit.PlaceBlinkingPlatform("green/platform_4x4x1_green", "Blink_4Side", new Vector3(-21.2f, 6.4f, 90.0f), s, 2.0f, 0.6f, 1.0f, 0.5f);
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_2", new Vector3(-21.2f, 6.6f, 95.2f), new Vector3(1.3f, 1f, 1.3f), s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_2", new Vector3(-21.2f, 8.5f, 95.2f), s);

        KayKitLevelKit.PlacePlatform("neutral/floor_wood_2x6", "HammerBridge_4B", new Vector3(-13.8f, 6.7f, 83.6f), Vector3.one, s);
        KayKitLevelKit.PlaceSwingingHammer("SwingingHammer_4B", new Vector3(-13.8f, 7.2f, 83.6f), s, speedRad: 1.35f, swingAngleDeg: 120f, phaseOffset: Mathf.PI);

        KayKitLevelKit.PlaceMovingPlatform("yellow/platform_4x4x1_yellow", "MovingPlatform_4C",
            new Vector3(-6.6f, 6.2f, 83.6f), new Vector3(6.0f, 0.8f, 0f), 3.0f, 0.6f, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_8", new Vector3(-0.6f, 9.6f, 83.6f), s);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint4_Island", new Vector3(5.2f, 7.0f, 83.6f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(4, new Vector3(5.2f, 8.0f, 83.6f), Quaternion.identity, beacon, s, new Vector3(2.0f, 0f, -2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnNorthSign_4", new Vector3(2.4f, 8.0f, 80.8f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // BÖLÜM 5 (+Z): Rampa -> zikzak kaybolan zincir -> çift bıçaklı testere arenası -> Zafer
    static void Section5_NorthRampBlinkChainAndDoubleSaw(Transform parent)
    {
        var s = Sec(parent, "Section5_NorthRampBlinkChainAndDoubleSaw");

        KayKitLevelKit.PlaceSlope("yellow/platform_slope_4x6x4_yellow", "NorthRamp_5A",
            new Vector3(5.2f, 7.0f, 89.6f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, s);
        KayKitLevelKit.PlacePlatform("blue/platform_4x4x1_blue", "Landing_5B", new Vector3(5.2f, 10.0f, 94.6f), Vector3.one, s);

        // Risk/Ödül Elmas #3: doğuya kaybolan platform
        KayKitLevelKit.PlaceBlinkingPlatform("green/platform_4x4x1_green", "Blink_5Side", new Vector3(11.4f, 10.4f, 94.6f), s, 2.0f, 0.6f, 1.0f, 1.1f);
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_3", new Vector3(16.6f, 10.6f, 94.6f), new Vector3(1.3f, 1f, 1.3f), s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_3", new Vector3(16.6f, 12.5f, 94.6f), s);

        float[] xs = { 7.4f, 3.0f, 7.4f };
        float[] phases = { 0.2f, 1.5f, 2.6f };
        for (int i = 0; i < 3; i++)
        {
            KayKitLevelKit.PlaceBlinkingPlatform("yellow/platform_4x4x1_yellow", $"Blink_5{(char)('C' + i)}",
                new Vector3(xs[i], 10.4f + i * 0.4f, 101.0f + i * 6.4f), s, 1.8f, 0.6f, 1.1f, phases[i]);
        }
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_7", new Vector3(3.0f, 13.2f, 107.4f), s);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "DoubleSawArena_5", new Vector3(5.2f, 11.4f, 121.6f), new Vector3(1.35f, 1f, 1.35f), s);
        KayKitLevelKit.PlaceDoubleSlidingSawTrap("DoubleSaw_5", new Vector3(5.2f, 12.55f, 118.8f), new Vector3(0f, 0f, 5.6f), Quaternion.identity, s, 3.8f);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_6", new Vector3(5.2f, 14.0f, 121.6f), s);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "VictorySummitArena", new Vector3(5.2f, 10.4f, 132.0f), new Vector3(1.7f, 1f, 1.7f), s);
        KayKitLevelKit.PlaceVictoryZone(new Vector3(5.2f, 12.4f, 132.0f), Quaternion.identity, "Level8", s);
    }
}
