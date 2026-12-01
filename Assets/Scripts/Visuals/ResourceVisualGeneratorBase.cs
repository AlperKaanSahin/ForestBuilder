using UnityEngine;
using UnityEngine.Serialization;

public abstract class ResourceVisualGeneratorBase : MonoBehaviour
{
    [Header("References")]
    [SerializeField] protected MeshFilter rockMeshFilter;

    [FormerlySerializedAs("oreMaterial")]
    [FormerlySerializedAs("crystalMaterial")]
    [SerializeField] protected Material resourceMaterial;

    [Header("Distribution")]
    [FormerlySerializedAs("depositGroups")]
    [SerializeField, Min(1)] protected int groupCount = 3;

    [FormerlySerializedAs("facesPerGroup")]
    [SerializeField, Min(1)] protected int elementsPerGroup = 5;

    [Header("Dimensions")]
    [SerializeField] protected Vector2 sizeRange = new(0.04f, 0.40f);
    [SerializeField] protected Vector2 heightRange = new(0.01f, 0.06f);

    [Header("Surface Placement")]
    [SerializeField] protected float surfaceOffset = 0.012f;
    [SerializeField] protected float minimumSurfaceUp = -0.15f;

    [Header("Randomization")]
    [SerializeField] protected int seed = 42;

    protected bool HasValidReferences()
    {
        return rockMeshFilter != null &&
               rockMeshFilter.sharedMesh != null &&
               resourceMaterial != null;
    }

    protected float RandomRange(System.Random random, Vector2 range)
    {
        return Mathf.Lerp(
            Mathf.Min(range.x, range.y),
            Mathf.Max(range.x, range.y),
            (float)random.NextDouble()
        );
    }
}