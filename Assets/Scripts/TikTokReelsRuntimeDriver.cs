using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Yalnızca 01_Balta_Gecis için tam zamanlamalı sıfır-ölüm geçişi (balta yukarı kalkarken altından sprint + atlayış).
/// </summary>
public class TikTokReelsRuntimeDriver : MonoBehaviour
{
    public const string ActiveMarkerRelPath = "UserSettings/tiktok_reels_active.txt";
    public const string AutoCloseMarkerRelPath = "UserSettings/tiktok_reels_autoclose.txt";
    public const string OutputDirRelPath = "TikTokRawClips";

    private const int Width = 1080;
    private const int Height = 1920;
    private const int Fps = 30;
    private const int FrameCount = 105; // 3.5 sn

    private RenderTexture rt;
    private Texture2D tex;
    private int jumpHoldFramesRemaining;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapIfArmed()
    {
        string marker = Path.Combine(Directory.GetCurrentDirectory(), ActiveMarkerRelPath);
        if (!File.Exists(marker)) return;

        var go = new GameObject("__TikTokReelsRuntimeDriver__");
        DontDestroyOnLoad(go);
        go.AddComponent<TikTokReelsRuntimeDriver>();
    }

    private IEnumerator Start()
    {
        string root = Directory.GetCurrentDirectory();
        string outRoot = Path.Combine(root, OutputDirRelPath);
        string clipDir = Path.Combine(outRoot, "01_Balta_Gecis");
        if (Directory.Exists(clipDir)) Directory.Delete(clipDir, true);
        Directory.CreateDirectory(clipDir);

        Loc.CurrentLanguage = Loc.Language.Kurdish;
        Time.captureFramerate = Fps;
        QualitySettings.vSyncCount = 0;

        rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        rt.Create();
        tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);

        try
        {
            if (SceneManager.GetActiveScene().name != "Level6")
            {
                AsyncOperation load = SceneManager.LoadSceneAsync("Level6", LoadSceneMode.Single);
                while (load != null && !load.isDone) yield return null;
            }

            for (int w = 0; w < 6; w++) yield return null;
            Loc.CurrentLanguage = Loc.Language.Kurdish;
            HideMobileTouchOverlay();

            Camera cam = Camera.main ?? FindAnyObjectByType<Camera>();
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (cam == null || player == null) yield break;

            ThirdPersonCamera tpCam = cam.GetComponent<ThirdPersonCamera>();
            if (tpCam != null) tpCam.enabled = false;
            float origFov = cam.fieldOfView;
            cam.fieldOfView = 62f;

            Vector3 spawnPos = new Vector3(4.5f, 4.4f, 25.4f);
            Vector3 targetPos = new Vector3(14.4f, 4.5f, 25.4f);
            Vector3 runDir = Vector3.right;

            TeleportPlayerSafely(player, spawnPos, runDir);

            var runGuideGO = new GameObject("__RawRunGuide__");
            runGuideGO.transform.rotation = Quaternion.LookRotation(runDir, Vector3.up);
            Transform origCamRef = player.cameraTransform;
            player.cameraTransform = runGuideGO.transform;

            // SwingingHammer_1'i bul
            RotatingHazard hammer = null;
            float bestD = float.MaxValue;
            Vector3 bridgeMid = new Vector3(7.2f, 4.2f, 25.4f);
            foreach (var h in FindObjectsByType<RotatingHazard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(h.transform.position, bridgeMid);
                if (d < bestD) { bestD = d; hammer = h; }
            }

            // Balta tam alt noktadan geçip yukarı çıkmaya başladığı an koşuya başla!
            // Böylece karakter köprü ortasındayken balta en yüksek noktada olur ve asla çarpmaz!
            float prevSin = 0f;
            for (int w = 0; w < 140; w++)
            {
                PlayerInputState.ResetTouchInput();
                UpdateHammerCam(cam, player, 0f);
                yield return null;
                if (hammer != null)
                {
                    float s = Mathf.Sin(Time.time * hammer.speed + hammer.phaseOffset);
                    // s sıfırdan yeni geçip yükselmeye (|s| artmaya) başladığı an!
                    if (w >= 8 && Mathf.Abs(s) < 0.20f && Mathf.Abs(s) > Mathf.Abs(prevSin) * 0.5f)
                        break;
                    prevSin = s;
                }
            }

            int deathsBefore = RespawnManager.Instance != null ? RespawnManager.Instance.DeathCount : 0;

            for (int f = 0; f < FrameCount; f++)
            {
                float t = (float)f / (FrameCount - 1);
                Vector3 pos = player.transform.position;

                if (targetPos.x - pos.x < 0.7f)
                {
                    PlayerInputState.TouchMove = Vector2.zero;
                    PlayerInputState.TouchRun = false;
                    PlayerInputState.TouchJumpPressed = false;
                    PlayerInputState.TouchJumpHeld = false;
                }
                else
                {
                    // z = 25.4 merkezinde kal (+X koşusunda rightAxis = -Z)
                    float zErr = 25.4f - pos.z;
                    float steerX = Mathf.Clamp(-zErr * 1.15f, -0.75f, 0.75f);
                    PlayerInputState.TouchMove = new Vector2(steerX, 1f).normalized;
                    PlayerInputState.TouchRun = true;

                    if (jumpHoldFramesRemaining > 0)
                    {
                        jumpHoldFramesRemaining--;
                        PlayerInputState.TouchJumpPressed = false;
                        PlayerInputState.TouchJumpHeld = true;
                    }
                    else
                    {
                        PlayerInputState.TouchJumpPressed = false;
                        PlayerInputState.TouchJumpHeld = false;
                        var cc = player.GetComponent<CharacterController>();
                        if (cc != null && cc.isGrounded && pos.x >= 9.65f && pos.x <= 11.2f)
                        {
                            PlayerInputState.TouchJumpPressed = true;
                            PlayerInputState.TouchJumpHeld = true;
                            jumpHoldFramesRemaining = 15;
                        }
                    }
                }

                UpdateHammerCam(cam, player, t);
                yield return new WaitForEndOfFrame();

                ConfigureCanvasesForPortrait(FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None), cam);
                RenderFrameToPng(cam, Path.Combine(clipDir, $"frame_{f + 1:0000}.png"));
                PlayerInputState.EndFrame();
            }

