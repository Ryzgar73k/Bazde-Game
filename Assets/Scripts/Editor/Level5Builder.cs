using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// KayKit Platformer Pack varlıklarını kullanarak Level 5 (Zagros Zikzak Zirvesi) sahnesini
/// Level 4'ün bir üst zorluk basamağı olarak çok yönlü zikzak rota, yeni rampalar,
/// konveyör bantları, delikli süpürücü arena, çift testere ve gökyüzü çemberleriyle oluşturur.
/// </summary>
public static class Level5Builder
{
    [MenuItem("Tools/Parkur/Level 5 Sahnesini Olustur")]
    public static void BuildLevel5Scene()
    {
        var ctx = KayKitLevelKit.CreateSceneContext(
            "Assets/Scenes/Level5.unity",
            "LEVEL 5",
            new Vector3(0f, 1.05f, -1.5f),
            Quaternion.identity,
            -14f,
            new Vector3(26f, -18f, 58f),
            new Vector3(240f, 8f, 240f));

        BuildSection1_RampAndConveyorStart(ctx.LevelRoot, ctx.BeaconMat);
        BuildSection2_EastRampHoleAndDoubleSaw(ctx.LevelRoot, ctx.BeaconMat);
        BuildSection3_WestSwitchbackRollersAndHammer(ctx.LevelRoot, ctx.BeaconMat);
        BuildSection4_EastSpikesConveyorAndSwitch(ctx.LevelRoot, ctx.BeaconMat);
        BuildSection5_ZigzagTwinRampsAndVictory(ctx.LevelRoot);

        KayKitLevelKit.SaveSceneAndRegisterBuild(ctx);
        Debug.Log("[Level5Builder] Level 5 (Zagros Zikzak Zirvesi) sahnesi başarıyla oluşturuldu!");
    }

    /// <summary>
    /// Unity -batchmode -executeMethod için: Level 5'i üretir, Level 4->5 geçişini günceller
    /// ve tüm 1-5 levellerin çevre prefablarını (dağ, güneş, deniz, bayrak; kalesiz) yeniler.
    /// </summary>
    public static void BuildLevel5AndRefreshAllEnvironmentsBatch()
    {
        // Level 4'ün bitişini Level5'e bağlamak için Level 4'ü de güncel kurucuyla yenile
        Level4Builder.BuildLevel4Scene();
        BuildLevel5Scene();
        KurdistanEnvironmentBuilder.RebuildAllLevelsEnvironmentBatch();
        KayKitLevelKit.RegisterAllStandardBuildScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("[Level5Builder] Batch işlem tamamlandı: Level 5 üretildi, Level 1-5 çevre prefabları yenilendi!");
    }

