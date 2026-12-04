using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 10 (Zagros Antik Taş Labirenti):
/// 3 farklı yollu (Batı / Orta / Doğu) yüksek duvarlı labirent bölümü.
/// Giriş kapıları birbirinin aynısıdır; doğru yol hemen belli olmaz!
///  - Yol A (Batı): Kıvrımlı taş koridorlar, kaybolan basamak -> Çıkmaz Oda (bonus Güneş ödüllü)
///  - Yol B (Orta - en ana yol gibi görünen!): Konveyör ve labirent dönüşü -> Çıkmaz Oda (bonus Güneş ödüllü)
///  - Yol C (Doğu - TEK DOĞRU YOL!): Duvarlı koridor, zamanlı diken, gizli düğme & açılan kapı -> Üst Labirent -> Zirve!
/// </summary>
[InitializeOnLoad]
public static class Level10Builder
{
    private const string PendingBuildMarker = "Assets/Environment/Generated/.pending_build_level10";

    static Level10Builder()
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
                "Level 10 (Labirent) Hazır",
                "Yeni Level 10 (Zagros Antik Taş Labirenti) sahnesi ve Biyom 10 prefabları üretilecek.\nAçık sahnedeki değişiklikler önce kaydedilsin mi?",
                "Kaydet ve Level 10'u Üret",
                "İptal (Daha Sonra Menüden Üret)");
            if (!ok) return;
            EditorSceneManager.SaveScene(active);
        }

        UpdatePreviousGoalToLevel10Safely();
        BuildLevel10Scene();
    }

    static void UpdatePreviousGoalToLevel10Safely()
    {
        const string path = "Assets/Scenes/Level9.unity";
        if (!File.Exists(path)) return;

        Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        if (!s.IsValid()) return;

        bool changed = false;
        foreach (var root in s.GetRootGameObjects())
            foreach (var goal in root.GetComponentsInChildren<LevelGoal>(true))
                if (goal != null && goal.nextSceneName != "Level10")
                {
                    goal.nextSceneName = "Level10";
                    EditorUtility.SetDirty(goal);
                    changed = true;
                }

        if (changed) EditorSceneManager.SaveScene(s);
    }

    [MenuItem("Tools/Parkur/Level 10 Sahnesini Olustur (Labirent)")]
    public static void BuildLevel10Scene()
    {
        var ctx = KayKitLevelKit.CreateSceneContext(
            "Assets/Scenes/Level10.unity",
            "LEVEL 10 - LABİRENT",
            new Vector3(0f, 1.05f, -1.5f),
            Quaternion.identity,
            -14f,
            new Vector3(0f, -18f, 56f),
            new Vector3(340f, 8f, 340f));

        Section1_EntranceAndThreeWayHub(ctx.LevelRoot, ctx.BeaconMat);
        PathA_WestFalseMaze(ctx.LevelRoot);
        PathB_CenterFalseMaze(ctx.LevelRoot);
        PathC_EastTrueMaze(ctx.LevelRoot, ctx.BeaconMat);
        Section3_UpperLabyrinthAndSummit(ctx.LevelRoot, ctx.BeaconMat);

        KayKitLevelKit.SaveSceneAndRegisterBuild(ctx);
        Debug.Log("[Level10Builder] Level 10 (Zagros Antik Taş Labirenti — 3 Yol, 1 Doğru Çıkış) oluşturuldu!");
    }

    static Transform Sec(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    /// <summary>Üzerinden zıplanamayan/bakılamayan yüksek taş labirent duvarı.</summary>
    static void PlaceMazeWall(Transform parent, string name, Vector3 floorCenterPos, float yawDeg, float lengthScale = 1.0f, string prefab = "neutral/barrier_4x1x4")
    {
        KayKitLevelKit.PlaceProp(prefab, name, floorCenterPos, Quaternion.Euler(0f, yawDeg, 0f),
            new Vector3(lengthScale, 1.0f, 0.9f), parent, addCollider: true);
    }

    // =========================================================================
    // BÖLÜM 1 (+Z): Labirent Girişi ve 3 Özdeş Kapılı Büyük Meydan (Hub)
    // =========================================================================
    static void Section1_EntranceAndThreeWayHub(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Section1_EntranceAndThreeWayHub");

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "StartIsland", new Vector3(0f, -1.0f, 0f), Vector3.one, s);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "WelcomeArch", new Vector3(0f, 1.0f, 2.4f), Quaternion.identity, Vector3.one, s);

        // Giriş Koridoru (iki yanı yüksek labirent duvarlı)
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "EntryCorridor_1A", new Vector3(0f, 0.0f, 9.0f), new Vector3(1.0f, 1.0f, 1.6f), s);
        PlaceMazeWall(s, "EntryWall_L1", new Vector3(-2.7f, 1.0f, 6.6f), 90f, 1.15f);
        PlaceMazeWall(s, "EntryWall_L2", new Vector3(-2.7f, 1.0f, 11.4f), 90f, 1.15f);
        PlaceMazeWall(s, "EntryWall_R1", new Vector3(2.7f, 1.0f, 6.6f), 90f, 1.15f);
        PlaceMazeWall(s, "EntryWall_R2", new Vector3(2.7f, 1.0f, 11.4f), 90f, 1.15f);
        KayKitLevelKit.PlaceCollectible("Gunes_1", new Vector3(0f, 2.6f, 9.0f), s);

        // 3 YOLLU LABİRENT MEYDANI (13.2m x 12.0m) + Checkpoint 1
        KayKitLevelKit.PlacePlatform("yellow/platform_6x6x1_yellow", "Checkpoint1_Island", new Vector3(0f, 0.0f, 22.0f), new Vector3(2.2f, 1.0f, 2.0f), s);
        KayKitLevelKit.PlaceCheckpoint(1, new Vector3(0f, 1.0f, 20.0f), Quaternion.identity, beacon, s, new Vector3(3.4f, 0f, -3.4f));

        // 3 ÖZDEŞ GİZEMLİ KAPI (Hiçbir yön tabelası yok — doğru yol hemen belli olmaz!)
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "Gate_West_PathA", new Vector3(-6.1f, 1.0f, 22.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, s);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "Gate_Center_PathB", new Vector3(0.0f, 1.0f, 27.5f), Quaternion.identity, Vector3.one, s);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "Gate_East_PathC", new Vector3(6.1f, 1.0f, 22.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, s);

        // Meydan köşe sütunları (labirent hissi)
        KayKitLevelKit.PlaceProp("neutral/pillar_2x2x4", "HubPillar_NW", new Vector3(-5.6f, 1.0f, 26.8f), Quaternion.identity, Vector3.one, s, addCollider: true);
        KayKitLevelKit.PlaceProp("neutral/pillar_2x2x4", "HubPillar_NE", new Vector3(5.6f, 1.0f, 26.8f), Quaternion.identity, Vector3.one, s, addCollider: true);
        KayKitLevelKit.PlaceProp("neutral/pillar_2x2x4", "HubPillar_SW", new Vector3(-5.6f, 1.0f, 17.2f), Quaternion.identity, Vector3.one, s, addCollider: true);
        KayKitLevelKit.PlaceProp("neutral/pillar_2x2x4", "HubPillar_SE", new Vector3(5.6f, 1.0f, 17.2f), Quaternion.identity, Vector3.one, s, addCollider: true);
    }

    // =========================================================================
    // YOL A (BATI -X -> +Z): YANLIŞ YOL #1 (İnandırıcı Koridor -> Çıkmaz Oda + Bonus Güneş)
    // =========================================================================
    static void PathA_WestFalseMaze(Transform parent)
    {
        var s = Sec(parent, "PathA_WestFalseMaze");

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "WestHall_A1", new Vector3(-13.6f, 0.0f, 22.0f), new Vector3(1.8f, 1.0f, 1.0f), s);
        PlaceMazeWall(s, "WestWall_N1", new Vector3(-11.2f, 1.0f, 24.7f), 0f, 1.25f);
        PlaceMazeWall(s, "WestWall_N2", new Vector3(-16.2f, 1.0f, 24.7f), 0f, 1.25f);
        PlaceMazeWall(s, "WestWall_S1", new Vector3(-11.2f, 1.0f, 19.3f), 0f, 1.25f);
        PlaceMazeWall(s, "WestWall_S2", new Vector3(-16.2f, 1.0f, 19.3f), 0f, 1.25f);
        KayKitLevelKit.PlaceHurdleBar("yellow/barrier_4x1x1_yellow", "WestHurdle_A1", new Vector3(-13.6f, 1.0f, 22.0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(0.95f, 0.55f, 0.65f), s);
        KayKitLevelKit.PlaceCollectible("Gunes_2", new Vector3(-13.6f, 2.7f, 22.0f), s);

        // Köşe dönüşü (+Z kuzeye kıvrılır)
        KayKitLevelKit.PlacePlatform("yellow/platform_6x6x1_yellow", "WestCorner_A2", new Vector3(-23.6f, 0.2f, 22.0f), Vector3.one, s);
        PlaceMazeWall(s, "WestCornerWall_W", new Vector3(-26.3f, 1.2f, 22.0f), 90f, 1.4f);
        PlaceMazeWall(s, "WestCornerWall_S", new Vector3(-23.6f, 1.2f, 19.3f), 0f, 1.4f);

        // Kuzeye doğru kaybolan taş + ara taş (gerçek yol gibi görünür!)
        KayKitLevelKit.PlaceBlinkingPlatform("blue/platform_4x4x1_blue", "WestBlink_A3", new Vector3(-23.6f, 0.4f, 29.0f), s, 2.2f, 0.6f, 0.8f, 0.2f);
        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "WestMid_A3", new Vector3(-23.6f, 0.6f, 35.2f), Vector3.one, s);

        // ÇIKMAZ ODA (3 tarafı yüksek taş duvarla kapalı, içinde teselli/keşif ödülü Güneş!)
        KayKitLevelKit.PlacePlatform("red/platform_6x6x1_red", "WestDeadEnd_A4", new Vector3(-23.6f, 0.8f, 42.6f), Vector3.one, s);
        PlaceMazeWall(s, "WestDeadWall_N", new Vector3(-23.6f, 1.8f, 45.3f), 0f, 1.45f, "red/barrier_4x1x4_red");
        PlaceMazeWall(s, "WestDeadWall_W", new Vector3(-26.3f, 1.8f, 42.6f), 90f, 1.45f);
        PlaceMazeWall(s, "WestDeadWall_E", new Vector3(-20.9f, 1.8f, 42.6f), 90f, 1.45f);
        KayKitLevelKit.PlaceCollectible("Gunes_3", new Vector3(-23.6f, 3.4f, 43.0f), s);
    }

    // =========================================================================
    // YOL B (ORTA +Z -> -X): YANLIŞ YOL #2 (En Ana Yol Gibi Görünen Tuzak Koridor!)
    // =========================================================================
    static void PathB_CenterFalseMaze(Transform parent)
    {
        var s = Sec(parent, "PathB_CenterFalseMaze");

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "CenterHall_B1", new Vector3(0f, 0.0f, 35.4f), new Vector3(1.0f, 1.0f, 1.8f), s);
        PlaceMazeWall(s, "CenterWall_L1", new Vector3(-2.7f, 1.0f, 32.8f), 90f, 1.25f);
        PlaceMazeWall(s, "CenterWall_L2", new Vector3(-2.7f, 1.0f, 37.8f), 90f, 1.25f);
        PlaceMazeWall(s, "CenterWall_R1", new Vector3(2.7f, 1.0f, 32.8f), 90f, 1.25f);
        PlaceMazeWall(s, "CenterWall_R2", new Vector3(2.7f, 1.0f, 37.8f), 90f, 1.25f);
        KayKitLevelKit.PlaceCollectible("Gunes_4", new Vector3(0f, 2.6f, 35.4f), s);

        // Ters konveyör koridoru (gerçek ana yol hissi verir)
        KayKitLevelKit.PlaceConveyorBelt("yellow/conveyor_4x8x1_yellow", "CenterConveyor_B2",
            new Vector3(0f, 0.2f, 46.6f), Quaternion.identity, beltSpeed: -1.8f, s);
        PlaceMazeWall(s, "CenterConvWall_L", new Vector3(-2.3f, 1.2f, 46.6f), 90f, 1.8f);
        PlaceMazeWall(s, "CenterConvWall_R", new Vector3(2.3f, 1.2f, 46.6f), 90f, 1.8f);

        // Batıya zorlayan labirent köşesi
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "CenterCorner_B3", new Vector3(0f, 0.4f, 55.6f), Vector3.one, s);
        PlaceMazeWall(s, "CenterCornerWall_N", new Vector3(0f, 1.4f, 58.3f), 0f, 1.45f);
        PlaceMazeWall(s, "CenterCornerWall_E", new Vector3(2.7f, 1.4f, 55.6f), 90f, 1.45f);

        // ÇIKMAZ ODA (3 yanı kapalı, keşif ödülü Güneş!)
        KayKitLevelKit.PlacePlatform("red/platform_6x6x1_red", "CenterDeadEnd_B4", new Vector3(-8.0f, 0.6f, 55.6f), Vector3.one, s);
        PlaceMazeWall(s, "CenterDeadWall_W", new Vector3(-10.7f, 1.6f, 55.6f), 90f, 1.45f, "red/barrier_4x1x4_red");
        PlaceMazeWall(s, "CenterDeadWall_N", new Vector3(-8.0f, 1.6f, 58.3f), 0f, 1.45f);
        PlaceMazeWall(s, "CenterDeadWall_S", new Vector3(-8.0f, 1.6f, 52.9f), 0f, 1.45f);
        KayKitLevelKit.PlaceCollectible("Gunes_5", new Vector3(-8.0f, 3.2f, 55.6f), s);
    }

    // =========================================================================
    // YOL C (DOĞU +X -> +Z): TEK DOĞRU YOL! (Gizli Düğme & Açılan Labirent Kapısı -> CP2)
    // =========================================================================
    static void PathC_EastTrueMaze(Transform parent, Material beacon)
    {
        var s = Sec(parent, "PathC_EastTrueMaze");

        // Diğer iki yol ile birebir aynı gizemli yüksek duvarlı giriş
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "EastHall_C1", new Vector3(13.6f, 0.0f, 22.0f), new Vector3(1.8f, 1.0f, 1.0f), s);
        PlaceMazeWall(s, "EastWall_N1", new Vector3(11.2f, 1.0f, 24.7f), 0f, 1.25f);
        PlaceMazeWall(s, "EastWall_N2", new Vector3(16.2f, 1.0f, 24.7f), 0f, 1.25f);
        PlaceMazeWall(s, "EastWall_S1", new Vector3(11.2f, 1.0f, 19.3f), 0f, 1.25f);
        PlaceMazeWall(s, "EastWall_S2", new Vector3(16.2f, 1.0f, 19.3f), 0f, 1.25f);
        KayKitLevelKit.PlaceCollectible("Gunes_6", new Vector3(13.6f, 2.6f, 22.0f), s);

        // Kuzeye dönüş köşesi
        KayKitLevelKit.PlacePlatform("yellow/platform_6x6x1_yellow", "EastCorner_C2", new Vector3(23.6f, 0.2f, 22.0f), Vector3.one, s);
        PlaceMazeWall(s, "EastCornerWall_E", new Vector3(26.3f, 1.2f, 22.0f), 90f, 1.4f);
        PlaceMazeWall(s, "EastCornerWall_S", new Vector3(23.6f, 1.2f, 19.3f), 0f, 1.4f);

        // Duvarlı zamanlı diken geçidi
        KayKitLevelKit.PlaceTimedSpikeTrap("TimedSpikes_C3", new Vector3(23.6f, 0.4f, 29.0f), 0.3f, s);
        PlaceMazeWall(s, "EastSpikeWall_W", new Vector3(21.3f, 1.4f, 29.0f), 90f, 1.0f);
        PlaceMazeWall(s, "EastSpikeWall_E", new Vector3(25.9f, 1.4f, 29.0f), 90f, 1.0f);

        // GİZLİ LABİRENT KAPISI ODASI: Önce çıkmaz gibi görünen kırmızı duvar, yan odadaki düğmeyle iner ve köprü yükselir!
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "EastMazeRoom_C4", new Vector3(23.6f, 0.6f, 36.0f), Vector3.one, s);
        PlaceMazeWall(s, "EastRoomWall_W", new Vector3(20.9f, 1.6f, 36.0f), 90f, 1.4f);

        KayKitLevelKit.PlacePlatform("green/platform_4x4x1_green", "SecretButtonAlcove_C4", new Vector3(30.4f, 0.8f, 36.0f), Vector3.one, s);
        var secretGate = KayKitLevelKit.PlaceActivatedBridge("red/barrier_4x1x4_red", "MazeSecretGate_10",
            new Vector3(23.6f, 1.6f, 38.6f), new Vector3(0f, -4.6f, 0f), 5.0f, s, Quaternion.identity, new Vector3(1.45f, 1.0f, 0.9f));
        var secretBridge = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "MazeBridge_C5",
            new Vector3(23.6f, -4.4f, 43.2f), new Vector3(0f, 5.2f, 0f), 6.2f, s);

        KayKitLevelKit.PlacePressureButton("MazeGateButton_10", new Vector3(30.4f, 1.8f, 36.0f),
            new List<ActivatedBridge> { secretGate, secretBridge }, s);

        // DOĞRU YOLUN ÖDÜLÜ: Checkpoint 2!
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint2_Island", new Vector3(23.6f, 1.0f, 50.4f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(2, new Vector3(23.6f, 2.0f, 50.4f), Quaternion.identity, beacon, s, new Vector3(2.0f, 0f, -2.0f));
    }

    // =========================================================================
    // BÖLÜM 3 (+Z -> -X -> +Z): Üst Taş Labirent, Çark, Silindir, Balta & Zirve
    // =========================================================================
    static void Section3_UpperLabyrinthAndSummit(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Section3_UpperLabyrinthAndSummit");

        // Labirent duvarlarının üstüne çıkan rampa (gerideki 3 yolu yukarıdan görebilirsin!)
        KayKitLevelKit.PlaceSlope("yellow/platform_slope_4x6x4_yellow", "UpperRamp_3A",
            new Vector3(23.6f, 1.0f, 56.4f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, s);

        // Üst labirent arenası + orta duvar + devriye diken küpü
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "UpperMaze_3B", new Vector3(23.6f, 4.0f, 64.4f), new Vector3(1.4f, 1.0f, 1.4f), s);
        PlaceMazeWall(s, "UpperDivider_3B", new Vector3(23.6f, 5.0f, 65.8f), 0f, 0.9f);
        KayKitLevelKit.PlacePatrollingSpikeBlock("PatrolSpike_3B", new Vector3(20.6f, 5.0f, 62.6f), new Vector3(6.0f, 0f, 0f), s, patrolSpeed: 3.0f, spinSpeedDeg: 60f, scale: 0.65f);
        KayKitLevelKit.PlaceCollectible("Gunes_7", new Vector3(23.6f, 7.6f, 64.4f), s);

        // Dönen çark -> Checkpoint 3
        KayKitLevelKit.PlaceSpinningWheelDeck("SpinWheel_3C", new Vector3(23.6f, 4.4f, 75.8f), 1.15f, 32f, s);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint3_Island", new Vector3(23.6f, 4.8f, 86.0f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(3, new Vector3(23.6f, 5.8f, 86.0f), Quaternion.Euler(0f, -90f, 0f), beacon, s, new Vector3(2.0f, 0f, 2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnWestSign_3", new Vector3(23.6f, 5.8f, 88.4f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.68f, s, addCollider: true);

        // Batıya (-X): Düz kapaklı döner silindir -> sarkaç balta (Y=7.7, 140°) -> trambolin kulesi
        KayKitLevelKit.PlaceRollingCylinder("RollingCylinder_4A", new Vector3(15.2f, 5.0f, 86.0f), 4, 1.15f, 135f, s, alongZ: false, pushMultiplier: 0.52f);
        KayKitLevelKit.PlaceCollectible("Gunes_8", new Vector3(15.2f, 7.8f, 86.0f), s);

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "WestMid_4B", new Vector3(7.2f, 5.2f, 86.0f), Vector3.one, s);
        KayKitLevelKit.PlaceBlinkingPlatform("green/platform_4x4x1_green", "Blink_4Side", new Vector3(7.2f, 5.4f, 92.2f), s, 2.0f, 0.6f, 0.9f, 0.4f);
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "BonusPedestal_4", new Vector3(7.2f, 5.6f, 97.4f), new Vector3(1.3f, 1f, 1.3f), s);
        KayKitLevelKit.PlaceCollectible("Gunes_9", new Vector3(7.2f, 7.6f, 97.4f), s);

        KayKitLevelKit.PlacePlatform("neutral/floor_wood_2x6", "HammerBridge_4C", new Vector3(0.0f, 5.7f, 86.0f), Vector3.one, s);
        KayKitLevelKit.PlaceSwingingHammer("SwingingHammer_4C", new Vector3(0.0f, 6.2f, 86.0f), s, speedRad: 1.30f, swingAngleDeg: 140f);

        // Kule Trambolini -> Labirent Zirvesi (Level 11'e geçiş)
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "LabyrinthLookout_4D", new Vector3(-8.0f, 5.4f, 86.0f), Vector3.one, s);
        KayKitLevelKit.PlaceSpringPad("SpringPad_4D", new Vector3(-8.0f, 5.65f, 86.0f), 9.6f, s);

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "SummitStep_4E", new Vector3(-8.0f, 11.4f, 93.4f), Vector3.one, s);
        KayKitLevelKit.PlaceCollectible("Gunes_10", new Vector3(-8.0f, 14.2f, 93.4f), s);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "VictorySummitArena", new Vector3(-8.0f, 10.6f, 102.8f), new Vector3(1.7f, 1f, 1.7f), s);
        KayKitLevelKit.PlaceVictoryZone(new Vector3(-8.0f, 12.6f, 102.8f), Quaternion.identity, "Level11", s);
    }
}
