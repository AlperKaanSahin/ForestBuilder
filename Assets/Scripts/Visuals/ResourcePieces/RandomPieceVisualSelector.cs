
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
    public int VariantIndex { get; private set; } = -1;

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
        Vector3 scale = transform.localScale;
        if (randomizeScale)
            scale = Vector3.one * Random.Range(Mathf.Min(scaleRange.x, scaleRange.y), Mathf.Max(scaleRange.x, scaleRange.y));

        ApplyVariant(index, scale);
    }

    public void ApplyVariant(int index, Vector3 scale)
    {
        if (meshVariants == null || index < 0 || index >= meshVariants.Length)
            return;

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
        VariantIndex = index;
        transform.localScale = scale;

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

        ResourcePiece piece = GetComponentInParent<ResourcePiece>();
        if (piece != null && piece.TryGetComponent(out BoxCollider collider))
            FitDropCollider(collider, selectedMesh.bounds);
    }

    private void FitDropCollider(BoxCollider collider, Bounds meshBounds)
    {
        Matrix4x4 visualToCollider =
            collider.transform.worldToLocalMatrix * transform.localToWorldMatrix;
        Bounds colliderBounds = new Bounds(
            visualToCollider.MultiplyPoint3x4(meshBounds.center), Vector3.zero);

        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = meshBounds.center + Vector3.Scale(meshBounds.extents, new Vector3(
                (i & 1) == 0 ? -1f : 1f,
                (i & 2) == 0 ? -1f : 1f,
                (i & 4) == 0 ? -1f : 1f));
            colliderBounds.Encapsulate(visualToCollider.MultiplyPoint3x4(corner));
        }

        collider.center = colliderBounds.center;
        collider.size = colliderBounds.size;
    }
}
