using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Mevcut bölüm sahnelerindeki mekanik düzeltmelerini tek seferde uygular:
///  - Zamanlı diken tuzaklarının kenarlara basılmasını engelleyen tam karo tetikleyicisi.
///  - Yukarı çıkan köprülerin bir süre sonra otomatik geri inmesi.
///  - Labirent bölümlerine yoğun sis (LabyrinthFog).
/// Menü: Tools/Parkur/Mekanik Düzeltmelerini Uygula
/// </summary>
public static class BazdeLevelMechanicsPatch
{
    /// <summary>Köprünün açık konumda kalma süresi (saniye).</summary>
    private const float BridgeHoldSeconds = 5f;
    /// <summary>İniş hızı = yükselme hızının bu katı (daha hızlı iner).</summary>
    private const float BridgeLowerSpeedMultiplier = 2.6f;
    /// <summary>İndikten sonra köprünün görünmez kaldığı süre.</summary>
    private const float BridgeVanishSeconds = 1.6f;

    private static readonly string[] LevelScenePaths =
    {
        "Assets/Scenes/Level1.unity",
        "Assets/Scenes/Level2.unity",
        "Assets/Scenes/Level3.unity",
        "Assets/Scenes/Level4.unity",
        "Assets/Scenes/Level5.unity",
        "Assets/Scenes/Level6.unity",
        "Assets/Scenes/Level7.unity",
        "Assets/Scenes/Level8.unity",
        "Assets/Scenes/Level9.unity",
        "Assets/Scenes/Level10.unity",
        "Assets/Scenes/Level11.unity",
        "Assets/Scenes/Level12.unity"
    };

