
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class RandomPieceVisualSelector : MonoBehaviour
{
    [Header("Baked Mesh Variants")]
    [SerializeField] private Mesh[] meshVariants;

    [Header("Materials")]
    [SerializeField] private Material primaryMaterial;
    [SerializeField] private Material secondaryMaterial;

    [Header("Random Scale")]
    [SerializeField] private bool randomizeScale = true;

    [SerializeField]
    private Vector2 scaleRange =
        new Vector2(0.9f, 1.1f);

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        SelectRandomVariant();
    }

    public void SelectRandomVariant()
    {
        if (meshVariants == null || meshVariants.Length == 0)
        {
            Debug.LogWarning(
                $"No mesh variants assigned on {gameObject.name}.",
                this
            );
            return;
        }

        int index = Random.Range(0, meshVariants.Length);

        Mesh selectedMesh = meshVariants[index];

        if (selectedMesh == null)
        {
            Debug.LogWarning(
                $"Mesh variant {index} is missing.",
                this
            );
            return;
        }

        meshFilter.sharedMesh = selectedMesh;

        if (primaryMaterial != null)
        {
            if (selectedMesh.subMeshCount > 1)
            {
                meshRenderer.sharedMaterials = new Material[]
                {
                    primaryMaterial,
                    secondaryMaterial != null
                        ? secondaryMaterial
                        : primaryMaterial
                };
            }
            else
            {
                meshRenderer.sharedMaterials = new Material[]
                {
                    primaryMaterial
                };
            }
        }

        if (randomizeScale)
        {
            float scale = Random.Range(
                Mathf.Min(scaleRange.x, scaleRange.y),
                Mathf.Max(scaleRange.x, scaleRange.y)
            );

            transform.localScale = Vector3.one * scale;
        }
    }
}
    