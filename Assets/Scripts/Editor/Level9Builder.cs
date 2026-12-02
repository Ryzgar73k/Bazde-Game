using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 9 (Ay Kraterleri ve Karanlık Uzay Geçidi):
/// Level 7 ve 8'den belirgin şekilde daha zor, hafif karanlık ay temalı ve bu levele özel
/// DÜŞÜK AY YERÇEKİMİ (gravity = -11.5, jumpHeight = 3.25) ile tasarlanmış yüksek sıçrayışlı parkur.
/// Gökyüzü (Skybox) kullanıcının özelleştirmesi için hafif karanlık temel ile bırakılır ve
/// çevre yenilendiğinde kullanıcının atadığı özel Skybox korunur.
/// Rota: +Z -> -X (batı) -> +Z (kuzey) -> +X (doğu) -> +Z (kuzey ay zirvesi).
/// </summary>
[InitializeOnLoad]
public static class Level9Builder
{
    private const string PendingBuildMarker = "Assets/Environment/Generated/.pending_build_level9";

    static Level9Builder()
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
                "Level 9 (Ay Teması) Hazır",
                "Level 9 sahnesi (Ay Yerçekimi + Biyom 9) üretilecek.\nAçık sahnedeki değişiklikler önce kaydedilsin mi?",
                "Kaydet ve Level 9'u Üret",
                "İptal (Daha Sonra Menüden Üret)");
            if (!ok) return;
            EditorSceneManager.SaveScene(active);
        }

        UpdatePreviousGoalToLevel9Safely();
        BuildLevel9Scene();
    }

    /// <summary>Level 8'deki manuel düzenlemelere dokunmadan yalnızca bitiş hedefini Level9 yapar.</summary>
    static void UpdatePreviousGoalToLevel9Safely()
    {
        const string path = "Assets/Scenes/Level8.unity";
        if (!File.Exists(path)) return;

        Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        if (!s.IsValid()) return;

        bool changed = false;
        foreach (var root in s.GetRootGameObjects())
            foreach (var goal in root.GetComponentsInChildren<LevelGoal>(true))
                if (goal != null && goal.nextSceneName != "Level9")
                {
                    goal.nextSceneName = "Level9";
                    EditorUtility.SetDirty(goal);
                    changed = true;
                }

        if (changed) EditorSceneManager.SaveScene(s);
    }

    [MenuItem("Tools/Parkur/Level 9 Sahnesini Olustur (Ay Temasi)")]
    public static void BuildLevel9Scene()
    {
        var ctx = KayKitLevelKit.CreateSceneContext(
            "Assets/Scenes/Level9.unity",
            "LEVEL 9 - MOON",
            new Vector3(0f, 1.05f, -1.5f),
            Quaternion.identity,
            -14f,
            new Vector3(-16f, -18f, 91f),
            new Vector3(360f, 8f, 380f));

        ApplyLunarGravityToPlayer(ctx.Player);

        Section1_LunarLeapStaircaseAndDualSpikes(ctx.LevelRoot, ctx.BeaconMat);
        Section2_WestHoleSweeperSpikesAndFastDrift(ctx.LevelRoot, ctx.BeaconMat);
        Section3_LunarTrampolineSwitchAndFastWheel(ctx.LevelRoot, ctx.BeaconMat);
        Section4_EastTwinAxesConveyorSpikeAndMover(ctx.LevelRoot, ctx.BeaconMat);
        Section5_LunarRollerBlinkClimbAndFinalArena(ctx.LevelRoot);

        KayKitLevelKit.SaveSceneAndRegisterBuild(ctx);
        Debug.Log("[Level9Builder] Level 9 (Ay Kraterleri - Özel Ay Yerçekimi) oluşturuldu!");
    }

    /// <summary>
    /// Level 9'a özel Ay Yerçekimi: Daha uzun havada kalış (~1.46 sn), ~3.25m yüksek zıplama,
    /// ~6.5m yatay menzil ve havada hassas kontrol.
    /// </summary>
    static void ApplyLunarGravityToPlayer(GameObject player)
    {
        if (player == null) return;
        var pc = player.GetComponent<PlayerController>();
        if (pc == null) return;

        pc.gravity = -11.5f;
        pc.jumpHeight = 3.25f;
        pc.fallGravityMultiplier = 1.12f;
        pc.lowJumpGravityMultiplier = 1.85f;
        pc.airControl = 0.90f;
        pc.airReleaseDrag = 5.5f;
        pc.configVersion = PlayerController.LatestConfigVersion;
        EditorUtility.SetDirty(pc);
    }

    static Transform Sec(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static void AddLunarGuideLight(Transform parent, string name, Vector3 pos, Color color, float range = 12f, float intensity = 2.6f)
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

    // BÖLÜM 1 (+Z): Ay yerçekimine göre geniş ve yükselen sıçrayışlar -> çift zıt devriye diken küpü -> Checkpoint 1
    static void Section1_LunarLeapStaircaseAndDualSpikes(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Section1_LunarLeapStaircaseAndDualSpikes");

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "StartIsland", new Vector3(0f, -1.0f, 0f), Vector3.one, s);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "WelcomeArch", new Vector3(0f, 1.0f, 2.4f), Quaternion.identity, Vector3.one, s);
        AddLunarGuideLight(s, "StartMoonLight", new Vector3(0f, 4.2f, 0f), new Color(0.68f, 0.82f, 1.0f), 14f, 2.4f);

        // Uzun ve yükselen Ay sıçrayışları (~4.4-4.6m boşluk, +1.0..+1.8m yükselme)
        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "LunarStep_1A", new Vector3(0f, 1.0f, 9.6f), Vector3.one, s);
        KayKitLevelKit.PlacePlatform("blue/platform_4x4x1_blue", "LunarStep_1B", new Vector3(2.6f, 2.8f, 18.0f), Vector3.one, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_1", new Vector3(2.6f, 6.2f, 18.0f), s);

        KayKitLevelKit.PlaceBlinkingPlatform("yellow/platform_4x4x1_yellow", "LunarBlink_1C",
            new Vector3(-2.2f, 4.4f, 26.2f), s, 1.75f, 0.55f, 1.0f, 0.2f);

        // Çift zıt devriye diken küplü arena
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "DualSpikeArena_1D", new Vector3(0f, 5.2f, 36.2f), new Vector3(1.25f, 1f, 1.25f), s);
        KayKitLevelKit.PlacePatrollingSpikeBlock("PatrolSpike_1D_A", new Vector3(-2.6f, 6.2f, 34.4f), new Vector3(5.2f, 0f, 0f), s, patrolSpeed: 3.6f, spinSpeedDeg: 70f, scale: 0.66f);
        KayKitLevelKit.PlacePatrollingSpikeBlock("PatrolSpike_1D_B", new Vector3(2.6f, 6.2f, 38.0f), new Vector3(-5.2f, 0f, 0f), s, patrolSpeed: 3.6f, spinSpeedDeg: -70f, scale: 0.66f);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_2", new Vector3(0f, 8.8f, 36.2f), s);
        AddLunarGuideLight(s, "ArenaLight_1D", new Vector3(0f, 9.5f, 36.2f), new Color(1.0f, 0.45f, 0.35f), 14f, 2.5f);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint1_Island", new Vector3(0f, 6.2f, 47.4f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(1, new Vector3(0f, 7.2f, 47.4f), Quaternion.Euler(0f, -90f, 0f), beacon, s, new Vector3(2.0f, 0f, 2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnWestSign_1", new Vector3(-2.4f, 7.2f, 49.8f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // BÖLÜM 2 (-X): Delikli hızlı süpürücü -> zamanlı diken -> hızlı yana iten bant -> kaybolan ay adası -> Checkpoint 2
    static void Section2_WestHoleSweeperSpikesAndFastDrift(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Section2_WestHoleSweeperSpikesAndFastDrift");

        KayKitLevelKit.PlaceHolePlatform("blue/platform_hole_6x6x1_blue", "HoleSweeperArena_2A",
            new Vector3(-11.4f, 7.2f, 47.4f), new Vector3(1.35f, 1f, 1.35f), s);
        KayKitLevelKit.PlaceHighSweeper("red/swiper_quad_red", "HighSweeper_2A",
            new Vector3(-11.4f, 8.2f, 47.4f), new Vector3(1.35f, 1.4f, 1.35f), 56f, isQuad: true, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_3", new Vector3(-11.4f, 10.6f, 51.0f), s);
        AddLunarGuideLight(s, "SweeperLight_2A", new Vector3(-11.4f, 11.5f, 47.4f), new Color(0.55f, 0.78f, 1.0f), 15f, 2.6f);

        // Risk/Ödül Elmas #1 (güneye yüksek ay sıçrayışı)
        KayKitLevelKit.PlacePlatform("green/floor_net_4x4x1_green", "LunarNet_2", new Vector3(-11.4f, 8.8f, 37.2f), Vector3.one, s);
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_1", new Vector3(-11.4f, 10.6f, 29.8f), new Vector3(1.3f, 1f, 1.3f), s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_1", new Vector3(-11.4f, 13.4f, 29.8f), s);

        KayKitLevelKit.PlaceTimedSpikeTrap("TimedSpikes_2B", new Vector3(-21.8f, 8.4f, 47.4f), 0.2f, s);

        // Yana iten hızlı dar bant (2.4 m/sn)
        KayKitLevelKit.PlaceConveyorBelt("yellow/conveyor_2x8x1_yellow", "DriftBeam_2C",
            new Vector3(-32.2f, 9.2f, 47.4f), Quaternion.Euler(0f, 90f, 0f), 2.4f, s, null, Vector3.right);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_4", new Vector3(-32.2f, 12.8f, 47.4f), s);

        KayKitLevelKit.PlaceBlinkingPlatform("yellow/platform_4x4x1_yellow", "LunarBlink_2D",
            new Vector3(-42.6f, 10.8f, 49.4f), s, 1.65f, 0.55f, 1.05f, 0.5f);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint2_Island", new Vector3(-52.0f, 11.4f, 47.4f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(2, new Vector3(-52.0f, 12.4f, 47.4f), Quaternion.identity, beacon, s, new Vector3(-2.0f, 0f, -2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnNorthSign_2", new Vector3(-54.4f, 12.4f, 47.4f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // BÖLÜM 3 (+Z): Dev Ay Trambolini (+8.4m sıçrayış) -> düğme-köprü-kapı -> hızlı dönen çark -> Checkpoint 3
    static void Section3_LunarTrampolineSwitchAndFastWheel(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Section3_LunarTrampolineSwitchAndFastWheel");

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "TrampolineBase_3A", new Vector3(-52.0f, 12.2f, 56.6f), Vector3.one, s);
        KayKitLevelKit.PlaceSpringPad("SpringPad_3A", new Vector3(-52.0f, 12.45f, 56.6f), 11.2f, s);

        // Yüksek yörünge meydanı + Düğme + Yükselen Köprüler + Kapı
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "SwitchPlaza_3B", new Vector3(-52.0f, 20.6f, 67.2f), Vector3.one, s);
        KayKitLevelKit.PlacePlatform("green/platform_4x4x1_green", "ButtonAlcove_3B", new Vector3(-61.4f, 22.0f, 67.2f), Vector3.one, s);

        var bridge1 = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "ActivatedBridge_9A",
            new Vector3(-52.0f, 14.0f, 76.6f), new Vector3(0f, 7.6f, 0f), 6.5f, s);
        var bridge2 = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "ActivatedBridge_9B",
            new Vector3(-52.0f, 14.0f, 85.0f), new Vector3(0f, 8.6f, 0f), 6.5f, s);
        var gate = KayKitLevelKit.PlaceActivatedBridge("red/barrier_4x1x2_red", "ActivatedGate_9",
            new Vector3(-52.0f, 21.6f, 69.8f), new Vector3(0f, -3.2f, 0f), 5.0f, s, Quaternion.identity, new Vector3(1.5f, 1f, 1f));

        KayKitLevelKit.PlacePressureButton("BridgeButton_9", new Vector3(-61.4f, 23.0f, 67.2f),
            new List<ActivatedBridge> { bridge1, bridge2, gate }, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_5", new Vector3(-52.0f, 26.2f, 85.0f), s);

        KayKitLevelKit.PlaceSpinningWheelDeck("SpinWheel_3C", new Vector3(-52.0f, 23.4f, 96.4f), 1.15f, 42f, s);
        AddLunarGuideLight(s, "WheelLight_3C", new Vector3(-52.0f, 27.0f, 96.4f), new Color(0.65f, 0.85f, 1.0f), 14f, 2.5f);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint3_Island", new Vector3(-52.0f, 24.0f, 108.8f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(3, new Vector3(-52.0f, 25.0f, 108.8f), Quaternion.Euler(0f, 90f, 0f), beacon, s, new Vector3(-2.0f, 0f, 2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnEastSign_3", new Vector3(-52.0f, 25.0f, 111.2f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // BÖLÜM 4 (+X): Zıt fazlı hızlı çift balta -> ters konveyör + devriye diken -> hızlı hareketli platform -> Checkpoint 4
    static void Section4_EastTwinAxesConveyorSpikeAndMover(Transform parent, Material beacon)
    {
        var s = Sec(parent, "Section4_EastTwinAxesConveyorSpikeAndMover");

        KayKitLevelKit.PlacePlatform("neutral/floor_wood_2x6", "HammerBridge_4A", new Vector3(-41.6f, 25.3f, 108.8f), Vector3.one, s);
        KayKitLevelKit.PlaceSwingingHammer("SwingingHammer_4A", new Vector3(-41.6f, 25.8f, 108.8f), s, speedRad: 1.50f, swingAngleDeg: 120f, phaseOffset: 0f);

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "MidPad_4B", new Vector3(-32.2f, 25.6f, 108.8f), Vector3.one, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_6", new Vector3(-32.2f, 29.2f, 108.8f), s);

        // Risk/Ödül Elmas #2 (kuzeye yüksek kaybolan ay platformu)
        KayKitLevelKit.PlaceBlinkingPlatform("green/platform_4x4x1_green", "Blink_4Side", new Vector3(-32.2f, 27.2f, 117.2f), s, 1.65f, 0.55f, 1.05f, 0.3f);
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_2", new Vector3(-32.2f, 28.8f, 124.6f), new Vector3(1.3f, 1f, 1.3f), s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_2", new Vector3(-32.2f, 31.8f, 124.6f), s);

        KayKitLevelKit.PlacePlatform("neutral/floor_wood_2x6", "HammerBridge_4C", new Vector3(-22.8f, 26.9f, 108.8f), Vector3.one, s);
        KayKitLevelKit.PlaceSwingingHammer("SwingingHammer_4C", new Vector3(-22.8f, 27.4f, 108.8f), s, speedRad: 1.50f, swingAngleDeg: 120f, phaseOffset: Mathf.PI);

        // Ters konveyör + enine devriye diken küpü
        KayKitLevelKit.PlaceConveyorBelt("red/conveyor_4x8x1_red", "ReverseConveyor_4D",
            new Vector3(-11.4f, 27.0f, 108.8f), Quaternion.Euler(0f, 90f, 0f), beltSpeed: -2.7f, s);
        KayKitLevelKit.PlacePatrollingSpikeBlock("PatrolSpike_4D", new Vector3(-11.4f, 28.0f, 107.4f), new Vector3(0f, 0f, 2.8f), s, patrolSpeed: 3.2f, spinSpeedDeg: 75f, scale: 0.62f);
        AddLunarGuideLight(s, "ConveyorLight_4D", new Vector3(-11.4f, 31.2f, 108.8f), new Color(1.0f, 0.5f, 0.35f), 14f, 2.5f);

        KayKitLevelKit.PlaceMovingPlatform("yellow/platform_4x4x1_yellow", "MovingPlatform_4E",
            new Vector3(-1.0f, 27.6f, 108.8f), new Vector3(6.4f, 1.6f, 0f), 3.4f, 0.45f, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_7", new Vector3(2.2f, 31.8f, 108.8f), s);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint4_Island", new Vector3(14.8f, 29.4f, 108.8f), Vector3.one, s);
        KayKitLevelKit.PlaceCheckpoint(4, new Vector3(14.8f, 30.4f, 108.8f), Quaternion.identity, beacon, s, new Vector3(2.0f, 0f, -2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnNorthSign_4", new Vector3(17.2f, 30.4f, 108.8f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // BÖLÜM 5 (+Z): Hızlı döner silindir -> yükselen kaybolan zikzak -> çift testere + devriye diken final arenası -> Ay Zirvesi
    static void Section5_LunarRollerBlinkClimbAndFinalArena(Transform parent)
    {
        var s = Sec(parent, "Section5_LunarRollerBlinkClimbAndFinalArena");

        KayKitLevelKit.PlaceRollingCylinder("LunarRoller_5A", new Vector3(14.8f, 29.8f, 120.0f), 4, 1.15f, 172f, s, alongZ: true, pushMultiplier: 0.60f);

        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "Landing_5B", new Vector3(14.8f, 30.6f, 130.2f), Vector3.one, s);

        // Risk/Ödül Elmas #3 (doğuya yükselen kaybolan ay platformu)
        KayKitLevelKit.PlaceBlinkingPlatform("green/platform_4x4x1_green", "Blink_5Side", new Vector3(23.2f, 32.0f, 130.2f), s, 1.6f, 0.55f, 1.05f, 0.8f);
        KayKitLevelKit.PlacePlatform("green/platform_2x2x1_green", "DiamondPedestal_3", new Vector3(30.6f, 33.4f, 130.2f), new Vector3(1.3f, 1f, 1.3f), s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_3", new Vector3(30.6f, 36.2f, 130.2f), s);

        // Yükselen kaybolan zikzak zinciri (uzun ay sıçrayışları + zamanlama)
        KayKitLevelKit.PlaceBlinkingPlatform("yellow/platform_4x4x1_yellow", "Blink_5C",
            new Vector3(17.6f, 31.8f, 138.6f), s, 1.6f, 0.55f, 1.1f, 0.1f);
        KayKitLevelKit.PlaceBlinkingPlatform("blue/platform_4x4x1_blue", "Blink_5D",
            new Vector3(12.0f, 33.2f, 146.8f), s, 1.6f, 0.55f, 1.1f, 1.3f);
        KayKitLevelKit.PlaceBlinkingPlatform("yellow/platform_4x4x1_yellow", "Blink_5E",
            new Vector3(17.4f, 34.6f, 155.0f), s, 1.55f, 0.55f, 1.15f, 2.4f);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_8", new Vector3(12.0f, 36.8f, 146.8f), s);

        // Final Arenası: Çift bıçaklı testere + dikey eksende çapraz devriye atan diken küpü
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "FinalArena_5F", new Vector3(14.8f, 35.2f, 165.4f), new Vector3(1.4f, 1f, 1.4f), s);
        KayKitLevelKit.PlaceDoubleSlidingSawTrap("DoubleSaw_5F", new Vector3(14.8f, 36.35f, 162.6f), new Vector3(0f, 0f, 5.6f), Quaternion.identity, s, 4.3f);
        KayKitLevelKit.PlacePatrollingSpikeBlock("PatrolSpike_5F", new Vector3(11.8f, 36.2f, 165.4f), new Vector3(6.0f, 0f, 0f), s, patrolSpeed: 3.8f, spinSpeedDeg: -80f, scale: 0.64f);
        AddLunarGuideLight(s, "FinalArenaLight", new Vector3(14.8f, 40.0f, 165.4f), new Color(1.0f, 0.45f, 0.40f), 16f, 2.8f);

        // Ay Zirvesi Zafer Arenası (Level 10 finaline geçiş)
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "VictorySummitArena", new Vector3(14.8f, 34.4f, 179.0f), new Vector3(1.7f, 1f, 1.7f), s);
        AddLunarGuideLight(s, "SummitMoonLight", new Vector3(14.8f, 40.0f, 179.0f), new Color(0.75f, 0.90f, 1.0f), 18f, 3.0f);
        KayKitLevelKit.PlaceVictoryZone(new Vector3(14.8f, 36.4f, 179.0f), Quaternion.identity, "Level10", s);
    }
}
