// Env_StylizedBird FBX'ini omuz pivotlu prefab'a çevirir.
//
// FBX kökü 100 ölçekli ve -90° X dönüşlüdür (Blender Z-up -> Unity Y-up).
// Prefab'ın kökünde dönüş olmamalıdır; aksi halde sürü kodu kök rotasyonunu
// LookRotation ile atadığında kuş yan yatar. Bu yüzden FBX kökünün dönüşümü
// bir "Model" alt düğümüne taşınır, kök kimliğe sıfırlanır.
//
// Her kanat için kanadın ebeveyni altında bir "WingPivot_L/R" boş transform
// eklenir, pivot kanadın gövdeye en yakın (omuz) kenarına yerleştirilir.

using UnityEditor;
using UnityEngine;

public static class BazdeBirdPrefabBuilder
{
    const string FbxPath = "Assets/_Overnight/EnvPack/Meshes/Env_StylizedBird.fbx";
    const string PrefabPath = "Assets/_Overnight/EnvPack/Prefabs/Env_StylizedBird.prefab";
    const string ResourcesPath = "Assets/Resources/Env_StylizedBird.prefab";
    const string MatDir = "Assets/_Overnight/EnvPack/Materials/";
    const string PackDir = "Assets/_Overnight/EnvPack";
    const string BakedDir = PackDir + "/Baked";

