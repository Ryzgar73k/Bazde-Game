using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 11 (Karanlık Gölge Labirenti):
/// Level 10'daki 3 yollu labirent mantığının daha karmaşık, ÇİFT AŞAMALI ve KARANLIK temalı sürümü!
///  - AŞAMA 1 (Checkpoint 1 - 3 Özdeş Karanlık Kapı):
///      * Orta Yol (Yanlış #1): Sahte düğme & açılan kapı tuzağı -> devriye dikenli çıkmaz oda (Gunes_3)
///      * Doğu Yol (Yanlış #2): Yana iten dar bant + kaybolan taş -> çıkmaz oda (Gunes_5)
///      * Batı Yol (TEK DOĞRU YOL #1): Sarkaç balta (Y=7.7, 140°), kaybolan taş, gizli düğme & açılan kapı -> Rampa -> Aşama 2!
///  - AŞAMA 2 (Checkpoint 2 - Üst 3 Özdeş Gölge Kapısı):
///      * Batı Yol (Yanlış #3): Döner boru silindir -> çıkmaz gözetleme odası (Gunes_7)
///      * Doğu Yol (Yanlış #4): Zamanlı diken koridoru -> çıkmaz oda (Gunes_8)
///      * Kuzey Yol (TEK DOĞRU YOL #2): Çift devriye dikenli karanlık geçit -> kaybolan zikzak -> delikli süpürücü arena -> Checkpoint 3!
///  - FİNAL GEÇİDİ: Çift bıçaklı testere -> sarkaç balta -> trambolin -> Zafer Zirvesi (Level 12 Newroz Finaline geçiş).
/// </summary>
[InitializeOnLoad]
public static class Level11Builder
{
    private const string PendingBuildMarker = "Assets/Environment/Generated/.pending_build_level11";

