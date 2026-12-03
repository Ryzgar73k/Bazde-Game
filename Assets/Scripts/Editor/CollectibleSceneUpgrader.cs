using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Mevcut sahnelerdeki eski yıldız/elmas toplanabilirlerini tek Kürdistan güneşi
/// prefabıyla değiştirir. Menü: Tools/Parkur/Toplanabilirleri Gunese Cevir
/// </summary>
public static class CollectibleSceneUpgrader
{
    private const string SunPrefabPath = "Assets/Art/Collectibles/YildizCollectible.prefab";

    [MenuItem("Tools/Parkur/Toplanabilirleri Gunese Cevir")]
    public static void UpgradeAllScenes()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SunPrefabPath);
        if (prefab == null)
        {
            Debug.LogError("[CollectibleSceneUpgrader] Prefab yok: " + SunPrefabPath);
            return;
        }

        var setup = EditorSceneManager.GetSceneManagerSetup();
        int replacedTotal = 0;

        try
        {
            for (int level = 1; level <= 10; level++)
            {
                string scenePath = $"Assets/Scenes/Level{level}.unity";
                if (!System.IO.File.Exists(scenePath)) continue;

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var items = Object.FindObjectsByType<CollectibleItem>(FindObjectsInactive.Include);
                int replaced = 0;

                foreach (var item in items)
                {
                    if (item == null) continue;
                    var source = PrefabUtility.GetCorrespondingObjectFromSource(item.gameObject);
                    if (source == prefab)
                    {
                        // Daha önce dönüştürülmüş: prefabın dik duruş rotasyonunu geri uygula.
                        if (Quaternion.Angle(item.transform.localRotation, prefab.transform.localRotation) > 0.1f)
                        {
                            item.transform.localRotation = prefab.transform.localRotation;
                            replaced++;
                        }
                        continue;
                    }

                    Transform parent = item.transform.parent;
                    Vector3 position = item.transform.position;
                    int sibling = item.transform.GetSiblingIndex();
                    float radius = 0.85f;
                    var oldCollider = item.GetComponent<SphereCollider>();
                    if (oldCollider != null) radius = oldCollider.radius;
                    float spin = item.spinSpeed;
                    float bobA = item.bobAmplitude;
                    float bobF = item.bobFrequency;
                    string oldName = item.name;

                    Object.DestroyImmediate(item.gameObject);

                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                    string suffix = oldName.StartsWith("Diamond") ? oldName.Substring("Diamond".Length)
                            : oldName.StartsWith("Star") ? oldName.Substring("Star".Length)
                            : "_" + replaced;
                    go.name = "Gunes_" + suffix.TrimStart('_');
                    go.transform.SetSiblingIndex(Mathf.Max(0, sibling));
                    go.transform.position = position;

                    var collider = go.AddComponent<SphereCollider>();
                    collider.isTrigger = true;
                    collider.radius = radius;

                    var fresh = go.AddComponent<CollectibleItem>();
                    fresh.spinSpeed = spin;
                    fresh.bobAmplitude = bobA;
                    fresh.bobFrequency = bobF;
                    replaced++;
                }

                if (replaced > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                replacedTotal += replaced;
                Debug.Log($"[CollectibleSceneUpgrader] Level{level}: {replaced} toplanabilir güncellendi.");
            }
        }
        finally
        {
            EditorSceneManager.RestoreSceneManagerSetup(setup);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[CollectibleSceneUpgrader] Toplam: " + replacedTotal);
    }
}
