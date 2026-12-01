
using UnityEngine;
using static ResourcePieceVisualDefinition;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ResourcePieceVisualGenerator : MonoBehaviour
{
    [Header("Visual Definition")]
    [SerializeField]
    private ResourcePieceVisualDefinition definition;

    [Header("Preview")]
    [SerializeField, Min(0)]
    private int variantIndex = 0;

    private Mesh generatedMesh;

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
    }

    private void Start()
    {
        // Runtime generation is temporary for preview/testing.
        // Final pickup prefabs will use baked meshes.
        if (Application.isPlaying)
            Generate();
    }

    [ContextMenu("Generate Piece Visual")]
    public void Generate()
    {
        if (definition == null)
        {
            Debug.LogWarning(
                "ResourcePieceVisualGenerator: Definition missing.",
                this
            );
            return;
        }

        if (definition.VisualSource !=
            ResourceVisualSource.Procedural)
        {
            Debug.LogWarning(
                "This definition uses a prefab, not procedural geometry.",
                this
            );
            return;
        }

        if (definition.Material == null)
        {
            Debug.LogWarning(
                "ResourcePieceVisualGenerator: Material missing.",
                this
            );
            return;
        }

        int count = Mathf.Max(1, definition.VariantCount);
        int index = Mathf.Clamp(variantIndex, 0, count - 1);

        Mesh mesh = ResourcePieceMeshFactory.Build(
            definition,
            index
        );

        if (mesh == null)
            return;


        if (meshFilter == null)
            meshFilter = GetComponent<MeshFilter>();

        if (meshRenderer == null)
            meshRenderer = GetComponent<MeshRenderer>();

        Mesh oldMesh = generatedMesh;

        generatedMesh = mesh;

        meshFilter.sharedMesh = generatedMesh;
        if (definition.Shape == ResourcePieceShape.Log)
        {
            if (definition.SecondaryMaterial == null)
            {
                Debug.LogWarning(
                    "Log visual requires a secondary material.",
                    this
                );
            }

            meshRenderer.sharedMaterials = new Material[]
            {
        definition.Material,
        definition.SecondaryMaterial != null
            ? definition.SecondaryMaterial
            : definition.Material
            };
        }
        else
        {
            meshRenderer.sharedMaterials = new Material[]
            {
        definition.Material
            };
        }

        if (oldMesh != null)
        {
            if (Application.isPlaying)
                Destroy(oldMesh);
            else
                DestroyImmediate(oldMesh);
        }

        Debug.Log(
            $"Generated {mesh.name} | Variant Index: {index}",
            this
        );
    }

    private void OnDestroy()
    {
        if (generatedMesh == null)
            return;

        if (meshFilter != null &&
            meshFilter.sharedMesh == generatedMesh)
        {
            meshFilter.sharedMesh = null;
        }

        if (Application.isPlaying)
            Destroy(generatedMesh);
        else
            DestroyImmediate(generatedMesh);
    }
}
