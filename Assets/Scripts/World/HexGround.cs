using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshCollider))]
public class HexGround : MonoBehaviour
{
    [SerializeField] private Region region;

    private MeshFilter meshFilter;
    private MeshCollider meshCollider;

    private void Awake()
    {
        GenerateMesh();
    }

    private void OnValidate()
    {
        GenerateMesh();
    }

    private void GenerateMesh()
    {
        if (region == null)
            return;

        meshFilter = GetComponent<MeshFilter>();
        meshCollider = GetComponent<MeshCollider>();

        if (meshFilter == null || meshCollider == null)
            return;

        float radius = region.Radius;

        Vector3[] vertices = new Vector3[7];
        Vector2[] uv = new Vector2[7];
        int[] triangles = new int[18];

        vertices[0] = Vector3.zero;
        uv[0] = new Vector2(0.5f, 0.5f);

        for (int i = 0; i < 6; i++)
        {
            float angle = Mathf.Deg2Rad * (60f * i);

            vertices[i + 1] = new Vector3(
                Mathf.Cos(angle) * radius,
                0f,
                Mathf.Sin(angle) * radius
            );
            uv[i + 1] = new Vector2(
                0.5f + 0.5f * Mathf.Cos(angle),
                0.5f + 0.5f * Mathf.Sin(angle)
            );
        }

        for (int i = 0; i < 6; i++)
        {
            int triangleIndex = i * 3;

            triangles[triangleIndex] = 0;
            triangles[triangleIndex + 1] = ((i + 1) % 6) + 1;
            triangles[triangleIndex + 2] = i + 1;
        }

        Mesh mesh = new Mesh
        {
            name = "Hex Ground"
        };

        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        meshFilter.sharedMesh = mesh;
        meshCollider.sharedMesh = mesh;
    }
    public void ApplyBiomeMaterial(BiomeDefinition biome)
    {
        if (biome == null || biome.GroundMaterial == null)
        {
            Debug.LogWarning(
                "HexGround: Biome or ground material is missing.",
                this
            );
            return;
        }

        MeshRenderer groundRenderer = GetComponent<MeshRenderer>();

        if (groundRenderer == null)
            return;

        groundRenderer.sharedMaterial = biome.GroundMaterial;
    }
}
