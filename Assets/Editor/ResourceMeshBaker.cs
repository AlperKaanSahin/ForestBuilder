
using System;
using UnityEditor;
using UnityEngine;

public static class ResourceMeshBaker
{
    private const string MeshRoot =
        "Assets/Art/Meshes/Resources";

    private const string PrefabRoot =
        "Assets/Prefabs/Resources";

    [MenuItem("Tools/Forest Builder/Bake Selected Resource")]
    public static void BakeSelectedResource()
    {
        GameObject source = Selection.activeGameObject;

        if (source == null)
        {
            Debug.LogWarning("Select a resource root GameObject.");
            return;
        }

        string resourceName = GetResourceName(source.name);

        if (string.IsNullOrEmpty(resourceName))
        {
            Debug.LogError(
                "Select CopperOreVisual, IronOreVisual, " +
                "GoldOreVisual or CrystalOreVisual."
            );
            return;
        }

        Transform rock = source.transform.Find(
            "ProceduralRockBody"
        );

        string depositName = resourceName == "Crystal"
            ? "CrystalClusters"
            : "OreDeposits";

        Transform deposits = source.transform.Find(
            depositName
        );

        if (rock == null || deposits == null)
        {
            Debug.LogError(
                $"Missing ProceduralRockBody or {depositName}.",
                source
            );
            return;
        }

        MeshFilter rockFilter = rock.GetComponent<MeshFilter>();
        MeshFilter depositFilter = deposits.GetComponent<MeshFilter>();

        if (rockFilter == null ||
            depositFilter == null ||
            rockFilter.sharedMesh == null ||
            depositFilter.sharedMesh == null)
        {
            Debug.LogError(
                "Generate the rock and resource meshes before baking.",
                source
            );
            return;
        }

        string meshFolder = $"{MeshRoot}/{resourceName}";

        EnsureFolder(meshFolder);
        EnsureFolder(PrefabRoot);

        // Work on a temporary copy, not the editable scene model.
        GameObject copy = null;

        try
        {
            copy = UnityEngine.Object.Instantiate(source);
            copy.name = $"{resourceName}Ore";

            MeshFilter[] meshFilters =
                copy.GetComponentsInChildren<MeshFilter>(true);

            foreach (MeshFilter filter in meshFilters)
            {
                if (filter.sharedMesh == null)
                    continue;

                Mesh bakedMesh = UnityEngine.Object.Instantiate(
                    filter.sharedMesh
                );

                string suffix = filter.gameObject.name ==
                                "ProceduralRockBody"
                    ? "Rock"
                    : "Resource";

                bakedMesh.name =
                    $"{resourceName}_{suffix}_Mesh";

                string meshPath =
                    $"{meshFolder}/{bakedMesh.name}.asset";

                meshPath =
                    AssetDatabase.GenerateUniqueAssetPath(meshPath);

                AssetDatabase.CreateAsset(
                    bakedMesh,
                    meshPath
                );

                filter.sharedMesh = bakedMesh;
            }

            // Remove procedural generation scripts from the copy.
            RemoveGenerator<LowPolyRockMesh>(copy);
            RemoveGenerator<OreVisualGenerator>(copy);
            RemoveGenerator<CrystalVisualGenerator>(copy);

            string prefabFolder = $"{PrefabRoot}/{resourceName}";

            EnsureFolder(prefabFolder);

            string prefabPath =
                $"{prefabFolder}/{resourceName}Ore.prefab";

            prefabPath =
                AssetDatabase.GenerateUniqueAssetPath(prefabPath);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(
                copy,
                prefabPath
            );

            if (prefab == null)
            {
                throw new Exception(
                    "PrefabUtility failed to save the prefab."
                );
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = prefab;

            Debug.Log(
                $"Resource baked successfully: {prefabPath}"
            );

            EditorUtility.DisplayDialog(
                "Resource Baking Complete",
                $"{resourceName} meshes and prefab saved.",
                "OK"
            );
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            if (copy != null)
                UnityEngine.Object.DestroyImmediate(copy);
        }
    }

    private static string GetResourceName(string objectName)
    {
        if (objectName.StartsWith("Copper"))
            return "Copper";

        if (objectName.StartsWith("Iron"))
            return "Iron";

        if (objectName.StartsWith("Gold"))
            return "Gold";

        if (objectName.StartsWith("Crystal"))
            return "Crystal";

        return null;
    }

    private static void RemoveGenerator<T>(GameObject root)
        where T : Component
    {
        T[] generators =
            root.GetComponentsInChildren<T>(true);

        foreach (T generator in generators)
        {
            UnityEngine.Object.DestroyImmediate(generator);
        }
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');

        string current = parts[0];

        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";

            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(
                    current,
                    parts[i]
                );
            }

            current = next;
        }
    }

    [MenuItem(
        "Tools/Forest Builder/Bake Selected Resource",
        true
    )]
    private static bool ValidateBake()
    {
        return Selection.activeGameObject != null;
    }
}