    static void BuildSection1_RampAndConveyorStart(Transform parent, Material beaconMat)
    {
        var sec = new GameObject("Section1_RampAndConveyorStart").transform;
        sec.SetParent(parent, false);

        // Başlangıç adası (top Y=1.0) + geniş kemer + yön oku platformu
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "StartIsland", new Vector3(0f, -1f, 0f), Vector3.one, sec);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "WelcomeArch", new Vector3(0f, 1f, 2.4f), Quaternion.identity, Vector3.one, sec);

        KayKitLevelKit.PlacePlatform("yellow/platform_arrow_4x4x1_yellow", "IntroArrowPad", new Vector3(0f, 0.2f, 7.6f), Vector3.one, sec);

        // Rampa 1 (+Z tırmanışı: Z=9.6 Y=1.2 -> Z=15.6 Y=4.2) + Atlama Çemberi (Hoop)
        KayKitLevelKit.PlaceSlope("blue/platform_slope_4x6x4_blue", "StartRamp_1A",
            new Vector3(0f, 0.2f, 12.6f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, sec);
        KayKitLevelKit.PlaceProp("blue/hoop_blue", "JumpHoop_1", new Vector3(0f, 4.4f, 16.8f), Quaternion.identity, Vector3.one * 0.9f, sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_1", new Vector3(0f, 5.7f, 16.8f), sec);

        KayKitLevelKit.PlacePlatform("blue/platform_4x4x1_blue", "RampLanding_1B", new Vector3(0f, 3.2f, 19.6f), Vector3.one, sec);

        // Ters yöne iten KayKit Konveyör Bandı + ortada engel barı
        KayKitLevelKit.PlaceConveyorBelt("yellow/conveyor_4x8x1_yellow", "ConveyorBelt_1",
            new Vector3(0f, 3.5f, 27.6f), Quaternion.identity, beltSpeed: -2.0f, sec);
        KayKitLevelKit.PlaceHurdleBar("yellow/barrier_4x1x1_yellow", "ConveyorHurdle_1",
            new Vector3(0f, 4.5f, 27.6f), Quaternion.identity, new Vector3(0.95f, 0.55f, 0.65f), sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_2", new Vector3(0f, 6.2f, 27.6f), sec);

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "ConveyorExit_1C", new Vector3(0f, 3.8f, 35.8f), Vector3.one, sec);

        // Checkpoint 1 -> Doğuya (+X) 90 derece zikzak dönüş!
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint1_Island", new Vector3(0f, 4.2f, 43.2f), Vector3.one, sec);
        KayKitLevelKit.PlaceCheckpoint(1, new Vector3(0f, 5.2f, 43.2f), Quaternion.Euler(0f, 90f, 0f), beaconMat, sec, new Vector3(-2.0f, 0f, 2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnEastSign_1", new Vector3(0f, 5.2f, 45.7f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.7f, sec, addCollider: true);
    }

    static void BuildSection2_EastRampHoleAndDoubleSaw(Transform parent, Material beaconMat)
    {
        var sec = new GameObject("Section2_EastRampHoleAndDoubleSaw").transform;
        sec.SetParent(parent, false);

        // Rampa 2 (+X Doğu tırmanışı: X=4.8 Y=5.2 -> X=10.8 Y=8.2)
        KayKitLevelKit.PlaceSlope("yellow/platform_slope_4x6x4_yellow", "EastRamp_2A",
            new Vector3(7.8f, 4.2f, 43.2f), Quaternion.Euler(0f, -90f, 0f), Vector3.one, sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_3", new Vector3(8.5f, 8.6f, 43.2f), sec);

        // Ortası gerçekten boş Delikli Arena + 4 kollu yüksek süpürücü
        KayKitLevelKit.PlaceHolePlatform("blue/platform_hole_6x6x1_blue", "HoleSweeperArena_2",
            new Vector3(17.2f, 7.2f, 43.2f), new Vector3(1.35f, 1f, 1.35f), sec);
        KayKitLevelKit.PlaceHighSweeper("red/swiper_quad_red", "HighSweeper_2",
            new Vector3(17.2f, 8.2f, 43.2f), new Vector3(1.35f, 1.4f, 1.35f), 46f, isQuad: true, sec);

        // Risk/Ödül Elmas #1: Güneye (-Z) uzanan yeşil file köprü
        KayKitLevelKit.PlacePlatform("green/floor_net_4x4x1_green", "NetBridge_2A", new Vector3(17.2f, 7.2f, 34.4f), Vector3.one, sec);
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_1", new Vector3(17.2f, 7.4f, 29.2f), new Vector3(1.3f, 1f, 1.3f), sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_1", new Vector3(17.2f, 9.2f, 29.2f), sec);

        // Doğuya devam + hareketli platform -> Kuzeye (+Z) dönüş!
        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "EastStep_2B", new Vector3(25.6f, 7.4f, 43.2f), Vector3.one, sec);
        KayKitLevelKit.PlaceMovingPlatform("yellow/platform_4x4x1_yellow", "MovingPlatform_2A",
            new Vector3(31.5f, 7.6f, 43.2f), new Vector3(6.0f, 0.8f, 0f), 3.1f, 0.5f, sec);

        // Kuzeye dönüş köşesi
        KayKitLevelKit.PlacePlatform("blue/platform_4x4x1_blue", "NorthCorner_2C", new Vector3(39.5f, 8.4f, 49.0f), Vector3.one, sec);
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnNorthSign_2", new Vector3(41.2f, 9.4f, 49.0f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 0.65f, sec, addCollider: true);

        // Çift Bıçaklı Kayar Testere Arenası (+Z)
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "DoubleSawArena_2",
            new Vector3(39.5f, 8.7f, 57.2f), new Vector3(1.35f, 1f, 1.35f), sec);
        KayKitLevelKit.PlaceDoubleSlidingSawTrap("DoubleSaw_2",
            new Vector3(39.5f, 9.85f, 54.4f), new Vector3(0f, 0f, 5.6f), Quaternion.identity, sec, slideSpeed: 3.4f);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_4", new Vector3(39.5f, 11.4f, 57.2f), sec);

        // Checkpoint 2 -> Keskin Batı (-X) zikzak dönüşü!
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint2_Island", new Vector3(39.5f, 9.2f, 66.8f), Vector3.one, sec);
        KayKitLevelKit.PlaceCheckpoint(2, new Vector3(39.5f, 10.2f, 66.8f), Quaternion.Euler(0f, -90f, 0f), beaconMat, sec, new Vector3(2.0f, 0f, 2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnWestSign_2", new Vector3(39.5f, 10.2f, 69.2f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.7f, sec, addCollider: true);
    }

    static void BuildSection3_WestSwitchbackRollersAndHammer(Transform parent, Material beaconMat)
    {
        var sec = new GameObject("Section3_WestSwitchbackRollersAndHammer").transform;
        sec.SetParent(parent, false);

        // Batı (-X) yönünde döner boru silindiri
        KayKitLevelKit.PlaceRollingCylinder("RollingCylinder_3A", new Vector3(31.2f, 10.0f, 66.8f), 4, 1.15f, 145f, sec, alongZ: false, pushMultiplier: 0.58f);

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "RollerMid_3", new Vector3(23.8f, 9.8f, 66.8f), Vector3.one, sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_5", new Vector3(23.8f, 12.2f, 66.8f), sec);

        // Sallanan Dikenli Çekiç Köprüsü (-X) — düzeltilmiş balta ekseni, 120° salınım ve 1.2 hız
        KayKitLevelKit.PlacePlatform("neutral/floor_wood_2x6", "HammerBridge_3", new Vector3(16.8f, 10.3f, 66.8f), Vector3.one, sec);
        KayKitLevelKit.PlaceSwingingHammer("SwingingHammer_3", new Vector3(16.8f, 10.8f, 66.8f), sec, speedRad: 1.2f, swingAngleDeg: 120f);

        // Geniş Rampa 3 (-X Batı tırmanışı, yumuşak giriş kotu Y=8.91) + Çember
        KayKitLevelKit.PlaceSlope("blue/platform_slope_6x6x4_blue", "WideRamp_3",
            new Vector3(8.8f, 8.91f, 66.8f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, sec);
        KayKitLevelKit.PlaceProp("yellow/hoop_yellow", "JumpHoop_3", new Vector3(8.8f, 14.3f, 66.8f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 0.9f, sec);

        // Gökyüzü Trambolini -> Kuzeye (+Z) +6m sıçrayış!
        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "TrampolineBase_3", new Vector3(1.5f, 12.8f, 66.8f), Vector3.one, sec);
        KayKitLevelKit.PlaceSpringPad("SpringPad_3", new Vector3(1.5f, 13.05f, 66.8f), 10.2f, sec);
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnNorthSign_3", new Vector3(-0.2f, 13.8f, 66.8f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 0.6f, sec, addCollider: true);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "SkyLanding_3B", new Vector3(1.5f, 18.8f, 74.2f), Vector3.one, sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_6", new Vector3(1.5f, 21.4f, 74.2f), sec);

        // Checkpoint 3 -> Yeniden Doğuya (+X) keskin zikzak!
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint3_Island", new Vector3(1.5f, 19.2f, 82.6f), Vector3.one, sec);
        KayKitLevelKit.PlaceCheckpoint(3, new Vector3(1.5f, 20.2f, 82.6f), Quaternion.Euler(0f, 90f, 0f), beaconMat, sec, new Vector3(-2.0f, 0f, 2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnEastSign_3", new Vector3(1.5f, 20.2f, 85.0f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.7f, sec, addCollider: true);
    }

    static void BuildSection4_EastSpikesConveyorAndSwitch(Transform parent, Material beaconMat)
    {
        var sec = new GameObject("Section4_EastSpikesConveyorAndSwitch").transform;
        sec.SetParent(parent, false);

        // Dönüşümlü Zamanlı Diken Tuzakları (+X)
        KayKitLevelKit.PlaceTimedSpikeTrap("TimedSpikes_4A", new Vector3(8.6f, 19.2f, 82.6f), 0.0f, sec);
        KayKitLevelKit.PlaceTimedSpikeTrap("TimedSpikes_4B", new Vector3(14.8f, 19.4f, 82.6f), 1.15f, sec);

        // Risk/Ödül Elmas #2 (Güneye uzanan dar file basamak)
        KayKitLevelKit.PlacePlatform("green/floor_net_2x2x1_green", "NetStep_4", new Vector3(14.8f, 19.5f, 77.6f), Vector3.one, sec);
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_2", new Vector3(14.8f, 19.7f, 73.2f), new Vector3(1.3f, 1f, 1.3f), sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_2", new Vector3(14.8f, 21.5f, 73.2f), sec);

        // Kırmızı Ters Konveyör + Bariyer (+X boyunca, -X yönüne iter)
        KayKitLevelKit.PlaceConveyorBelt("red/conveyor_4x8x1_red", "ReverseConveyor_4",
            new Vector3(23.0f, 19.8f, 82.6f), Quaternion.Euler(0f, 90f, 0f), beltSpeed: -2.3f, sec);
        KayKitLevelKit.PlaceHurdleBar("red/barrier_4x1x1_red", "ConveyorHurdle_4",
            new Vector3(23.0f, 20.8f, 82.6f), Quaternion.Euler(0f, 90f, 0f), new Vector3(0.95f, 0.55f, 0.65f), sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_7", new Vector3(23.0f, 22.5f, 82.6f), sec);

        // Düğme Meydanı ve Aktifleşen Köprü + Kapı Bulmacası
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "SwitchPlaza_4", new Vector3(32.2f, 20.2f, 82.6f), Vector3.one, sec);
        KayKitLevelKit.PlacePlatform("green/platform_4x4x1_green", "ButtonAlcove_4", new Vector3(32.2f, 20.4f, 89.8f), Vector3.one, sec);

        var bridge1 = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "ActivatedBridge_5A",
            new Vector3(38.6f, 14.2f, 82.6f), new Vector3(0f, 6.4f, 0f), 6.5f, sec);
        var bridge2 = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "ActivatedBridge_5B",
            new Vector3(44.6f, 14.2f, 82.6f), new Vector3(0f, 6.7f, 0f), 6.5f, sec);
        var gate = KayKitLevelKit.PlaceActivatedBridge("red/barrier_4x1x2_red", "ActivatedGate_5",
            new Vector3(34.8f, 21.2f, 82.6f), new Vector3(0f, -3.2f, 0f), 5.0f, sec, Quaternion.Euler(0f, 90f, 0f), new Vector3(1.5f, 1f, 1f));

        KayKitLevelKit.PlacePressureButton("BridgeButton_5", new Vector3(32.2f, 21.4f, 90.2f),
            new List<ActivatedBridge> { bridge1, bridge2, gate }, sec);

        // Checkpoint 4 -> Kuzeye (+Z) final tırmanışı!
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint4_Island", new Vector3(51.6f, 21.2f, 82.6f), Vector3.one, sec);
        KayKitLevelKit.PlaceCheckpoint(4, new Vector3(51.6f, 22.2f, 82.6f), Quaternion.identity, beaconMat, sec, new Vector3(2.0f, 0f, -2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnNorthSign_4", new Vector3(54.0f, 22.2f, 82.6f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 0.7f, sec, addCollider: true);
    }

    static void BuildSection5_ZigzagTwinRampsAndVictory(Transform parent)
    {
        var sec = new GameObject("Section5_ZigzagTwinRampsAndVictory").transform;
        sec.SetParent(parent, false);

        // Final Rampa 5A (+Z Kuzey tırmanışı: Z=87.6 Y=22.2 -> Z=93.6 Y=25.2)
        KayKitLevelKit.PlaceSlope("yellow/platform_slope_4x6x4_yellow", "SummitRamp_5A",
            new Vector3(51.6f, 21.2f, 90.6f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_8", new Vector3(51.6f, 26.8f, 93.6f), sec);

        // Köşe Teras -> Keskin Batı (-X) dönüş!
        KayKitLevelKit.PlacePlatform("blue/platform_4x4x1_blue", "SummitCorner_5B", new Vector3(51.6f, 24.4f, 98.0f), Vector3.one, sec);
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnWestSign_5", new Vector3(51.6f, 25.4f, 99.6f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.65f, sec, addCollider: true);

        // Dar Gökyüzü Rampası 5C (-X Batı tırmanışı: X=47.6 Y=25.4 -> X=41.6 Y=28.4) + Açılı Çember
        KayKitLevelKit.PlaceSlope("blue/platform_slope_2x6x4_blue", "SkyNarrowRamp_5C",
            new Vector3(44.6f, 24.4f, 98.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, sec);
        KayKitLevelKit.PlaceProp("yellow/hoop_angled_yellow", "JumpHoop_5", new Vector3(44.6f, 28.0f, 98.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 0.9f, sec);

        // Çapraz Yükselen Final Hareketli Platformu -> Zafer Zirvesi!
        KayKitLevelKit.PlaceMovingPlatform("yellow/platform_4x4x1_yellow", "FinalMover_5D",
            new Vector3(37.5f, 27.6f, 98.0f), new Vector3(-3.5f, 1.4f, 3.0f), 2.8f, 0.6f, sec);

        // Risk/Ödül Elmas #3 (Zirve yanı küçük ada)
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_3", new Vector3(26.5f, 29.2f, 109.8f), new Vector3(1.3f, 1f, 1.3f), sec);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_3", new Vector3(26.5f, 31.0f, 109.8f), sec);

        // Zafer Zirvesi Arenası (top Y=30.2)
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "VictorySummitArena", new Vector3(34.0f, 28.2f, 109.8f), new Vector3(1.7f, 1f, 1.7f), sec);
        KayKitLevelKit.PlaceVictoryZone(new Vector3(34.0f, 30.2f, 109.8f), Quaternion.identity, "Level6", sec);
    }
}
