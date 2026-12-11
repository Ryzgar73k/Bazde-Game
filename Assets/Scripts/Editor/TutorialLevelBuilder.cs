using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Kısa ve isteğe bağlı tutorial bölümü ("Tutorial"):
/// hareket, zıplama, checkpoint, zamanlı diken ve düğme-köprü mekaniklerini
/// mevcut KayKit varlıklarıyla öğretir. Sonunda Level 1'e geçer.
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
            new Vector3(0f, 1.05f, -1.5f),
            Quaternion.identity,
            -12f,
            new Vector3(-10f, -15f, 40f),
            new Vector3(160f, 8f, 140f));

        // ---------------------------------------------------------- 1. Hareket ve zıplama
        var s1 = new GameObject("Section1_HareketVeZiplama").transform;
        s1.SetParent(ctx.LevelRoot, false);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "StartIsland", new Vector3(0f, -1f, 0f), Vector3.one, s1);
        KayKitLevelKit.PlaceArch("blue/arch_wide_blue", "WelcomeArch", new Vector3(0f, 1f, 2.4f), Quaternion.identity, Vector3.one, s1);

        PlaceHint("Hint_Move", "HAREKET: SOL ÇUBUK  •  ZIPLA: ZIL DÜĞMESİ",
            new Vector3(0f, 2.2f, 4.6f), new Vector3(5f, 3f, 2.5f), s1);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "HurdleBridge", new Vector3(0f, 0.1f, 11.4f), new Vector3(1f, 1f, 2.2f), s1);
        KayKitLevelKit.PlaceHurdleBar("yellow/barrier_4x1x1_yellow", "HurdleBar_1", new Vector3(0f, 1.1f, 9.2f), Quaternion.identity, new Vector3(1.12f, 0.44f, 0.65f), s1);
        KayKitLevelKit.PlaceHurdleBar("yellow/barrier_4x1x1_yellow", "HurdleBar_2", new Vector3(0f, 1.1f, 14.2f), Quaternion.identity, new Vector3(1.12f, 0.44f, 0.65f), s1);
        PlaceHint("Hint_Jump", "ENGELİN ÜZERİNDEN ZIPLA!",
            new Vector3(0f, 2.2f, 6.9f), new Vector3(5f, 3f, 2f), s1);

        KayKitLevelKit.PlacePlatform("blue/platform_4x4x1_blue", "StepPad_1A", new Vector3(0f, 0.3f, 21.2f), new Vector3(1.12f, 1f, 1.12f), s1);
        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "StepPad_1B", new Vector3(0f, 0.5f, 26.6f), new Vector3(1.12f, 1f, 1.12f), s1);

        // ---------------------------------------------------------- 2. Checkpoint
        var s2 = new GameObject("Section2_Checkpoint").transform;
        s2.SetParent(ctx.LevelRoot, false);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "Checkpoint1_Island", new Vector3(0f, 1.4f, 34.6f), Vector3.one, s2);
        KayKitLevelKit.PlaceCheckpoint(1, new Vector3(0f, 2.4f, 34.6f), Quaternion.identity, ctx.BeaconMat, s2, new Vector3(2.28f, 0f, 2.28f));
        KayKitLevelKit.PlaceCollectible("Gunes_1", new Vector3(0f, 4.1f, 34.6f), s2);
        PlaceHint("Hint_Checkpoint", "BAYRAĞA DOKUN — DÜŞERSE BURADAN DEVAM EDERSİN.",
            new Vector3(0f, 3.0f, 31.4f), new Vector3(6f, 3f, 2f), s2);

        // ---------------------------------------------------------- 3. Zamanlı diken
        var s3 = new GameObject("Section3_ZamanliDiken").transform;
        s3.SetParent(ctx.LevelRoot, false);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "SpikeIsland", new Vector3(0f, 1.9f, 43.6f), Vector3.one, s3);
        KayKitLevelKit.PlaceTimedSpikeTrap("TutorialSpikes", new Vector3(0f, 1.9f, 43.6f), 0.8f, s3);
        PlaceHint("Hint_Spikes", "DİKKAT! DİKENLER ÇIKINCA GEÇMEYİ DENE.",
            new Vector3(0f, 3.0f, 39.4f), new Vector3(6f, 3f, 2f), s3);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "ButtonPlaza", new Vector3(0f, 1.9f, 52.0f), Vector3.one, s3);

        // ---------------------------------------------------------- 4. Düğme & köprü
        var s4 = new GameObject("Section4_ButonVeKopru").transform;
        s4.SetParent(ctx.LevelRoot, false);

        var bridge1 = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "TutorialBridge_1",
            new Vector3(0f, -4.1f, 59.0f), new Vector3(0f, 6f, 0f), 5.0f, s4);
        var bridge2 = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "TutorialBridge_2",
            new Vector3(0f, -4.1f, 65.0f), new Vector3(0f, 6f, 0f), 5.0f, s4);
        if (bridge1 != null) { bridge1.holdDuration = 10f; bridge1.lowerSpeed = 5f; }
        if (bridge2 != null) { bridge2.holdDuration = 10f; bridge2.lowerSpeed = 5f; }

        KayKitLevelKit.PlacePressureButton("TutorialButton", new Vector3(2.4f, 2.42f, 52.0f),
            new System.Collections.Generic.List<ActivatedBridge> { bridge1, bridge2 }, s4);
        PlaceHint("Hint_Button", "DÜĞMEYE BAS! KÖPRÜLER 10 SANİYE AÇIK KALIR.",
            new Vector3(0f, 3.2f, 50.6f), new Vector3(6f, 3f, 2f), s4);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x1_blue", "BridgeLanding", new Vector3(0f, 1.9f, 71.0f), Vector3.one, s4);
        KayKitLevelKit.PlaceCollectible("Gunes_2", new Vector3(0f, 3.6f, 71.0f), s4);

        // ---------------------------------------------------------- 5. Dönüş ve bitiş
        var s5 = new GameObject("Section5_DonusVeBitis").transform;
        s5.SetParent(ctx.LevelRoot, false);

        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TutorialTurnSign",
            new Vector3(1.6f, 2.4f, 73.6f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.5f, s5, addCollider: true);

        KayKitLevelKit.PlacePlatform("blue/platform_6x6x2_blue", "FinishIsland", new Vector3(7.0f, 1.4f, 71.0f), new Vector3(1.1f, 1f, 1.1f), s5);
        KayKitLevelKit.PlaceVictoryZone(new Vector3(9.6f, 2.4f, 71.0f), Quaternion.Euler(0f, 90f, 0f), "Level1", s5);

        // ---------------------------------------------------------- Kaydet ve derlemeye ekle
        KayKitLevelKit.SaveSceneAndRegisterBuild(ctx);

        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == ScenePath))
        {
            scenes.Insert(1, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        Debug.Log("[TutorialLevelBuilder] Tutorial sahnesi başarıyla oluşturuldu.");
    }

    static void PlaceHint(string name, string message, Vector3 pos, Vector3 size, Transform parent)
    {
        var go = new GameObject(name, typeof(BoxCollider), typeof(TutorialHint));
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        var box = go.GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;

        go.GetComponent<TutorialHint>().message = message;
    }
}
