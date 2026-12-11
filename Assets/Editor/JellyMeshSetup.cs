using UnityEditor;
using UnityEngine;

// Swaps the jelly prefabs' default cubes for the rounded meshes made by Tools/Blender/make_jelly_meshes.py.
public static class JellyMeshSetup {
    private static readonly string[] Names = { "Jelly_1x1", "Jelly_1x2_H", "Jelly_2x1_V", "Jelly_2x2" };

    [MenuItem("Tools/Jelly/Apply Rounded Meshes")]
    public static void Apply() {
        foreach (string name in Names) {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/Models/Jelly/{name}.fbx");
            if (mesh == null) {
                Debug.LogError($"[JellyMeshSetup] Missing mesh for {name}");
                continue;
            }

            string prefabPath = $"Assets/Prefabs/Jellies/{name}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            root.GetComponent<MeshFilter>().sharedMesh = mesh;
            root.transform.localScale = Vector3.one;

            BoxCollider col = root.GetComponent<BoxCollider>();
            if (col != null) {
                col.center = mesh.bounds.center;
                col.size = mesh.bounds.size;
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[JellyMeshSetup] {name}: bounds {mesh.bounds.size}");
        }
        AssetDatabase.SaveAssets();
    }
}
