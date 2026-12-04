using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tüm levellerdeki (Level 1–10) sarkaç baltaların/çekiçlerin (PendulumSwing)
/// yerden yüksekliğini Y = 7.7 ve salınım açısını 140° olarak manuel düzenlemelere dokunmadan günceller.
/// </summary>
[InitializeOnLoad]
public static class HammerFixAllLevelsTool
{
    private const string PendingMarker = "Assets/Environment/Generated/.pending_fix_all_hammers";

    static HammerFixAllLevelsTool()
    {
        EditorApplication.delayCall += TryRunPendingFix;
    }

    static void TryRunPendingFix()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(PendingMarker)) return;

        try { File.Delete(PendingMarker); } catch { return; }

        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && active.isDirty)
        {
            bool ok = EditorUtility.DisplayDialog(
                "Tüm Balta Ayarları Güncelleniyor",
                "Tüm levellerdeki (Level 1–10) baltalar Y=7.7 ve salınım açısı 140° olarak güncellenecek.\nAçık sahnedeki değişiklikler önce kaydedilsin mi?",
                "Kaydet ve Güncelle",
                "İptal (Daha Sonra Menüden Uygula)");
            if (!ok) return;
            EditorSceneManager.SaveScene(active);
        }

        FixAllLevelsHammers();
    }

    [MenuItem("Tools/Parkur/Tum Levellerdeki Baltalari Duzelt (Y=7.7, Aci=140)")]
    public static void FixAllLevelsHammers()
    {
        string prevScenePath = SceneManager.GetActiveScene().path;
        int totalUpdated = 0;
        int touchedScenes = 0;

        foreach (string scenePath in KayKitLevelKit.BuildScenePaths)
        {
            if (!File.Exists(scenePath)) continue;

            Scene s = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!s.IsValid()) continue;

            int sceneCount = 0;
            foreach (var root in s.GetRootGameObjects())
            {
                foreach (var haz in root.GetComponentsInChildren<RotatingHazard>(true))
                {
                    if (haz == null || haz.motionType != RotatingHazard.MotionType.PendulumSwing)
                        continue;

                    Vector3 lp = haz.transform.localPosition;
                    lp.y = 7.7f;
                    haz.transform.localPosition = lp;
                    haz.swingAngle = 140f;

                    EditorUtility.SetDirty(haz.transform);
                    EditorUtility.SetDirty(haz);
                    sceneCount++;
                }
            }

            if (sceneCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(s);
                EditorSceneManager.SaveScene(s);
                totalUpdated += sceneCount;
                touchedScenes++;
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[HammerFixAllLevelsTool] Toplam {touchedScenes} sahnede {totalUpdated} balta güncellendi (Y=7.7, Açı=140°)!");

        if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
            EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
    }
}
