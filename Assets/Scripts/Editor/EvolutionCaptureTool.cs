using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// GitHub gelişim videosu için her sürümde BİREBİR AYNI sabit kamera açısı ve
/// yumuşak 3 saniyelik sinematik kaydırma ile 90 kare (1920x1080 PNG) yakalar.
/// Menü: Tools/Parkur/Gelisim Videosu/Sabit Aci 3sn Kare Yakala
/// </summary>
public static class EvolutionCaptureTool
{
    private const int Width = 1920;
    private const int Height = 1080;
    private const int Fps = 30;
    private const float DurationSeconds = 3.0f;

    // Tüm commit'lerde aynı sahne çerçevesini korumak için sabit kamera parametreleri (Level1 referansı)
    private static readonly Vector3 StartCamPos = new Vector3(-6.5f, 6.8f, -10.5f);
    private static readonly Vector3 EndCamPos   = new Vector3( 6.5f, 6.8f, -10.5f);
    private static readonly Vector3 LookTarget  = new Vector3( 0.0f, 2.2f,  10.0f);
    private const float FieldOfView = 52f;

    public static void CaptureThreeSecondsInteractive()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (string.IsNullOrEmpty(sceneName)) sceneName = "Scene";
        string tag = $"{sceneName}_{System.DateTime.Now:yyyyMMdd_HHmmss}";
        CaptureMilestoneFrames(tag);
    }

    /// <summary>
    /// Batchmode veya manuel çağrı için deterministik 3 sn kare yakalama.
    /// Örn: Unity.exe -batchmode -quit -projectPath . -executeMethod EvolutionCaptureTool.CaptureFromCommandLine -evoTag 01_2026-11-14_Initial
    /// </summary>
    public static void CaptureFromCommandLine()
    {
        string tag = "milestone";
        string scenePath = "Assets/Scenes/Level1.unity";
        string baseOutDir = Path.Combine(Directory.GetCurrentDirectory(), "EvolutionCaptures");
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-evoTag") tag = args[i + 1];
            else if (args[i] == "-evoScene") scenePath = args[i + 1];
            else if (args[i] == "-evoOutDir") baseOutDir = args[i + 1];
        }

        if (!string.IsNullOrEmpty(scenePath) && File.Exists(scenePath))
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);

        CaptureMilestoneFrames(tag, baseOutDir);
    }

    public static void CaptureMilestoneFrames(string folderTag, string baseOutDir = null)
    {
        if (string.IsNullOrEmpty(baseOutDir))
            baseOutDir = Path.Combine(Directory.GetCurrentDirectory(), "EvolutionCaptures");
        string outDir = Path.Combine(baseOutDir, folderTag);
        Directory.CreateDirectory(outDir);

        var camGO = new GameObject("EvolutionCaptureCamera");
        var cam = camGO.AddComponent<Camera>();
        cam.fieldOfView = FieldOfView;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 600f;
        cam.clearFlags = CameraClearFlags.Skybox;

        var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        cam.targetTexture = rt;

        int totalFrames = Mathf.RoundToInt(Fps * DurationSeconds);
        try
        {
            for (int f = 0; f < totalFrames; f++)
            {
                float t = totalFrames > 1 ? (float)f / (totalFrames - 1) : 0f;
                // Smoothstep kamera kaydırması
                float smooth = t * t * (3f - 2f * t);
                cam.transform.position = Vector3.Lerp(StartCamPos, EndCamPos, smooth);
                cam.transform.LookAt(LookTarget, Vector3.up);

                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();

                byte[] png = tex.EncodeToPNG();
                File.WriteAllBytes(Path.Combine(outDir, $"frame_{f + 1:0000}.png"), png);
            }
            Debug.Log($"[EvolutionCaptureTool] {totalFrames} kare kaydedildi -> {outDir}");
        }
        finally
        {
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGO);
        }
    }
}