    [MenuItem("Tools/Parkur/Kus Prefab - Omuz Pivotlu Yeniden Kur")]
    public static void Build()
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbx == null)
        {
            Debug.LogError("[BirdPrefab] FBX yok: " + FbxPath);
            return;
        }

        var root = (GameObject)Object.Instantiate(fbx);
        root.name = "Env_StylizedBird";
        Debug.Log("[BirdPrefab] build v3 rootMf=" + (root.GetComponent<MeshFilter>() != null) + " children=" + root.transform.childCount);

        if (PrefabUtility.IsPartOfPrefabInstance(root))
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely,
                InteractionMode.AutomatedAction);

        // FBX kök dönüşümünü "Model" alt düğümüne taşı.
        var model = new GameObject("Model").transform;
        model.SetParent(root.transform, false);
        model.localPosition = root.transform.localPosition;
        model.localRotation = root.transform.localRotation;
        model.localScale = root.transform.localScale;

        // Tüm eski çocukları Model'in altına taşı (Model'in kendisini atla).
        for (int i = root.transform.childCount - 1; i >= 0; i--)
        {
            var child = root.transform.GetChild(i);
            if (child == model) continue;
            child.SetParent(model, false);
        }

        root.transform.localPosition = Vector3.zero;
        root.transform.localRotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        // FBX kökünde gövde mesh'i olabilir: onu "Body" alt düğümüne taşı,
        // aksi halde kök rotasyonu sıfırlanınca gövde yan yatar.
        MoveRootMeshToBody(root, model);

        foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;

            var mat = mr.sharedMaterial;
            if (mat != null)
            {
                var resolved = AssetDatabase.LoadAssetAtPath<Material>(MatDir + mat.name + ".mat");
                if (resolved != null) mr.sharedMaterial = resolved;
            }
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        foreach (var child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Env_StylizedBird_Beak") child.name = "Beak";
        }

        AddWingPivot(root, "Wing_L", "WingPivot_L");
        AddWingPivot(root, "Wing_R", "WingPivot_R");

        // Kanatlar ince plakalardır ve FBX'te L kanadı ayna olduğu için
        // normalleri ters gelir (dünya uzayında aşağı bakar) → kanat siyah
        // görünür. Çift taraflı materyalde arka yüz normali çevrilmediğinden
        // her iki yüz de üstten aydınlanacak şekilde normalleri yukarı sabitle.
        FlattenWingNormalsUp(root, "Wing_L", "Wing_L_Up");
        FlattenWingNormalsUp(root, "Wing_R", "Wing_R_Up");

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);

        if (AssetDatabase.IsValidFolder("Assets/Resources") == false)
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ResourcesPath) != null)
            AssetDatabase.DeleteAsset(ResourcesPath);
        AssetDatabase.CopyAsset(PrefabPath, ResourcesPath);

        AssetDatabase.SaveAssets();
        Debug.Log("[BirdPrefab] Olusturuldu: " + PrefabPath + " -> " + ResourcesPath);
    }

    static void AddWingPivot(GameObject root, string wingName, string pivotName)
    {
        Transform wing = FindDeep(root.transform, wingName);
        if (wing == null)
        {
            Debug.LogWarning("[BirdPrefab] Kanat bulunamadi: " + wingName);
            return;
        }

        var mf = wing.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return;

        Transform parent = wing.parent;
        Matrix4x4 parentFromWing = parent.worldToLocalMatrix * wing.localToWorldMatrix;

        // Gövde merkezi (ebeveyn uzayı) — omuz kenarını buna göre seç.
        Transform body = FindDeep(root.transform, "Body");
        float bodyX = 0f;
        if (body != null)
        {
            var bodyMf = body.GetComponent<MeshFilter>();
            var bodyToParent = parent.worldToLocalMatrix * body.localToWorldMatrix;
            bodyX = bodyToParent.MultiplyPoint3x4(bodyMf.sharedMesh.bounds.center).x;
        }

        var verts = mf.sharedMesh.vertices;
        var parentVerts = new Vector3[verts.Length];
        float best = 0f;
        float bestDist = float.PositiveInfinity;
        for (int i = 0; i < verts.Length; i++)
        {
            parentVerts[i] = parentFromWing.MultiplyPoint3x4(verts[i]);
            float d = Mathf.Abs(parentVerts[i].x - bodyX);
            if (d < bestDist) { bestDist = d; best = parentVerts[i].x; }
        }

        Vector3 sum = Vector3.zero;
        int n = 0;
        for (int i = 0; i < parentVerts.Length; i++)
        {
            if (Mathf.Abs(parentVerts[i].x - best) < 1e-5f) { sum += parentVerts[i]; n++; }
        }
        Vector3 shoulder = n > 0 ? sum / n : new Vector3(best, 0f, 0f);

        var pivot = new GameObject(pivotName).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = shoulder;
        pivot.localRotation = Quaternion.identity;
        pivot.localScale = Vector3.one;

        Matrix4x4 pivotFromWing = pivot.worldToLocalMatrix * wing.localToWorldMatrix;
        Vector3 worldScale = wing.lossyScale;
        wing.SetParent(pivot, false);
        wing.localPosition = pivotFromWing.GetColumn(3);
        wing.localRotation = pivotFromWing.rotation;
        wing.localScale = new Vector3(
            worldScale.x / pivot.lossyScale.x,
            worldScale.y / pivot.lossyScale.y,
            worldScale.z / pivot.lossyScale.z);
    }

    static void MoveRootMeshToBody(GameObject root, Transform model)
    {
        var rootMf = root.GetComponent<MeshFilter>();
        var rootMr = root.GetComponent<MeshRenderer>();
        if (rootMf == null || rootMf.sharedMesh == null) return;

        var body = new GameObject("Body", typeof(MeshFilter), typeof(MeshRenderer));
        body.transform.SetParent(model, false);
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.identity;
        body.transform.localScale = Vector3.one;
        body.GetComponent<MeshFilter>().sharedMesh = rootMf.sharedMesh;

        if (rootMr != null)
        {
            var bmr = body.GetComponent<MeshRenderer>();
            bmr.sharedMaterials = rootMr.sharedMaterials;
            bmr.shadowCastingMode = rootMr.shadowCastingMode;
            bmr.receiveShadows = rootMr.receiveShadows;
            Object.DestroyImmediate(rootMr);
        }
        Object.DestroyImmediate(rootMf);
    }

    static void FlattenWingNormalsUp(GameObject root, string partName, string newMeshName)
    {
        var t = FindDeep(root.transform, partName);
        if (t == null) return;
        var mf = t.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return;

        var src = mf.sharedMesh;
        var copy = Object.Instantiate(src);
        copy.name = newMeshName;

        // Model kökü -90° X dönüşlü olduğundan lokal +Z dünya +Y'ye denk gelir.
        // Kanat yüzeyi XZ düzleminde: normalin lokal z bileşenini pozitif yap.
        var normals = copy.normals;
        float avgZ = 0f;
        for (int i = 0; i < normals.Length; i++) avgZ += normals[i].z;
        if (avgZ < 0f)
        {
            for (int i = 0; i < normals.Length; i++) normals[i] = -normals[i];
            copy.normals = normals;
        }
        copy.RecalculateBounds();

        if (AssetDatabase.IsValidFolder(BakedDir) == false)
            AssetDatabase.CreateFolder(PackDir, "Baked");
        if (AssetDatabase.IsValidFolder(BakedDir + "/Meshes") == false)
            AssetDatabase.CreateFolder(BakedDir, "Meshes");
        string path = BakedDir + "/Meshes/" + newMeshName + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(copy, path);

        mf.sharedMesh = copy;
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var r = FindDeep(t.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }
}