    [MenuItem("Tools/Parkur/Mekanik Düzeltmelerini Uygula")]
    public static void ApplyAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[BazdeLevelMechanicsPatch] Play Mode sırasında çalıştırılamaz.");
            return;
        }

        string previousScenePath = SceneManager.GetActiveScene().path;

        int spikeCount = 0;
        int bridgeCount = 0;
        int fogCount = 0;
        int signCount = 0;

        foreach (string path in LevelScenePaths)
        {
            if (!System.IO.File.Exists(path)) continue;

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            bool changed = false;

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var trap in root.GetComponentsInChildren<TimedSpikeTrap>(true))
                {
                    if (FixSpikeTrigger(trap)) { spikeCount++; changed = true; }
                }

                foreach (var bridge in root.GetComponentsInChildren<ActivatedBridge>(true))
                {
                    if (bridge == null) continue;
                    if (bridge.name.IndexOf("Bridge", System.StringComparison.OrdinalIgnoreCase) < 0) continue;

                    bool touched = false;

                    if (!Mathf.Approximately(bridge.holdDuration, BridgeHoldSeconds))
                    {
                        bridge.holdDuration = BridgeHoldSeconds;
                        touched = true;
                    }

                    // Hızlı iniş: varsayılan moveSpeed'in katı.
                    float wanted = bridge.moveSpeed * BridgeLowerSpeedMultiplier;
                    if (bridge.lowerSpeed < wanted - 0.01f)
                    {
                        bridge.lowerSpeed = wanted;
                        touched = true;
                    }

                    // Kürdistan bayrağı tören köprüsü (Level12) görsel bir gösteri;
                    // yok olduğunda tören bozulur, o yüzden ona dokunmuyoruz.
                    bool isCeremonial = bridge.name.IndexOf("Flag", System.StringComparison.OrdinalIgnoreCase) >= 0;

                    if (bridge.vanishDuration <= 0f && !isCeremonial)
                    {
                        bridge.vanishDuration = BridgeVanishSeconds;
                        touched = true;
                    }

                    if (!touched) continue;

                    EditorUtility.SetDirty(bridge);
                    bridgeCount++;
                    changed = true;
                }

                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (FixSign(t)) { signCount++; changed = true; }
                }
            }

            if (path.EndsWith("Level10.unity") || path.EndsWith("Level11.unity"))
            {
                if (EnsureLabyrinthFog(scene, path.EndsWith("Level11.unity"))) { fogCount++; changed = true; }
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[BazdeLevelMechanicsPatch] Diken tetikleyicisi: {spikeCount}, köprü: {bridgeCount}, sis: {fogCount}, tabela: {signCount}.");

        if (!string.IsNullOrEmpty(previousScenePath) && System.IO.File.Exists(previousScenePath))
            EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
    }

    static bool FixSpikeTrigger(TimedSpikeTrap trap)
    {
        if (trap == null) return false;

        BoxCollider box = trap.dangerTrigger as BoxCollider;
        if (box == null && trap.spikesVisual != null)
        {
            box = trap.spikesVisual.GetComponent<BoxCollider>();
            if (box == null)
            {
                foreach (var col in trap.spikesVisual.GetComponentsInChildren<BoxCollider>(true))
                {
                    if (col.isTrigger) { box = col; break; }
                }
            }
        }
        if (box == null) return false;

        bool changed = false;
        Vector3 wantedCenter = new Vector3(0f, 1.35f, 0f);
        Vector3 wantedSize = new Vector3(4.05f, 0.7f, 4.05f);

        if (!box.isTrigger) { box.isTrigger = true; changed = true; }
        if ((box.center - wantedCenter).sqrMagnitude > 0.0001f) { box.center = wantedCenter; changed = true; }
        if ((box.size - wantedSize).sqrMagnitude > 0.0001f) { box.size = wantedSize; changed = true; }

        if (changed)
        {
            trap.dangerTrigger = box;
            EditorUtility.SetDirty(trap);
            EditorUtility.SetDirty(box);
        }
        return changed;
    }

    static bool FixSign(Transform t)
    {
        if (t == null) return false;
        if (t.name.IndexOf("Sign", System.StringComparison.OrdinalIgnoreCase) < 0) return false;
        if (t.GetComponentInChildren<Renderer>(true) == null) return false;

        string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
        if (string.IsNullOrEmpty(prefabPath) || prefabPath.IndexOf("signage_arrows_", System.StringComparison.OrdinalIgnoreCase) < 0)
            return false;

        if (t.GetComponent<StandardizedSign>() != null) return false;

        bool isRight = prefabPath.IndexOf("signage_arrows_right", System.StringComparison.OrdinalIgnoreCase) >= 0;

        const float wantedScale = 0.5f;
        const float wantedShift = 1.6f;

        Vector3 basePos = t.position;
        Vector3 arrowDir = isRight ? -t.right : t.right;
        arrowDir.y = 0f;
        if (arrowDir.sqrMagnitude < 0.0001f) return false;
        arrowDir.Normalize();

        Vector3 wantedPos = basePos + arrowDir * wantedShift;

        float ground;
        if (!TryFindGround(t, wantedPos, basePos.y, out ground))
            return false;

        bool changed = false;

        if (Mathf.Abs(t.localScale.x - wantedScale) > 0.001f)
        {
            t.localScale = Vector3.one * wantedScale;
            changed = true;
        }

        Vector3 finalPos = new Vector3(wantedPos.x, ground, wantedPos.z);
        if ((finalPos - basePos).sqrMagnitude > 0.0001f)
        {
            t.position = finalPos;
            changed = true;
        }

        if (changed) EditorUtility.SetDirty(t);
        if (t.GetComponent<StandardizedSign>() == null) t.gameObject.AddComponent<StandardizedSign>();
        return changed;
    }

    static bool TryFindGround(Transform self, Vector3 worldPos, float expectedY, out float groundY)
    {
        groundY = expectedY;
        var origin = new Vector3(worldPos.x, expectedY + 3f, worldPos.z);
        var hits = Physics.RaycastAll(origin, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore);
        foreach (var hit in hits)
        {
            if (hit.collider.transform.IsChildOf(self)) continue;
            if (Mathf.Abs(hit.point.y - expectedY) > 0.85f) continue;
            groundY = hit.point.y + 0.005f;
            return true;
        }
        return false;
    }

    static bool EnsureLabyrinthFog(Scene scene, bool darkScene)
    {
        Transform envRoot = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name.Contains("ENVIRONMENT")) { envRoot = root.transform; break; }
        }
        if (envRoot == null) return false;

        var fog = envRoot.GetComponent<LabyrinthFog>();
        if (fog == null)
        {
            fog = envRoot.gameObject.AddComponent<LabyrinthFog>();
        }

        Color sceneFog = RenderSettings.fogColor;
        fog.fogColor = sceneFog;

        // Mesafeye bagli sis: net yaricap + dar gorunurluk yaricapi.
        // Karanlik sahnede (L11) biraz daha dar ve daha koyu.
        fog.strength = 1f;
        fog.fogDensity = darkScene ? 0.072f : 0.060f;
        fog.clearRadius = 6f;
        fog.viewRadius = darkScene ? 24f : 28f;
        fog.upTaper = 0.09f;
        fog.noiseStrength = 0.85f;
        fog.sunBoost = darkScene ? 0.25f : 0.45f;
        fog.distanceFogDensity = 0.004f;
        fog.blendDuration = 1.5f;

        EditorUtility.SetDirty(fog);
        return true;
    }
}
