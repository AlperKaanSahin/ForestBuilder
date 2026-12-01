
using System;
using UnityEditor;
using UnityEngine;
using static ResourcePieceVisualDefinition;

public static class ResourcePieceMeshBaker
{
    private const string OutputRoot =
        "Assets/Art/Meshes/ResourcePieces";

    [MenuItem("Tools/Forest Builder/Bake Resource Piece Variants")]
    private static void BakeSelected()
    {
        int bakedCount = 0;

        foreach (UnityEngine.Object selected in Selection.objects)
        {
            if (selected is not ResourcePieceVisualDefinition definition)
                continue;

            if (definition.VisualSource !=
                ResourceVisualSource.Procedural)
                continue;

            if (definition.Material == null)
            {
                Debug.LogWarning(
                    $"Missing material: {definition.name}"
                );
                continue;
            }

            string folder = $"{OutputRoot}/{definition.name}";
            EnsureFolder(folder);

            for (int i = 0; i < definition.VariantCount; i++)
            {
                Mesh generatedMesh = null;

                try
                {
                    generatedMesh = ResourcePieceMeshFactory.Build(
                        definition, i
                    );

                    string path =
                        $"{folder}/{generatedMesh.name}.asset";

                    Mesh existingMesh =
                        AssetDatabase.LoadAssetAtPath<Mesh>(path);

                    if (existingMesh != null)
                    {
                        EditorUtility.CopySerialized(
                            generatedMesh, existingMesh
                        );

                        EditorUtility.SetDirty(existingMesh);
                        UnityEngine.Object.DestroyImmediate(
                            generatedMesh
                        );
                        generatedMesh = null;
                    }
                    else
                    {
                        AssetDatabase.CreateAsset(
                            generatedMesh, path
                        );

                        generatedMesh = null;
                    }

                    bakedCount++;
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
                finally
                {
                    if (generatedMesh != null)
                    {
                        UnityEngine.Object.DestroyImmediate(
                            generatedMesh
                        );
                    }
                }
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"Resource piece baking complete. " +
            $"{bakedCount} mesh variants saved."
        );
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];

        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";

            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);

            current = next;
        }
    }

    [MenuItem(
        "Tools/Forest Builder/Bake Resource Piece Variants",
        true
    )]
    private static bool ValidateBake()
    {
        foreach (UnityEngine.Object selected in Selection.objects)
        {
            if (selected is ResourcePieceVisualDefinition)
                return true;
        }

        return false;
    }
}