    static Level11Builder()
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
                "Level 11 (Karanlık Labirent) Hazır",
                "Level 11 (Karanlık Gölge Labirenti) sahnesi ve Biyom 11 prefabları üretilecek.\nAçık sahnedeki değişiklikler önce kaydedilsin mi?",
                "Kaydet ve Level 11'i Üret",
                "İptal (Daha Sonra Menüden Üret)");
            if (!ok) return;
            EditorSceneManager.SaveScene(active);
        }

        UpdatePreviousGoalToLevel11Safely();
        BuildLevel11Scene();
    }

    static void UpdatePreviousGoalToLevel11Safely()
    {
        const string path = "Assets/Scenes/Level10.unity";
        if (!File.Exists(path)) return;

        Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        if (!s.IsValid()) return;

        bool changed = false;
        foreach (var root in s.GetRootGameObjects())
            foreach (var goal in root.GetComponentsInChildren<LevelGoal>(true))
                if (goal != null && goal.nextSceneName != "Level11")
                {
                    goal.nextSceneName = "Level11";
                    EditorUtility.SetDirty(goal);
                    changed = true;
                }

        if (changed) EditorSceneManager.SaveScene(s);
    }

    [MenuItem("Tools/Parkur/Level 11 Sahnesini Olustur (Karanlik Labirent)")]
    public static void BuildLevel11Scene()
    {
        var ctx = KayKitLevelKit.CreateSceneContext(
            "Assets/Scenes/Level11.unity",
            "LEVEL 11 - KARANLIK LABİRENT",
            new Vector3(0f, 1.05f, -1.5f),
            Quaternion.identity,
            -14f,
            new Vector3(-14f, -18f, 70f),
            new Vector3(380f, 8f, 380f));

        Stage1_HubAndEntrance(ctx.LevelRoot, ctx.BeaconMat);
        Stage1_PathB_CenterDecoySwitch(ctx.LevelRoot);
        Stage1_PathC_EastFalseDrift(ctx.LevelRoot);
        Stage1_PathA_WestTrueRoute(ctx.LevelRoot, ctx.BeaconMat);
        Stage2_UpperHubAndFalseBranches(ctx.LevelRoot);
        Stage2_PathN_TrueShadowGauntletAndSummit(ctx.LevelRoot, ctx.BeaconMat);

        KayKitLevelKit.SaveSceneAndRegisterBuild(ctx);
        Debug.Log("[Level11Builder] Level 11 (Karanlık Gölge Labirenti — Çift 3 Yollu) oluşturuldu!");
    }

    static Transform Sec(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static void PlaceMazeWall(Transform parent, string name, Vector3 floorCenterPos, float yawDeg, float lengthScale = 1.0f, string prefab = "neutral/barrier_4x1x4")
    {
        KayKitLevelKit.PlaceProp(prefab, name, floorCenterPos, Quaternion.Euler(0f, yawDeg, 0f),
            new Vector3(lengthScale, 1.0f, 0.9f), parent, addCollider: true);
    }

    static void AddMoodLight(Transform parent, string name, Vector3 pos, Color color, float range = 13f, float intensity = 2.6f)
    {
        var go = new GameObject(name, typeof(Light));
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var l = go.GetComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.range = range;
        l.intensity = intensity;
    }

    // =========================================================================
    // AŞAMA 1: Karanlık Giriş & İlk 3 Özdeş Kapılı Meydan (Checkpoint 1)
    // =========================================================================
    static void Stage1_HubAndEntrance(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Stage1_HubAndEntrance");

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "StartIsland", new Vector3(0f, -1.0f, 0f), Vector3.one, s);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "WelcomeArch", new Vector3(0f, 1.0f, 2.4f), Quaternion.identity, Vector3.one, s);
        AddMoodLight(s, "StartShadowLight", new Vector3(0f, 4.2f, 0f), new Color(0.75f, 0.82f, 1.0f), 14f, 2.4f);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "EntryCorridor_1A", new Vector3(0f, 0.0f, 9.0f), new Vector3(1.0f, 1.0f, 1.6f), s);
        PlaceMazeWall(s, "EntryWall_L1", new Vector3(-2.7f, 1.0f, 6.6f), 90f, 1.15f);
        PlaceMazeWall(s, "EntryWall_L2", new Vector3(-2.7f, 1.0f, 11.4f), 90f, 1.15f);
        PlaceMazeWall(s, "EntryWall_R1", new Vector3(2.7f, 1.0f, 6.6f), 90f, 1.15f);
        PlaceMazeWall(s, "EntryWall_R2", new Vector3(2.7f, 1.0f, 11.4f), 90f, 1.15f);
        KayKitLevelKit.PlaceCollectible("Gunes_1", new Vector3(0f, 2.6f, 9.0f), s);
        AddMoodLight(s, "EntryGlow", new Vector3(0f, 4.2f, 9.0f), new Color(1.0f, 0.72f, 0.38f), 12f, 2.3f);

        // İlk 3 Yollu Karanlık Meydan (13.2m x 12.0m) + Checkpoint 1
        KayKitLevelKit.PlacePlatform("yellow/platform_6x6x1_yellow", "Checkpoint1_Island", new Vector3(0f, 0.0f, 22.0f), new Vector3(2.2f, 1.0f, 2.0f), s);
        KayKitLevelKit.PlaceCheckpoint(1, new Vector3(0f, 1.0f, 20.0f), Quaternion.identity, beacon, s, new Vector3(3.4f, 0f, -3.4f));
        AddMoodLight(s, "Hub1_Light", new Vector3(0f, 5.2f, 22.0f), new Color(0.65f, 0.78f, 1.0f), 18f, 2.8f);

        // 3 ÖZDEŞ KARANLIK KAPI (Yön tabelası yok!)
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "Hub1_Gate_West", new Vector3(-6.1f, 1.0f, 22.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, s);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "Hub1_Gate_Center", new Vector3(0.0f, 1.0f, 27.5f), Quaternion.identity, Vector3.one, s);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "Hub1_Gate_East", new Vector3(6.1f, 1.0f, 22.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, s);

        KayKitLevelKit.PlaceProp("neutral/pillar_2x2x4", "Hub1_Pillar_NW", new Vector3(-5.6f, 1.0f, 26.8f), Quaternion.identity, Vector3.one, s, addCollider: true);
        KayKitLevelKit.PlaceProp("neutral/pillar_2x2x4", "Hub1_Pillar_NE", new Vector3(5.6f, 1.0f, 26.8f), Quaternion.identity, Vector3.one, s, addCollider: true);
        KayKitLevelKit.PlaceProp("neutral/pillar_2x2x4", "Hub1_Pillar_SW", new Vector3(-5.6f, 1.0f, 17.2f), Quaternion.identity, Vector3.one, s, addCollider: true);
        KayKitLevelKit.PlaceProp("neutral/pillar_2x2x4", "Hub1_Pillar_SE", new Vector3(5.6f, 1.0f, 17.2f), Quaternion.identity, Vector3.one, s, addCollider: true);
    }

    // =========================================================================
    // AŞAMA 1 — YOL B (ORTA): YANLIŞ YOL #1 (Sahte Düğme & Kapılı Tuzak Çıkmaz!)
    // =========================================================================
    static void Stage1_PathB_CenterDecoySwitch(Transform parent)
    {
        var s = Sec(parent, "Stage1_PathB_CenterDecoySwitch");

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "CenterHall_B1", new Vector3(0f, 0.0f, 35.4f), new Vector3(1.0f, 1.0f, 1.8f), s);
        PlaceMazeWall(s, "CenterWall_L1", new Vector3(-2.7f, 1.0f, 32.8f), 90f, 1.25f);
        PlaceMazeWall(s, "CenterWall_L2", new Vector3(-2.7f, 1.0f, 37.8f), 90f, 1.25f);
        PlaceMazeWall(s, "CenterWall_R1", new Vector3(2.7f, 1.0f, 32.8f), 90f, 1.25f);
        PlaceMazeWall(s, "CenterWall_R2", new Vector3(2.7f, 1.0f, 37.8f), 90f, 1.25f);
        KayKitLevelKit.PlaceCollectible("Gunes_2", new Vector3(0f, 2.6f, 35.4f), s);
        AddMoodLight(s, "CenterLight_B1", new Vector3(0f, 4.2f, 35.4f), new Color(1.0f, 0.60f, 0.28f), 12f, 2.2f);

        // Sahte Düğme Odası (oyuncuyu gerçek yol sandırır!)
        KayKitLevelKit.PlacePlatform("yellow/platform_6x6x1_yellow", "CenterVault_B2", new Vector3(0f, 0.2f, 46.0f), Vector3.one, s);
        PlaceMazeWall(s, "CenterVaultWall_W", new Vector3(-2.7f, 1.2f, 46.0f), 90f, 1.4f);

        KayKitLevelKit.PlacePlatform("green/platform_4x4x1_green", "DecoyButtonAlcove_B2", new Vector3(6.6f, 0.4f, 46.0f), Vector3.one, s);
        var decoyGate = KayKitLevelKit.PlaceActivatedBridge("red/barrier_4x1x4_red", "DecoyGate_B2",
            new Vector3(0f, 1.2f, 48.6f), new Vector3(0f, -4.6f, 0f), 5.0f, s, Quaternion.identity, new Vector3(1.45f, 1.0f, 0.9f));
        KayKitLevelKit.PlacePressureButton("DecoyButton_B2", new Vector3(6.6f, 1.4f, 46.0f), new List<ActivatedBridge> { decoyGate }, s);

        // Kapının arkasındaki ÇIKMAZ ODA (devriye diken küpü + bonus Güneş)
        KayKitLevelKit.PlacePlatform("red/platform_6x6x1_red", "CenterDeadEnd_B3", new Vector3(0f, 0.4f, 54.0f), Vector3.one, s);
        PlaceMazeWall(s, "CenterDead_N", new Vector3(0f, 1.4f, 56.7f), 0f, 1.45f, "red/barrier_4x1x4_red");
        PlaceMazeWall(s, "CenterDead_W", new Vector3(-2.7f, 1.4f, 54.0f), 90f, 1.45f);
        PlaceMazeWall(s, "CenterDead_E", new Vector3(2.7f, 1.4f, 54.0f), 90f, 1.45f);
        KayKitLevelKit.PlacePatrollingSpikeBlock("PatrolSpike_B3", new Vector3(-1.8f, 1.4f, 53.2f), new Vector3(3.6f, 0f, 0f), s, patrolSpeed: 2.8f, spinSpeedDeg: 65f, scale: 0.62f);
        KayKitLevelKit.PlaceCollectible("Gunes_3", new Vector3(0f, 3.2f, 54.6f), s);
        AddMoodLight(s, "CenterDeadLight", new Vector3(0f, 4.4f, 54.0f), new Color(1.0f, 0.25f, 0.25f), 11f, 2.4f);
    }

    // =========================================================================
    // AŞAMA 1 — YOL C (DOĞU): YANLIŞ YOL #2 (Level 10'un doğru yönünü taklit eden tuzak!)
    // =========================================================================
    static void Stage1_PathC_EastFalseDrift(Transform parent)
    {
        var s = Sec(parent, "Stage1_PathC_EastFalseDrift");

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "EastHall_C1", new Vector3(13.6f, 0.0f, 22.0f), new Vector3(1.8f, 1.0f, 1.0f), s);
        PlaceMazeWall(s, "EastWall_N1", new Vector3(11.2f, 1.0f, 24.7f), 0f, 1.25f);
        PlaceMazeWall(s, "EastWall_N2", new Vector3(16.2f, 1.0f, 24.7f), 0f, 1.25f);
        PlaceMazeWall(s, "EastWall_S1", new Vector3(11.2f, 1.0f, 19.3f), 0f, 1.25f);
        PlaceMazeWall(s, "EastWall_S2", new Vector3(16.2f, 1.0f, 19.3f), 0f, 1.25f);
        KayKitLevelKit.PlaceCollectible("Gunes_4", new Vector3(13.6f, 2.6f, 22.0f), s);
        AddMoodLight(s, "EastLight_C1", new Vector3(13.6f, 4.2f, 22.0f), new Color(0.55f, 0.80f, 1.0f), 12f, 2.2f);

        // Yana iten dar bant
        KayKitLevelKit.PlaceConveyorBelt("yellow/conveyor_2x8x1_yellow", "EastDrift_C2",
            new Vector3(25.0f, 0.2f, 22.0f), Quaternion.Euler(0f, 90f, 0f), 2.1f, s, null, Vector3.right);

        KayKitLevelKit.PlacePlatform("yellow/platform_6x6x1_yellow", "EastCorner_C3", new Vector3(33.8f, 0.4f, 22.0f), Vector3.one, s);
        PlaceMazeWall(s, "EastCornerWall_E", new Vector3(36.5f, 1.4f, 22.0f), 90f, 1.4f);
        PlaceMazeWall(s, "EastCornerWall_S", new Vector3(33.8f, 1.4f, 19.3f), 0f, 1.4f);

        KayKitLevelKit.PlaceBlinkingPlatform("blue/platform_4x4x1_blue", "EastBlink_C4", new Vector3(33.8f, 0.6f, 29.0f), s, 1.9f, 0.6f, 0.9f, 0.3f);

        // ÇIKMAZ ODA (3 tarafı kapalı + bonus Güneş)
        KayKitLevelKit.PlacePlatform("red/platform_6x6x1_red", "EastDeadEnd_C5", new Vector3(33.8f, 0.8f, 36.2f), Vector3.one, s);
        PlaceMazeWall(s, "EastDead_N", new Vector3(33.8f, 1.8f, 38.9f), 0f, 1.45f, "red/barrier_4x1x4_red");
        PlaceMazeWall(s, "EastDead_W", new Vector3(31.1f, 1.8f, 36.2f), 90f, 1.45f);
        PlaceMazeWall(s, "EastDead_E", new Vector3(36.5f, 1.8f, 36.2f), 90f, 1.45f);
        KayKitLevelKit.PlaceCollectible("Gunes_5", new Vector3(33.8f, 3.4f, 36.6f), s);
        AddMoodLight(s, "EastDeadLight", new Vector3(33.8f, 4.6f, 36.2f), new Color(1.0f, 0.25f, 0.25f), 11f, 2.4f);
    }

    // =========================================================================
    // AŞAMA 1 — YOL A (BATI -X -> +Z): TEK DOĞRU YOL #1 -> Üst 3 Yollu Meydan (CP2)
    // =========================================================================
    static void Stage1_PathA_WestTrueRoute(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Stage1_PathA_WestTrueRoute");

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "WestHall_A1", new Vector3(-13.6f, 0.0f, 22.0f), new Vector3(1.8f, 1.0f, 1.0f), s);
        PlaceMazeWall(s, "WestWall_N1", new Vector3(-11.2f, 1.0f, 24.7f), 0f, 1.25f);
        PlaceMazeWall(s, "WestWall_N2", new Vector3(-16.2f, 1.0f, 24.7f), 0f, 1.25f);
        PlaceMazeWall(s, "WestWall_S1", new Vector3(-11.2f, 1.0f, 19.3f), 0f, 1.25f);
        PlaceMazeWall(s, "WestWall_S2", new Vector3(-16.2f, 1.0f, 19.3f), 0f, 1.25f);
        KayKitLevelKit.PlaceCollectible("Gunes_6", new Vector3(-13.6f, 2.6f, 22.0f), s);
        AddMoodLight(s, "WestLight_A1", new Vector3(-13.6f, 4.2f, 22.0f), new Color(1.0f, 0.72f, 0.35f), 12f, 2.2f);

        // Sarkaç Balta Köprüsü (Y=7.7, 140°)
        KayKitLevelKit.PlacePlatform("neutral/floor_wood_2x6", "HammerBridge_A2", new Vector3(-24.2f, 0.5f, 22.0f), Vector3.one, s);
        KayKitLevelKit.PlaceSwingingHammer("SwingingHammer_A2", new Vector3(-24.2f, 1.0f, 22.0f), s, speedRad: 1.35f, swingAngleDeg: 140f);

        // Kuzeye dönüş köşesi
        KayKitLevelKit.PlacePlatform("yellow/platform_6x6x1_yellow", "WestCorner_A3", new Vector3(-32.4f, 0.2f, 22.0f), Vector3.one, s);
        PlaceMazeWall(s, "WestCornerWall_W", new Vector3(-35.1f, 1.2f, 22.0f), 90f, 1.4f);
        PlaceMazeWall(s, "WestCornerWall_S", new Vector3(-32.4f, 1.2f, 19.3f), 0f, 1.4f);

        KayKitLevelKit.PlaceBlinkingPlatform("blue/platform_4x4x1_blue", "WestBlink_A4", new Vector3(-32.4f, 0.4f, 29.0f), s, 1.9f, 0.6f, 0.9f, 0.2f);

        // Gizli Kapı Odası: Düğmeye basınca kırmızı duvar iner ve köprü yükselir!
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "WestMazeRoom_A5", new Vector3(-32.4f, 0.6f, 36.2f), Vector3.one, s);
        PlaceMazeWall(s, "WestRoomWall_E", new Vector3(-29.7f, 1.6f, 36.2f), 90f, 1.4f);

        KayKitLevelKit.PlacePlatform("green/platform_4x4x1_green", "Stage1ButtonAlcove", new Vector3(-39.2f, 0.8f, 36.2f), Vector3.one, s);
        var secretGate = KayKitLevelKit.PlaceActivatedBridge("red/barrier_4x1x4_red", "Stage1SecretGate_11",
            new Vector3(-32.4f, 1.6f, 38.8f), new Vector3(0f, -4.6f, 0f), 5.0f, s, Quaternion.identity, new Vector3(1.45f, 1.0f, 0.9f));
        var secretBridge = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "Stage1Bridge_A6",
            new Vector3(-32.4f, -4.4f, 43.4f), new Vector3(0f, 5.2f, 0f), 6.2f, s);
        KayKitLevelKit.PlacePressureButton("Stage1GateButton_11", new Vector3(-39.2f, 1.8f, 36.2f),
            new List<ActivatedBridge> { secretGate, secretBridge }, s);

        // Aşama 2'ye çıkan karanlık rampa
        KayKitLevelKit.PlaceSlope("yellow/platform_slope_4x6x4_yellow", "Stage1Ramp_A7",
            new Vector3(-32.4f, 0.8f, 50.4f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, s);

        // AŞAMA 2 — ÜST 3 YOLLU GÖLGE MEYDANI (Checkpoint 2)
        KayKitLevelKit.PlacePlatform("yellow/platform_6x6x1_yellow", "Checkpoint2_Island", new Vector3(-32.4f, 3.8f, 61.6f), new Vector3(2.2f, 1.0f, 2.0f), s);
        KayKitLevelKit.PlaceCheckpoint(2, new Vector3(-32.4f, 4.8f, 59.6f), Quaternion.identity, beacon, s, new Vector3(3.4f, 0f, -3.4f));
        AddMoodLight(s, "Hub2_Light", new Vector3(-32.4f, 9.2f, 61.6f), new Color(0.60f, 0.78f, 1.0f), 18f, 2.8f);

        // 3 ÖZDEŞ ÜST GÖLGE KAPISI (Batı / Kuzey / Doğu — yine tabela yok!)
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "Hub2_Gate_West", new Vector3(-38.5f, 4.8f, 61.6f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, s);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "Hub2_Gate_North", new Vector3(-32.4f, 4.8f, 67.1f), Quaternion.identity, Vector3.one, s);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "Hub2_Gate_East", new Vector3(-26.3f, 4.8f, 61.6f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, s);
    }

    // =========================================================================
    // AŞAMA 2 — YANLIŞ YOLLAR #3 (BATI) ve #4 (DOĞU)
    // =========================================================================
    static void Stage2_UpperHubAndFalseBranches(Transform parent)
    {
        var s = Sec(parent, "Stage2_UpperFalseBranches");

        // Üst Batı (Yanlış #3): Döner boru silindir -> çıkmaz oda + bonus Güneş
        KayKitLevelKit.PlaceRollingCylinder("UpperWestRoller_W1", new Vector3(-45.0f, 4.8f, 61.6f), 4, 1.15f, 145f, s, alongZ: false, pushMultiplier: 0.55f);
        KayKitLevelKit.PlacePlatform("red/platform_6x6x1_red", "UpperWestDeadEnd", new Vector3(-54.2f, 4.4f, 61.6f), Vector3.one, s);
        PlaceMazeWall(s, "UpperWestDead_W", new Vector3(-56.9f, 5.4f, 61.6f), 90f, 1.45f, "red/barrier_4x1x4_red");
        PlaceMazeWall(s, "UpperWestDead_N", new Vector3(-54.2f, 5.4f, 64.3f), 0f, 1.45f);
        PlaceMazeWall(s, "UpperWestDead_S", new Vector3(-54.2f, 5.4f, 58.9f), 0f, 1.45f);
        KayKitLevelKit.PlaceCollectible("Gunes_7", new Vector3(-54.2f, 7.0f, 61.6f), s);
        AddMoodLight(s, "UpperWestDeadLight", new Vector3(-54.2f, 8.2f, 61.6f), new Color(1.0f, 0.25f, 0.25f), 11f, 2.4f);

        // Üst Doğu (Yanlış #4): Zamanlı diken koridoru -> çıkmaz oda + bonus Güneş
        KayKitLevelKit.PlaceTimedSpikeTrap("UpperEastSpikes_E1", new Vector3(-21.6f, 4.0f, 61.6f), 0.25f, s);
        PlaceMazeWall(s, "UpperEastWall_N", new Vector3(-21.6f, 5.0f, 63.9f), 0f, 1.0f);
        PlaceMazeWall(s, "UpperEastWall_S", new Vector3(-21.6f, 5.0f, 59.3f), 0f, 1.0f);

        KayKitLevelKit.PlacePlatform("red/platform_6x6x1_red", "UpperEastDeadEnd", new Vector3(-14.2f, 4.2f, 61.6f), Vector3.one, s);
        PlaceMazeWall(s, "UpperEastDead_E", new Vector3(-11.5f, 5.2f, 61.6f), 90f, 1.45f, "red/barrier_4x1x4_red");
        PlaceMazeWall(s, "UpperEastDead_N", new Vector3(-14.2f, 5.2f, 64.3f), 0f, 1.45f);
        PlaceMazeWall(s, "UpperEastDead_S", new Vector3(-14.2f, 5.2f, 58.9f), 0f, 1.45f);
        KayKitLevelKit.PlaceCollectible("Gunes_8", new Vector3(-14.2f, 6.8f, 61.6f), s);
        AddMoodLight(s, "UpperEastDeadLight", new Vector3(-14.2f, 8.0f, 61.6f), new Color(1.0f, 0.25f, 0.25f), 11f, 2.4f);
    }

    // =========================================================================
    // AŞAMA 2 — YOL N (KUZEY +Z): TEK DOĞRU YOL #2 & FİNAL GÖLGE GEÇİDİ -> Zirve!
    // =========================================================================
    static void Stage2_PathN_TrueShadowGauntletAndSummit(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Stage2_PathN_TrueShadowGauntletAndSummit");

        // Çift zıt devriye diken küplü karanlık koridor
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "ShadowHall_N1", new Vector3(-32.4f, 4.0f, 75.2f), new Vector3(1.25f, 1.0f, 1.8f), s);
        PlaceMazeWall(s, "ShadowHall_L1", new Vector3(-35.8f, 5.0f, 72.6f), 90f, 1.25f);
        PlaceMazeWall(s, "ShadowHall_L2", new Vector3(-35.8f, 5.0f, 77.8f), 90f, 1.25f);
        PlaceMazeWall(s, "ShadowHall_R1", new Vector3(-29.0f, 5.0f, 72.6f), 90f, 1.25f);
        PlaceMazeWall(s, "ShadowHall_R2", new Vector3(-29.0f, 5.0f, 77.8f), 90f, 1.25f);
        KayKitLevelKit.PlacePatrollingSpikeBlock("PatrolSpike_N1A", new Vector3(-34.8f, 5.0f, 73.2f), new Vector3(4.8f, 0f, 0f), s, patrolSpeed: 3.4f, spinSpeedDeg: 70f, scale: 0.64f);
        KayKitLevelKit.PlacePatrollingSpikeBlock("PatrolSpike_N1B", new Vector3(-30.0f, 5.0f, 77.2f), new Vector3(-4.8f, 0f, 0f), s, patrolSpeed: 3.4f, spinSpeedDeg: -70f, scale: 0.64f);
        KayKitLevelKit.PlaceCollectible("Gunes_9", new Vector3(-32.4f, 7.2f, 75.2f), s);
        AddMoodLight(s, "ShadowHallLight", new Vector3(-32.4f, 8.6f, 75.2f), new Color(1.0f, 0.42f, 0.28f), 15f, 2.8f);

        // Karanlık kaybolan zikzak
        KayKitLevelKit.PlaceBlinkingPlatform("yellow/platform_4x4x1_yellow", "ShadowBlink_N2A", new Vector3(-34.6f, 4.4f, 84.8f), s, 1.75f, 0.55f, 1.0f, 0.2f);
        KayKitLevelKit.PlaceBlinkingPlatform("blue/platform_4x4x1_blue", "ShadowBlink_N2B", new Vector3(-30.2f, 4.8f, 91.0f), s, 1.75f, 0.55f, 1.0f, 1.5f);

        // Delikli 4 kollu süpürücü arenası
        KayKitLevelKit.PlaceHolePlatform("blue/platform_hole_6x6x1_blue", "ShadowSweeperArena_N3",
            new Vector3(-32.4f, 5.2f, 99.2f), new Vector3(1.35f, 1f, 1.35f), s);
        KayKitLevelKit.PlaceHighSweeper("red/swiper_quad_red", "ShadowSweeper_N3",
            new Vector3(-32.4f, 6.2f, 99.2f), new Vector3(1.35f, 1.4f, 1.35f), 48f, isQuad: true, s);
        KayKitLevelKit.PlaceCollectible("Gunes_10", new Vector3(-32.4f, 8.2f, 102.4f), s);
        AddMoodLight(s, "SweeperShadowLight", new Vector3(-32.4f, 9.8f, 99.2f), new Color(0.55f, 0.78f, 1.0f), 16f, 2.8f);

        // Checkpoint 3
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint3_Island", new Vector3(-32.4f, 5.6f, 108.4f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(3, new Vector3(-32.4f, 6.6f, 108.4f), Quaternion.identity, beacon, s, new Vector3(2.0f, 0f, -2.0f));

        // Final Gölge Geçidi: Çift Testere -> Sarkaç Balta (Y=7.7, 140°) -> Trambolin -> Zafer Zirvesi!
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "FinalSawArena_3A", new Vector3(-32.4f, 6.0f, 117.6f), new Vector3(1.35f, 1f, 1.35f), s);
        KayKitLevelKit.PlaceDoubleSlidingSawTrap("DoubleSaw_3A", new Vector3(-32.4f, 7.15f, 114.8f), new Vector3(0f, 0f, 5.6f), Quaternion.identity, s, 3.9f);
        AddMoodLight(s, "FinalSawLight", new Vector3(-32.4f, 10.2f, 117.6f), new Color(1.0f, 0.35f, 0.30f), 15f, 2.8f);

        KayKitLevelKit.PlacePlatform("neutral/floor_wood_2x6", "FinalHammerBridge_3B", new Vector3(-32.4f, 6.7f, 126.8f), Vector3.one, s, Quaternion.Euler(0f, 90f, 0f));
        KayKitLevelKit.PlaceSwingingHammer("FinalHammer_3B", new Vector3(-32.4f, 7.2f, 126.8f), s, speedRad: 1.40f, swingAngleDeg: 140f, phaseOffset: 0f, gantryYawDeg: 90f);

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "FinalTrampolineBase_3C", new Vector3(-32.4f, 6.4f, 134.0f), Vector3.one, s);
        KayKitLevelKit.PlaceSpringPad("FinalSpringPad_3C", new Vector3(-32.4f, 6.65f, 134.0f), 10.2f, s);

        // Zafer Zirvesi Arenası (Level 12 Büyük Newroz Finaline geçiş!)
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "VictorySummitArena", new Vector3(-32.4f, 12.2f, 143.4f), new Vector3(1.7f, 1f, 1.7f), s);
        AddMoodLight(s, "SummitShadowLight", new Vector3(-32.4f, 17.5f, 143.4f), new Color(0.85f, 0.90f, 1.0f), 18f, 3.0f);
        KayKitLevelKit.PlaceVictoryZone(new Vector3(-32.4f, 14.2f, 143.4f), Quaternion.identity, "Level12", s);
    }
}
