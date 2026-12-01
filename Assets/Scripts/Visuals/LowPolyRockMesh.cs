
using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class LowPolyRockMesh : MonoBehaviour
{
    [Header("Rock Dimensions")]
    [SerializeField, Min(0.1f)] private float width = 1.6f;
    [SerializeField, Min(0.1f)] private float height = 1.3f;
    [SerializeField, Min(0.1f)] private float depth = 1.4f;

    [Header("Rock Shape")]
    [SerializeField, Range(0f, 0.35f)]
    private float irregularity = 0.12f;

    [SerializeField, Range(0f, 1f)]
    private float bottomFlatness = 0.8f;

    [SerializeField] private int seed = 42;

    private Mesh generatedMesh;

    private void Start()
    {
        Generate();
    }

    [ContextMenu("Generate Rock")]
    public void Generate()
    {
        List<Vector3> vertices = new();
        List<int> triangles = new();

        CreateIcosphere(vertices, triangles);
        ApplyIrregularity(vertices);
        ShapeRock(vertices);
        ApplyFlatShading(vertices, triangles);
    }

    private void CreateIcosphere(
        List<Vector3> vertices,
        List<int> triangles)
    {
        float t = (1f + Mathf.Sqrt(5f)) / 2f;

        vertices.AddRange(new[]
        {
            new Vector3(-1,  t,  0),
            new Vector3( 1,  t,  0),
            new Vector3(-1, -t,  0),
            new Vector3( 1, -t,  0),

            new Vector3( 0, -1,  t),
            new Vector3( 0,  1,  t),
            new Vector3( 0, -1, -t),
            new Vector3( 0,  1, -t),

            new Vector3( t,  0, -1),
            new Vector3( t,  0,  1),
            new Vector3(-t,  0, -1),
            new Vector3(-t,  0,  1)
        });

        for (int i = 0; i < vertices.Count; i++)
            vertices[i] = vertices[i].normalized;

        int[] baseTriangles =
        {
            0,11,5,  0,5,1,   0,1,7,   0,7,10,  0,10,11,
            1,5,9,   5,11,4,  11,10,2, 10,7,6,  7,1,8,
            3,9,4,   3,4,2,   3,2,6,   3,6,8,   3,8,9,
            4,9,5,   2,4,11,  6,2,10,  8,6,7,   9,8,1
        };

        Dictionary<long, int> midpointCache = new();

        // Subdivide each triangle into four.
        for (int i = 0; i < baseTriangles.Length; i += 3)
        {
            int a = baseTriangles[i];
            int b = baseTriangles[i + 1];
            int c = baseTriangles[i + 2];

            int ab = GetMidpoint(a, b, vertices, midpointCache);
            int bc = GetMidpoint(b, c, vertices, midpointCache);
            int ca = GetMidpoint(c, a, vertices, midpointCache);

            triangles.AddRange(new[]
            {
                a, ab, ca,
                b, bc, ab,
                c, ca, bc,
                ab, bc, ca
            });
        }
    }

    private int GetMidpoint(
        int a,
        int b,
        List<Vector3> vertices,
        Dictionary<long, int> cache)
    {
        int min = Mathf.Min(a, b);
        int max = Mathf.Max(a, b);

        long key = ((long)min << 32) | (uint)max;

        if (cache.TryGetValue(key, out int existing))
            return existing;

        Vector3 midpoint =
            (vertices[a] + vertices[b]).normalized;

        int index = vertices.Count;
        vertices.Add(midpoint);
        cache.Add(key, index);

        return index;
    }

    private void ApplyIrregularity(List<Vector3> vertices)
    {
        System.Random random = new(seed);

        for (int i = 0; i < vertices.Count; i++)
        {
            float variation =
                (float)random.NextDouble() * 2f - 1f;

            float radius = 1f + variation * irregularity;

            vertices[i] *= radius;
        }
    }

    private void ShapeRock(List<Vector3> vertices)
    {
        float bottomLimit = -0.65f;
        float lowestY = float.MaxValue;

        for (int i = 0; i < vertices.Count; i++)
        {
            Vector3 vertex = vertices[i];

            // Partially flatten the bottom.
            if (vertex.y < bottomLimit)
            {
                vertex.y = Mathf.Lerp(
                    vertex.y,
                    bottomLimit,
                    bottomFlatness
                );
            }

            vertex = Vector3.Scale(
                vertex,
                new Vector3(width * 0.5f,
                            height * 0.5f,
                            depth * 0.5f)
            );

            vertices[i] = vertex;
            lowestY = Mathf.Min(lowestY, vertex.y);
        }

        // Place the lowest point at local Y = 0.
        for (int i = 0; i < vertices.Count; i++)
        {
            Vector3 vertex = vertices[i];
            vertex.y -= lowestY;
            vertices[i] = vertex;
        }
    }

    private void ApplyFlatShading(
        List<Vector3> vertices,
        List<int> triangles)
    {
        Vector3[] flatVertices = new Vector3[triangles.Count];
        int[] flatTriangles = new int[triangles.Count];

        for (int i = 0; i < triangles.Count; i++)
        {
            flatVertices[i] = vertices[triangles[i]];
            flatTriangles[i] = i;
        }

        Mesh mesh = new Mesh();
        mesh.name = "Generated Low Poly Rock";
        mesh.vertices = flatVertices;
        mesh.triangles = flatTriangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        MeshFilter filter = GetComponent<MeshFilter>();

        if (generatedMesh != null)
        {
            filter.sharedMesh = null;

            if (Application.isPlaying)
                Destroy(generatedMesh);
            else
                DestroyImmediate(generatedMesh);
        }

        generatedMesh = mesh;
        filter.sharedMesh = generatedMesh;
    }

    private void OnDestroy()
    {
        if (generatedMesh == null)
            return;

        MeshFilter filter = GetComponent<MeshFilter>();

        if (filter != null && filter.sharedMesh == generatedMesh)
            filter.sharedMesh = null;

        if (Application.isPlaying)
            Destroy(generatedMesh);
        else
            DestroyImmediate(generatedMesh);
    }
}
