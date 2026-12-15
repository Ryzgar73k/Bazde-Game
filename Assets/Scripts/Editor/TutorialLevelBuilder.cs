using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Aşamalı, ferah ve sıfır gömülü objeli Tutorial bölümü ("Tutorial"):
/// 1) Geniş Yürüme & Kamera Güvertesi
/// 2) Alçak Engelli Kısa Zıplama Koridoru
/// 3) Geniş Boşluklu Uzun Zıplama Adaları
/// 4) Checkpoint & Güneş Adası
/// 5) Zemine Tam Oturtulmuş Zamanlı Diken & Buton-Köprü
/// 6) Dönüş ve Level 1 Bitiş Kapısı
///
/// Menü: Tools/Parkur/Tutorial Sahnesini Olustur
/// </summary>
public static class TutorialLevelBuilder
{
    private const string ScenePath = "Assets/Scenes/Tutorial.unity";

    [MenuItem("Tools/Parkur/Tutorial Sahnesini Olustur")]
    public static void BuildTutorialScene()
    {
        var ctx = KayKitLevelKit.CreateSceneContext(
            ScenePath,
            "EĞİTİM",
            new Vector3(0f, 1.05f, -2.0f),
            Quaternion.identity,
            -12f,
            new Vector3(0f, -15f, 45f),
            new Vector3(170f, 8f, 190f));

        // ---------------------------------------------------------- 1. Yürüme ve Kamera Alanı (z: -3..12)
        // Not: KayKit platform_6x6x2 pivot'u alttadır (+2m üst), platform_6x6x1 pivot'u alttadır (+1m üst).
        var s1 = new GameObject("Section1_YurumeVeKamera").transform;
        s1.SetParent(ctx.LevelRoot, false);

        // StartIsland topY = -1 + 2 = +1.0 -> StartDeck topY = 0 + 1 = +1.0 (düz kesintisiz yürüyüş alanı)
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "StartIsland", new Vector3(0f, -1f, 0f), Vector3.one, s1);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "WelcomeArch", new Vector3(0f, 1.0f, 2.6f), Quaternion.identity, Vector3.one, s1);
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "WalkAndCameraDeck", new Vector3(0f, 0f, 7.0f), new Vector3(1f, 1f, 1.4f), s1);

        // ---------------------------------------------------------- 2. Kısa Zıplama Koridoru (z: 12..25)
        var s2 = new GameObject("Section2_KisaZiplama").transform;
        s2.SetParent(ctx.LevelRoot, false);

        // HurdleBridge y=0.0 -> topY = 1.0; HurdleBar tam köprü genişliğinde (6m) ki kenardan dolaşılmasın
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "HurdleBridge", new Vector3(0f, 0f, 18.0f), new Vector3(1f, 1f, 2.0f), s2);
        KayKitLevelKit.PlaceHurdleBar("yellow/barrier_4x1x1_yellow", "HurdleBar_1", new Vector3(0f, 1.00f, 16.0f), Quaternion.identity, new Vector3(1.50f, 0.42f, 0.6f), s2);
        KayKitLevelKit.PlaceHurdleBar("yellow/barrier_4x1x1_yellow", "HurdleBar_2", new Vector3(0f, 1.00f, 21.0f), Quaternion.identity, new Vector3(1.50f, 0.42f, 0.6f), s2);

        // ---------------------------------------------------------- 3. Uzun Zıplama Adaları (z: 27..38)
        var s3 = new GameObject("Section3_UzunZiplama").transform;
        s3.SetParent(ctx.LevelRoot, false);

        KayKitLevelKit.PlacePlatform("blue/platform_4x4x1_blue", "StepPad_1A", new Vector3(0f, 0.3f, 28.0f), new Vector3(1.15f, 1f, 1.15f), s3);
        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "StepPad_1B", new Vector3(0f, 0.7f, 34.4f), new Vector3(1.15f, 1f, 1.15f), s3);

        // ---------------------------------------------------------- 4. Checkpoint & Güneş (z: 41..47)
        var s4 = new GameObject("Section4_CheckpointVeGunes").transform;
        s4.SetParent(ctx.LevelRoot, false);

        // Checkpoint1_Island y=1.2 -> topY = 2.2
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint1_Island", new Vector3(0f, 1.2f, 42.5f), Vector3.one, s4);
        KayKitLevelKit.PlaceCheckpoint(1, new Vector3(0f, 2.22f, 42.5f), Quaternion.identity, ctx.BeaconMat, s4, new Vector3(2.25f, 0f, 2.25f));
        KayKitLevelKit.PlaceCollectible("Gunes_1", new Vector3(0f, 3.6f, 42.5f), s4);

        // ---------------------------------------------------------- 5. Zamanlı Diken & Buton-Köprü (z: 48..76)
        var s5 = new GameObject("Section5_DikenVeButonKopru").transform;
        s5.SetParent(ctx.LevelRoot, false);

        // TutorialSpikes kendi 4x4x1m platform bloğuna sahiptir: y=1.50 -> üst yüzeyi 2.50 (ButtonPlaza ile aynı kot!)
        // Altında fazladan 6x6 ada YOKTUR; böylece diken ne havada kalır ne de etrafından dolaşılabilir.
        KayKitLevelKit.PlaceTimedSpikeTrap("TutorialSpikes", new Vector3(0f, 1.50f, 50.5f), 0.8f, s5);

        // ButtonPlaza y=1.50 -> topY = 2.50 | TutorialButton tam yüzeyde y=2.50
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "ButtonPlaza", new Vector3(0f, 1.50f, 58.5f), Vector3.one, s5);

        var bridge1 = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "TutorialBridge_1",
            new Vector3(0f, -4.5f, 65.5f), new Vector3(0f, 6.0f, 0f), 5.0f, s5);
        var bridge2 = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "TutorialBridge_2",
            new Vector3(0f, -4.5f, 71.5f), new Vector3(0f, 6.0f, 0f), 5.0f, s5);
        if (bridge1 != null) { bridge1.holdDuration = 12f; bridge1.lowerSpeed = 5f; }
        if (bridge2 != null) { bridge2.holdDuration = 12f; bridge2.lowerSpeed = 5f; }

        KayKitLevelKit.PlacePressureButton("TutorialButton", new Vector3(2.2f, 2.50f, 58.5f),
            new System.Collections.Generic.List<ActivatedBridge> { bridge1, bridge2 }, s5);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "BridgeLanding", new Vector3(0f, 1.50f, 78.0f), Vector3.one, s5);
        KayKitLevelKit.PlaceCollectible("Gunes_2", new Vector3(0f, 3.1f, 78.0f), s5);

        // ---------------------------------------------------------- 6. Düz Bitiş Adası (ani kamera dönüşü yok!)
        var s6 = new GameObject("Section6_Bitis").transform;
        s6.SetParent(ctx.LevelRoot, false);

        // BridgeLanding (z=75..81, topY=2.50) devamında dümdüz +Z ekseninde bitiş adası (z=81..87.6, topY=2.50)
        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "FinishIsland", new Vector3(0f, 0.5f, 84.3f), new Vector3(1.1f, 1f, 1.1f), s6);
        KayKitLevelKit.PlaceVictoryZone(new Vector3(0f, 2.50f, 86.2f), Quaternion.identity, "Level1", s6);

        // Aşamalı Spotlight kontrolcüsünü sahneye doğrudan ekle
        var flowGO = new GameObject("TutorialFlowController");
        flowGO.AddComponent<TutorialFlowController>();

        // Eski su yerine yeni stilize köpüklü URP suyu (Bazde/StylizedWaterVariants) uygula
        var stylizedWater = AssetDatabase.LoadAssetAtPath<Material>("Assets/Environment/Generated/Materials/Mat_MenuStylizedWater.mat");
        var seaObj = GameObject.Find("WavySeaSurface");
        if (stylizedWater != null && seaObj != null)
        {
            var seaMr = seaObj.GetComponent<MeshRenderer>();
            if (seaMr != null) seaMr.sharedMaterial = stylizedWater;
        }

        KayKitLevelKit.SaveSceneAndRegisterBuild(ctx);

        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == ScenePath))
        {
            scenes.Insert(1, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        Debug.Log("[TutorialLevelBuilder] Aşamalı Tutorial sahnesi sıfır gömülü obje ile yeniden oluşturuldu.");
    }
}
