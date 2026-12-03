using UnityEditor;
using UnityEngine;

/// <summary>
/// Masaüstünden gelen Kürdistan güneşi FBX'inden tek toplanabilir prefabı üretir.
/// Menü: Tools/Parkur/Toplanabilir Gunes Prefabini Olustur
/// </summary>
public static class CollectiblePrefabBuilder
{
    private const string ModelPath = "Assets/Art/Collectibles/YildizCollectible.fbx";
    private const string MaterialPath = "Assets/Art/Collectibles/YildizGold.mat";
    private const string PrefabPath = "Assets/Art/Collectibles/YildizCollectible.prefab";

    // FBX santimetre ölçeğinde geliyor (kök 100x). ~1.15 birim çapa indiriyoruz.
    private const float ModelScale = 0.0115f;

    [MenuItem("Tools/Parkur/Toplanabilir Gunes Prefabini Olustur")]
    public static void BuildPrefab()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null)
        {
            Debug.LogError("[CollectiblePrefabBuilder] FBX bulunamadı: " + ModelPath);
            return;
        }

        Material mat = CreateOrLoadMaterial(model);

        // Kök: ölçek 1, dönüş yok. Disk düzlemi yerel XY; normal yerel +Z.
        var root = new GameObject("YildizCollectible");
        try
        {
            var modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            modelInstance.name = "Model";

            // Gömülü prefab'ı aç ki içindeki Camera/Light gerçekten silinebilsin.
            PrefabUtility.UnpackPrefabInstance(modelInstance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            modelInstance.transform.localPosition = Vector3.zero;
            modelInstance.transform.localRotation = Quaternion.identity;
            modelInstance.transform.localScale = Vector3.one * ModelScale;

            // FBX içinde gömülü Camera/Light/AudioListener var; sahnede kamerayı ve
            // ışığı bozuyorlar, hepsini kaldırıyoruz.
            foreach (var cam in root.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(cam.gameObject);
            foreach (var light in root.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(light.gameObject);
            foreach (var listener in root.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(listener.gameObject);
            foreach (var collider in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);

            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = mat;
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[CollectiblePrefabBuilder] Prefab hazır: " + PrefabPath);
    }

    private static Material CreateOrLoadMaterial(GameObject model)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null)
        {
            var source = model.GetComponentInChildren<MeshRenderer>(true);
            mat = new Material(source != null && source.sharedMaterial != null
                ? source.sharedMaterial
                : new Material(Shader.Find("Universal Render Pipeline/Lit")));
            mat.name = "YildizGold";
            AssetDatabase.CreateAsset(mat, MaterialPath);
        }

        mat.SetColor("_BaseColor", new Color(1f, 0.76f, 0.10f, 1f));
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.30f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.55f);
        // Disk ince; iki yüzü de görünsün diye backface culling kapalı.
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.22f, 0.14f, 0.015f, 1f));
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
