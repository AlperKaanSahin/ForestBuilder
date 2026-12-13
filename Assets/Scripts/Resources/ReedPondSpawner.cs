using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public sealed class ReedPondSpawner : MonoBehaviour, IClusterResourceSource
{
    [System.Serializable]
    private struct PondShape
    {
        public Mesh mesh;
        public Vector3[] shorelinePoints;
    }

    [SerializeField] private CropResource reedPrefab;
    [SerializeField] private PondShape[] shapes;

    public void CollectResources(System.Action<ResourceDefinition> add)
    {
        add(reedPrefab != null ? reedPrefab.Resource : null);
    }

    public void Spawn(SeededRandom random, int variant)
    {
        PondShape shape = shapes[variant % shapes.Length];
        GetComponent<MeshFilter>().sharedMesh = shape.mesh;
        transform.localRotation = Quaternion.Euler(0f, random.Range(0, 6) * 60f, 0f);
        // The cut stems baked into the bank mark the base of each harvestable plant.
        foreach (Vector3 point in shape.shorelinePoints)
        {
            CropResource reed = Instantiate(reedPrefab, transform);
            reed.transform.SetLocalPositionAndRotation(point, Quaternion.Euler(0f, random.Range(0f, 360f), 0f));
            reed.Initialize(random);
        }
    }
}