            int deathsAfter = RespawnManager.Instance != null ? RespawnManager.Instance.DeathCount : 0;
            int clipDeaths = Mathf.Max(0, deathsAfter - deathsBefore);

            cam.fieldOfView = origFov;
            if (tpCam != null) tpCam.enabled = true;
            player.cameraTransform = origCamRef;
            Destroy(runGuideGO);

            File.WriteAllText(Path.Combine(outRoot, "DONE_BALTA.txt"),
                $"01_Balta_Gecis: frames={FrameCount} deaths={clipDeaths} endPos={player.transform.position:F1}");
        }
        finally
        {
            PlayerInputState.ResetTouchInput();
            Time.captureFramerate = 0;

            string marker = Path.Combine(root, ActiveMarkerRelPath);
            try { if (File.Exists(marker)) File.Delete(marker); } catch { }

            bool autoClose = File.Exists(Path.Combine(root, AutoCloseMarkerRelPath));
            try { if (autoClose) File.Delete(Path.Combine(root, AutoCloseMarkerRelPath)); } catch { }

            if (rt != null) { rt.Release(); Destroy(rt); }
            if (tex != null) Destroy(tex);

#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () =>
            {
                UnityEditor.EditorApplication.isPlaying = false;
                if (autoClose)
                    UnityEditor.EditorApplication.delayCall += () => UnityEditor.EditorApplication.Exit(0);
            };
#endif
        }
    }

    private void UpdateHammerCam(Camera cam, PlayerController player, float t)
    {
        float smooth = t * t * (3f - 2f * t);
        Vector3 focus = player.transform.position + Vector3.up * 1.15f;
        // Geniş ön-çapraz açı: dev kırmızı balta, ahşap köprü ve BazdeHero'nun yüzü aynı karede!
        Vector3 camPos = focus
            + Vector3.right * Mathf.Lerp(7.4f, 4.8f, smooth)
            + Vector3.back * Mathf.Lerp(5.4f, 4.0f, smooth)
            + Vector3.up * Mathf.Lerp(2.8f, 3.0f, smooth);
        cam.transform.position = camPos;
        cam.transform.LookAt(focus + Vector3.right * 0.4f + Vector3.up * 0.7f, Vector3.up);
    }

    private void TeleportPlayerSafely(PlayerController player, Vector3 targetPos, Vector3 faceDir)
    {
        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        Vector3 finalPos = targetPos;
        if (Physics.Raycast(targetPos + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 12f))
            finalPos = hit.point + Vector3.up * 0.14f;
        player.transform.position = finalPos;
        player.transform.rotation = Quaternion.LookRotation(faceDir.normalized, Vector3.up);
        if (cc != null) cc.enabled = true;
    }

    private void HideMobileTouchOverlay()
    {
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            string n = c.gameObject.name.ToLowerInvariant();
            if (n.Contains("mobile") || n.Contains("touch") || n.Contains("joystick"))
                c.gameObject.SetActive(false);
        }
    }

    private void ConfigureCanvasesForPortrait(Canvas[] canvases, Camera cam)
    {
        foreach (var c in canvases)
        {
            if (c == null || !c.isActiveAndEnabled) continue;
            if (c.renderMode == RenderMode.ScreenSpaceOverlay || c.worldCamera != cam)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = Mathf.Max(cam.nearClipPlane + 0.35f, 0.55f);
            }
            var scaler = c.GetComponent<CanvasScaler>();
            if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                scaler.matchWidthOrHeight = 0.0f;
        }
    }

    private void RenderFrameToPng(Camera cam, string filePath)
    {
        RenderTexture prevTarget = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        tex.Apply(false, false);
        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        File.WriteAllBytes(filePath, tex.EncodeToPNG());
    }
}
