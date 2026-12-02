using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// KayKit Platformer Pack varlıklarını kullanarak Level 6 (Zagros Zirve Geçidi) sahnesini
/// Level 5'teki düzeltilmiş balta/çekiç mekaniği (Y=7.9, Z-ekseni, 120° geniş salınım)
/// ve akıcı engel sıralaması temel alınarak, bir tık daha zorlu ve çok yönlü zikzak rota ile oluşturur.
/// </summary>
[InitializeOnLoad]
public static class Level6Builder
{
    private const string PendingBuildMarker = "Assets/Environment/Generated/.pending_build_level6";

    static Level6Builder()
    {
        EditorApplication.delayCall += TryRunPendingAutoBuild;
    }

    private static void TryRunPendingAutoBuild()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (!File.Exists(PendingBuildMarker))
            return;

        try { File.Delete(PendingBuildMarker); }
        catch { return; }

        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && active.isDirty)
        {
            bool saveFirst = EditorUtility.DisplayDialog(
                "Level 6 Hazır",
                "Level 6 sahnesi ve Biyom 6 çevre prefabları şimdi oluşturulacak.\nMevcut sahnedeki değişiklikler önce kaydedilsin mi?",
                "Kaydet ve Level 6'yı Üret",
                "İptal (Daha Sonra Menüden Üret)");
            if (!saveFirst) return;
            EditorSceneManager.SaveScene(active);
        }

        UpdateLevel5GoalToLevel6Safely();
        BuildLevel6Scene();
    }

    [MenuItem("Tools/Parkur/Level 6 Sahnesini Olustur")]
    public static void BuildLevel6Scene()
    {
        var ctx = KayKitLevelKit.CreateSceneContext(
            "Assets/Scenes/Level6.unity",
            "LEVEL 6",
            new Vector3(0f, 1.05f, -1.5f),
            Quaternion.identity,
            -14f,
            new Vector3(8f, -18f, 62f),
            new Vector3(260f, 8f, 260f));

        BuildSection1_ConveyorRampAndFixedAxe(ctx.LevelRoot, ctx.BeaconMat);
        BuildSection2_WestHoleSweeperAndInterleavedSpikes(ctx.LevelRoot, ctx.BeaconMat);
        BuildSection3_NorthDualRollersTrampolineAndDoubleSaw(ctx.LevelRoot, ctx.BeaconMat);
        BuildSection4_EastTwinAxesAndSwitchBridge(ctx.LevelRoot, ctx.BeaconMat);
        BuildSection5_ZigzagSkyRampsAndVictory(ctx.LevelRoot);

        KayKitLevelKit.SaveSceneAndRegisterBuild(ctx);
        Debug.Log("[Level6Builder] Level 6 (Zagros Zirve Geçidi) sahnesi başarıyla oluşturuldu!");
    }

    /// <summary>
    /// Unity -batchmode -executeMethod için: Level 5'teki manuel düzenlemelere dokunmadan
    /// yalnızca Level 5'in çıkış hedefini Level6 yapar, Level 6'yı ve Biyom 6 prefablarını üretir.
    /// </summary>
    public static void BuildLevel6Batch()
    {
        UpdateLevel5GoalToLevel6Safely();
        BuildLevel6Scene();
        KayKitLevelKit.RegisterAllStandardBuildScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("[Level6Builder] Batch işlem tamamlandı: Level 6 üretildi, Level 5 -> Level 6 geçişi bağlandı!");
    }

    /// <summary>
    /// Kullanıcının Level5.unity üzerindeki manuel düzenlemelerini (özellikle balta/çekiç ayarlarını)
    /// kesinlikle bozmadan yalnızca LevelGoal.nextSceneName alanını "Level6" olarak günceller.
    /// </summary>
    private static void UpdateLevel5GoalToLevel6Safely()
    {
        const string level5Path = "Assets/Scenes/Level5.unity";
        if (!File.Exists(level5Path)) return;

        Scene s5 = EditorSceneManager.OpenScene(level5Path, OpenSceneMode.Single);
        if (!s5.IsValid()) return;

        bool changed = false;
        foreach (var root in s5.GetRootGameObjects())
        {
            foreach (var goal in root.GetComponentsInChildren<LevelGoal>(true))
            {
                if (goal != null && goal.nextSceneName != "Level6")
                {
                    goal.nextSceneName = "Level6";
                    EditorUtility.SetDirty(goal);
                    changed = true;
                }
            }
        }

        if (changed)
        {
            EditorSceneManager.SaveScene(s5);
            Debug.Log("[Level6Builder] Level 5 manuel düzenlemeleri korunarak bitiş hedefi 'Level6' olarak güncellendi.");
        }
    }

    static void BuildSection1_ConveyorRampAndFixedAxe(Transform parent, Material beaconMat)
    {
        var sec = new GameObject("Section1_ConveyorRampAndFixedAxe").transform;
        sec.SetParent(parent, false);

        // Başlangıç Adası (top Y=1.0) + Geniş Kemer
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "StartIsland", new Vector3(0f, -1f, 0f), Vector3.one, sec);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "WelcomeArch", new Vector3(0f, 1f, 2.4f), Quaternion.identity, Vector3.one, sec);

        // Başlangıç Konveyör Bandı (+Z, ters yönde -2.2 itiş + engel barı)
        KayKitLevelKit.PlaceConveyorBelt("yellow/conveyor_4x8x1_yellow", "StartConveyor_1A",
            new Vector3(0f, 0.2f, 9.2f), Quaternion.identity, beltSpeed: -2.2f, sec);
        KayKitLevelKit.PlaceHurdleBar("yellow/barrier_4x1x1_yellow", "StartHurdle_1A",
            new Vector3(0f, 1.2f, 9.2f), Quaternion.identity, new Vector3(0.95f, 0.55f, 0.65f), sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_1", new Vector3(0f, 2.9f, 9.2f), sec);

        // Rampa 1B (+Z tırmanışı: Z=15.2 Y=1.2 -> Z=21.2 Y=4.2) + Atlama Çemberi
        KayKitLevelKit.PlaceSlope("blue/platform_slope_4x6x4_blue", "StartRamp_1B",
            new Vector3(0f, 0.2f, 18.2f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, sec);
        KayKitLevelKit.PlaceProp("blue/hoop_blue", "JumpHoop_1", new Vector3(0f, 4.4f, 22.5f), Quaternion.identity, Vector3.one * 0.9f, sec);

        // Köşe Terası -> Doğu (+X) 90° Zikzak Dönüş!
        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "CornerLanding_1C", new Vector3(0f, 3.2f, 25.4f), Vector3.one, sec);
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnEastSign_1", new Vector3(0f, 4.2f, 27.0f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.68f, sec, addCollider: true);

        // Düzeltilmiş Sallanan Balta/Çekiç #1 (+X köprüsü boyunca temiz 120° salınım)
        KayKitLevelKit.PlacePlatform("neutral/floor_wood_2x6", "HammerBridge_1", new Vector3(7.2f, 3.7f, 25.4f), Vector3.one, sec);
        KayKitLevelKit.PlaceSwingingHammer("SwingingHammer_1", new Vector3(7.2f, 4.2f, 25.4f), sec, speedRad: 1.30f, swingAngleDeg: 120f);

        // Doğu Köşe -> Kuzeye (+Z) Dönüş!
        KayKitLevelKit.PlacePlatform("blue/platform_4x4x1_blue", "EastStep_1D", new Vector3(14.4f, 3.4f, 25.4f), Vector3.one, sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_2", new Vector3(14.4f, 6.0f, 25.4f), sec);
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnNorthSign_1", new Vector3(16.0f, 4.4f, 25.4f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 0.65f, sec, addCollider: true);

        // Rampa 1E (+Z tırmanışı: Z=29.4 Y=4.4 -> Z=35.4 Y=7.4)
        KayKitLevelKit.PlaceSlope("yellow/platform_slope_4x6x4_yellow", "NorthRamp_1E",
            new Vector3(14.4f, 3.4f, 32.4f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, sec);

        // Checkpoint 1 -> Keskin Batı (-X) Zikzak!
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint1_Island", new Vector3(14.4f, 6.4f, 40.6f), Vector3.one, sec);
        KayKitLevelKit.PlaceCheckpoint(1, new Vector3(14.4f, 7.4f, 40.6f), Quaternion.Euler(0f, -90f, 0f), beaconMat, sec, new Vector3(2.0f, 0f, 2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnWestSign_1", new Vector3(14.4f, 7.4f, 43.0f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.7f, sec, addCollider: true);
    }

    static void BuildSection2_WestHoleSweeperAndInterleavedSpikes(Transform parent, Material beaconMat)
    {
        var sec = new GameObject("Section2_WestHoleSweeperAndInterleavedSpikes").transform;
        sec.SetParent(parent, false);

        // Delikli Arena + 4 Kollu Süpürücü (50°/sn — Level 5'ten bir tık daha dinamik)
        KayKitLevelKit.PlaceHolePlatform("blue/platform_hole_6x6x1_blue", "HoleSweeperArena_2",
            new Vector3(5.0f, 6.4f, 40.6f), new Vector3(1.35f, 1f, 1.35f), sec);
        KayKitLevelKit.PlaceHighSweeper("red/swiper_quad_red", "HighSweeper_2",
            new Vector3(5.0f, 7.4f, 40.6f), new Vector3(1.35f, 1.4f, 1.35f), 50f, isQuad: true, sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_3", new Vector3(5.0f, 9.2f, 44.0f), sec);

        // Risk/Ödül Elmas #1: Kuzeye (+Z) uzanan yeşil file köprü
        KayKitLevelKit.PlacePlatform("green/floor_net_4x4x1_green", "NetBridge_2A", new Vector3(5.0f, 6.6f, 49.0f), Vector3.one, sec);
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_1", new Vector3(5.0f, 6.8f, 54.4f), new Vector3(1.3f, 1f, 1.3f), sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_1", new Vector3(5.0f, 8.6f, 54.4f), sec);

        // Akıcı Sıralama (Level 5'teki iyileştirme): Diken -> Ters Konveyör -> Diken (-X boyunca)
        KayKitLevelKit.PlaceTimedSpikeTrap("TimedSpikes_2A", new Vector3(-3.4f, 6.6f, 40.6f), 0.0f, sec);

        KayKitLevelKit.PlaceConveyorBelt("red/conveyor_4x8x1_red", "ReverseConveyor_2B",
            new Vector3(-11.6f, 7.0f, 40.6f), Quaternion.Euler(0f, -90f, 0f), beltSpeed: -2.5f, sec);
        KayKitLevelKit.PlaceHurdleBar("red/barrier_4x1x1_red", "ConveyorHurdle_2B",
            new Vector3(-11.6f, 8.0f, 40.6f), Quaternion.Euler(0f, 90f, 0f), new Vector3(0.95f, 0.55f, 0.65f), sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_4", new Vector3(-11.6f, 9.7f, 40.6f), sec);

        KayKitLevelKit.PlaceTimedSpikeTrap("TimedSpikes_2C", new Vector3(-19.8f, 7.4f, 40.6f), 1.0f, sec);

        // Checkpoint 2 -> Kuzeye (+Z) Dönüş!
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint2_Island", new Vector3(-27.0f, 7.8f, 40.6f), Vector3.one, sec);
        KayKitLevelKit.PlaceCheckpoint(2, new Vector3(-27.0f, 8.8f, 40.6f), Quaternion.identity, beaconMat, sec, new Vector3(-2.0f, 0f, -2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnNorthSign_2", new Vector3(-29.4f, 8.8f, 40.6f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 0.7f, sec, addCollider: true);
    }

    static void BuildSection3_NorthDualRollersTrampolineAndDoubleSaw(Transform parent, Material beaconMat)
    {
        var sec = new GameObject("Section3_NorthDualRollersTrampolineAndDoubleSaw").transform;
        sec.SetParent(parent, false);

        // Zıt Yönde Dönen Çift Boru Silindir Köprüsü (+Z)
        KayKitLevelKit.PlaceRollingCylinder("RollingCylinder_3A", new Vector3(-27.0f, 8.6f, 49.0f), 4, 1.15f, 155f, sec, alongZ: true, pushMultiplier: 0.58f);

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "RollerMid_3", new Vector3(-27.0f, 8.5f, 56.6f), Vector3.one, sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_5", new Vector3(-27.0f, 11.2f, 56.6f), sec);

        KayKitLevelKit.PlaceRollingCylinder("RollingCylinder_3B", new Vector3(-27.0f, 8.8f, 64.2f), 4, 1.15f, -160f, sec, alongZ: true, pushMultiplier: 0.58f);

        // Gökyüzü Trambolini (+6.4m sıçrayış)
        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "TrampolineBase_3", new Vector3(-27.0f, 8.8f, 72.0f), Vector3.one, sec);
        KayKitLevelKit.PlaceSpringPad("SpringPad_3", new Vector3(-27.0f, 9.05f, 72.0f), 10.8f, sec);

        // Çift Bıçaklı Kayar Testere Arenası (+Z)
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "DoubleSawArena_3",
            new Vector3(-27.0f, 15.2f, 80.2f), new Vector3(1.35f, 1f, 1.35f), sec);
        KayKitLevelKit.PlaceDoubleSlidingSawTrap("DoubleSaw_3",
            new Vector3(-27.0f, 16.35f, 77.4f), new Vector3(0f, 0f, 5.6f), Quaternion.identity, sec, slideSpeed: 3.6f);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_6", new Vector3(-27.0f, 18.0f, 80.2f), sec);

        // Checkpoint 3 -> Doğuya (+X) Keskin Zikzak!
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint3_Island", new Vector3(-27.0f, 15.6f, 89.6f), Vector3.one, sec);
        KayKitLevelKit.PlaceCheckpoint(3, new Vector3(-27.0f, 16.6f, 89.6f), Quaternion.Euler(0f, 90f, 0f), beaconMat, sec, new Vector3(-2.0f, 0f, 2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnEastSign_3", new Vector3(-27.0f, 16.6f, 92.0f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.7f, sec, addCollider: true);
    }

    static void BuildSection4_EastTwinAxesAndSwitchBridge(Transform parent, Material beaconMat)
    {
        var sec = new GameObject("Section4_EastTwinAxesAndSwitchBridge").transform;
        sec.SetParent(parent, false);

        // Zıt Fazlı Çift Düzeltilmiş Balta/Çekiç Köprüsü (+X)
        KayKitLevelKit.PlacePlatform("neutral/floor_wood_2x6", "TwinHammerBridge_4A", new Vector3(-18.8f, 16.1f, 89.6f), Vector3.one, sec);
        KayKitLevelKit.PlaceSwingingHammer("SwingingHammer_4A", new Vector3(-18.8f, 16.6f, 89.6f), sec, speedRad: 1.35f, swingAngleDeg: 120f, phaseOffset: 0f);

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "HammerMidPad_4", new Vector3(-11.8f, 15.8f, 89.6f), Vector3.one, sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_7", new Vector3(-11.8f, 18.6f, 89.6f), sec);

        // Risk/Ödül Elmas #2 (Kuzeye uzanan dar file basamak)
        KayKitLevelKit.PlacePlatform("green/floor_net_2x2x1_green", "NetStep_4", new Vector3(-11.8f, 16.0f, 94.6f), Vector3.one, sec);
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_2", new Vector3(-11.8f, 16.2f, 99.0f), new Vector3(1.3f, 1f, 1.3f), sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_2", new Vector3(-11.8f, 18.0f, 99.0f), sec);

        KayKitLevelKit.PlacePlatform("neutral/floor_wood_2x6", "TwinHammerBridge_4B", new Vector3(-4.8f, 16.3f, 89.6f), Vector3.one, sec);
        KayKitLevelKit.PlaceSwingingHammer("SwingingHammer_4B", new Vector3(-4.8f, 16.8f, 89.6f), sec, speedRad: 1.35f, swingAngleDeg: 120f, phaseOffset: Mathf.PI);

        // Düğme Meydanı + Yükselen Köprüler + Kapı Bulmacası
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "SwitchPlaza_4", new Vector3(3.4f, 16.0f, 89.6f), Vector3.one, sec);
        KayKitLevelKit.PlacePlatform("green/platform_4x4x1_green", "ButtonAlcove_4", new Vector3(3.4f, 16.2f, 82.4f), Vector3.one, sec);

        var bridge1 = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "ActivatedBridge_6A",
            new Vector3(9.8f, 10.0f, 89.6f), new Vector3(0f, 6.4f, 0f), 6.5f, sec);
        var bridge2 = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "ActivatedBridge_6B",
            new Vector3(15.8f, 10.0f, 89.6f), new Vector3(0f, 6.7f, 0f), 6.5f, sec);
        var gate = KayKitLevelKit.PlaceActivatedBridge("red/barrier_4x1x2_red", "ActivatedGate_6",
            new Vector3(6.0f, 17.0f, 89.6f), new Vector3(0f, -3.2f, 0f), 5.0f, sec, Quaternion.Euler(0f, 90f, 0f), new Vector3(1.5f, 1f, 1f));

        KayKitLevelKit.PlacePressureButton("BridgeButton_6", new Vector3(3.4f, 17.2f, 82.0f),
            new List<ActivatedBridge> { bridge1, bridge2, gate }, sec);

        // Checkpoint 4 -> Kuzeye (+Z) Final Tırmanışı!
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint4_Island", new Vector3(22.8f, 17.0f, 89.6f), Vector3.one, sec);
        KayKitLevelKit.PlaceCheckpoint(4, new Vector3(22.8f, 18.0f, 89.6f), Quaternion.identity, beaconMat, sec, new Vector3(2.0f, 0f, -2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnNorthSign_4", new Vector3(25.2f, 18.0f, 89.6f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 0.7f, sec, addCollider: true);
    }

    static void BuildSection5_ZigzagSkyRampsAndVictory(Transform parent)
    {
        var sec = new GameObject("Section5_ZigzagSkyRampsAndVictory").transform;
        sec.SetParent(parent, false);

        // Final Rampa 5A (+Z tırmanışı: Z=94.6 Y=18.0 -> Z=100.6 Y=21.0) + Atlama Çemberi
        KayKitLevelKit.PlaceSlope("blue/platform_slope_4x6x4_blue", "SummitRamp_5A",
            new Vector3(22.8f, 17.0f, 97.6f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, sec);
        KayKitLevelKit.PlaceProp("yellow/hoop_yellow", "JumpHoop_5A", new Vector3(22.8f, 21.3f, 101.8f), Quaternion.identity, Vector3.one * 0.9f, sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_8", new Vector3(22.8f, 22.6f, 101.8f), sec);

        // Köşe Terası -> Doğuya (+X) Zikzak!
        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "SummitCorner_5B", new Vector3(22.8f, 20.2f, 104.8f), Vector3.one, sec);
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnEastSign_5", new Vector3(22.8f, 21.2f, 106.4f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.65f, sec, addCollider: true);

        // Dar Gökyüzü Rampası 5C (+X tırmanışı: X=26.8 Y=21.2 -> X=32.8 Y=24.2) + Açılı Çember
        KayKitLevelKit.PlaceSlope("yellow/platform_slope_2x6x4_yellow", "SkyNarrowRamp_5C",
            new Vector3(29.8f, 20.2f, 104.8f), Quaternion.Euler(0f, -90f, 0f), Vector3.one, sec);
        KayKitLevelKit.PlaceProp("blue/hoop_angled_blue", "JumpHoop_5C", new Vector3(29.8f, 24.0f, 104.8f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 0.9f, sec);

        // Yükselen Final Hareketli Platformu (+Z, +1.8m yükselme)
        KayKitLevelKit.PlaceMovingPlatform("yellow/platform_4x4x1_yellow", "FinalMover_5D",
            new Vector3(36.8f, 23.4f, 104.8f), new Vector3(0f, 1.8f, 6.2f), 3.0f, 0.55f, sec);

        // Risk/Ödül Elmas #3 (Zirve yanı küçük ada)
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_3", new Vector3(44.2f, 25.4f, 120.0f), new Vector3(1.3f, 1f, 1.3f), sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_3", new Vector3(44.2f, 27.2f, 120.0f), sec);

        // Zafer Zirvesi Arenası (top Y=26.4)
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "VictorySummitArena", new Vector3(36.8f, 24.4f, 120.0f), new Vector3(1.7f, 1f, 1.7f), sec);
        KayKitLevelKit.PlaceVictoryZone(new Vector3(36.8f, 26.4f, 120.0f), Quaternion.identity, "Level1", sec);
    }
}
