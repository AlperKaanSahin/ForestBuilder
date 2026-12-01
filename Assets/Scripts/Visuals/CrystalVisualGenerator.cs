
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class CrystalVisualGenerator : ResourceVisualGeneratorBase
{
    [Header("Crystal Geometry")]
    [SerializeField, Range(3, 10)]
    private int minSides = 5;

    [SerializeField, Range(3, 10)]
    private int maxSides = 7;

    [SerializeField, Range(0f, 0.8f)]
    private float maxTilt = 0.35f;

    [SerializeField, Range(0f, 0.15f)]
    private float embeddedDepth = 0.06f;

    [Header("Crystal Clustering")]
    [SerializeField, Range(0f, 1f)]
    private float clusterSpread = 0.65f;

    [SerializeField, Range(0.1f, 1f)]
    private float satelliteHeightMultiplier = 0.55f;

    [SerializeField, Range(0.1f, 1f)]
    private float satelliteRadiusMultiplier = 0.7f;

    private Mesh generatedMesh;
    private MeshFilter crystalMeshFilter;
    private MeshRenderer crystalMeshRenderer;

    private struct SurfaceFace
    {
        public Vector3 a;
        public Vector3 b;
        public Vector3 c;
        public Vector3 center;
        public Vector3 normal;
        public float area;
    }

    private void Start()
    {
        Generate();
    }

    [ContextMenu("Generate Crystals")]
    public void Generate()
    {
        if (!HasValidReferences())
        {
            Debug.LogWarning(
                "CrystalVisualGenerator: Missing references.",
                this
            );
            return;
        }

        List<SurfaceFace> faces = ReadSurfaceFaces();

        if (faces.Count == 0)
        {
            Debug.LogWarning(
                "CrystalVisualGenerator: No valid rock faces.",
                this
            );
            return;
        }

        System.Random random = new(seed);

        List<Vector3> vertices = new();
        List<int> triangles = new();

        List<int> anchors = SelectClusterAnchors(
            faces,
            Mathf.Min(groupCount, faces.Count),
            random
        );

        int crystalTotal = 0;

        foreach (int anchorIndex in anchors)
        {
            SurfaceFace face = faces[anchorIndex];

            Vector3 clusterCenter = RandomPointOnFace(
                face,
                random
            );

            int count = Mathf.Max(1, elementsPerGroup);

            for (int i = 0; i < count; i++)
            {
                bool isMainCrystal = i == 0;

                Vector3 position = clusterCenter;

                if (!isMainCrystal)
                {
                    Vector3 randomPosition =
                        RandomPointOnFace(face, random);

                    position = Vector3.Lerp(
                        clusterCenter,
                        randomPosition,
                        clusterSpread
                    );
                }

                float height = RandomRange(
                    random,
                    heightRange
                );

                float radius = RandomRange(
                    random,
                    sizeRange
                );

                if (isMainCrystal)
                {
                    height = Mathf.Max(
                        height,
                        Mathf.Max(
                            heightRange.x,
                            heightRange.y
                        ) * 0.8f
                    );
                }
                else
                {
                    height *= satelliteHeightMultiplier;
                    radius *= satelliteRadiusMultiplier;
                }

                AddCrystal(
                    position,
                    face.normal,
                    height,
                    radius,
                    random,
                    vertices,
                    triangles
                );

                crystalTotal++;
            }
        }

        CreateMesh(vertices, triangles);

        Debug.Log(
            $"Generated {crystalTotal} crystals " +
            $"in {anchors.Count} clusters.",
            this
        );
    }

    private List<SurfaceFace> ReadSurfaceFaces()
    {
        Mesh rockMesh = rockMeshFilter.sharedMesh;

        Vector3[] vertices = rockMesh.vertices;
        int[] triangles = rockMesh.triangles;

        List<SurfaceFace> faces = new();

        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 a = ConvertToLocal(
                vertices[triangles[i]]
            );

            Vector3 b = ConvertToLocal(
                vertices[triangles[i + 1]]
            );

            Vector3 c = ConvertToLocal(
                vertices[triangles[i + 2]]
            );

            Vector3 cross = Vector3.Cross(
                b - a,
                c - a
            );

            float area = cross.magnitude * 0.5f;

            if (area < 0.0001f)
                continue;

            Vector3 normal = cross.normalized;

            if (normal.y < minimumSurfaceUp)
                continue;

            faces.Add(new SurfaceFace
            {
                a = a,
                b = b,
                c = c,
                center = (a + b + c) / 3f,
                normal = normal,
                area = area
            });
        }

        return faces;
    }

    private Vector3 ConvertToLocal(Vector3 rockVertex)
    {
        Vector3 worldPosition =
            rockMeshFilter.transform.TransformPoint(
                rockVertex
            );

        return transform.InverseTransformPoint(
            worldPosition
        );
    }

    private List<int> SelectClusterAnchors(
        List<SurfaceFace> faces,
        int count,
        System.Random random)
    {
        List<int> anchors = new();

        if (count <= 0)
            return anchors;

        // Start on a random face.
        anchors.Add(SelectRandomFaceIndex(faces, random));

        // Spread subsequent groups across different rock faces.
        while (anchors.Count < count)
        {
            int bestIndex = -1;
            float bestDistance = float.MinValue;

            for (int i = 0; i < faces.Count; i++)
            {
                if (anchors.Contains(i))
                    continue;

                float minimumDistance = float.MaxValue;

                foreach (int anchor in anchors)
                {
                    float distance = (
                        faces[i].center -
                        faces[anchor].center
                    ).sqrMagnitude;

                    minimumDistance = Mathf.Min(
                        minimumDistance,
                        distance
                    );
                }

                if (minimumDistance > bestDistance)
                {
                    bestDistance = minimumDistance;
                    bestIndex = i;
                }
            }

            if (bestIndex < 0)
                break;

            anchors.Add(bestIndex);
        }

        return anchors;
    }

    private int SelectRandomFaceIndex(
        List<SurfaceFace> faces,
        System.Random random)
    {
        float totalArea = 0f;

        foreach (SurfaceFace face in faces)
            totalArea += face.area;

        double roll = random.NextDouble() * totalArea;

        for (int i = 0; i < faces.Count; i++)
        {
            roll -= faces[i].area;

            if (roll <= 0)
                return i;
        }

        return faces.Count - 1;
    }

    private Vector3 RandomPointOnFace(
        SurfaceFace face,
        System.Random random)
    {
        float u = Mathf.Sqrt(
            (float)random.NextDouble()
        );

        float v = (float)random.NextDouble();

        return
            (1f - u) * face.a +
            u * (1f - v) * face.b +
            u * v * face.c;
    }

    private void AddCrystal(
        Vector3 position,
        Vector3 surfaceNormal,
        float height,
        float radius,
        System.Random random,
        List<Vector3> vertices,
        List<int> triangles)
    {
        int sides = random.Next(
            Mathf.Min(minSides, maxSides),
            Mathf.Max(minSides, maxSides) + 1
        );

        Vector3 tangent = Vector3.Cross(
            surfaceNormal,
            Vector3.up
        );

        if (tangent.sqrMagnitude < 0.001f)
        {
            tangent = Vector3.Cross(
                surfaceNormal,
                Vector3.forward
            );
        }

        tangent.Normalize();

        Vector3 bitangent = Vector3.Cross(
            surfaceNormal,
            tangent
        ).normalized;

        float tiltX = RandomBetween(
            random, -maxTilt, maxTilt
        );

        float tiltZ = RandomBetween(
            random, -maxTilt, maxTilt
        );

        Vector3 direction = (
            surfaceNormal +
            tangent * tiltX +
            bitangent * tiltZ
        ).normalized;

        Vector3 axisX = Vector3.Cross(
            direction,
            bitangent
        ).normalized;

        Vector3 axisY = Vector3.Cross(
            direction,
            axisX
        ).normalized;

        Vector3 baseCenter =
            position +
            surfaceNormal * surfaceOffset -
            surfaceNormal * embeddedDepth;

        Vector3 shoulderCenter =
            baseCenter + direction * height * 0.7f;

        Vector3 tip =
            baseCenter + direction * height;

        float rotation = RandomBetween(
            random,
            0f,
            Mathf.PI * 2f
        );

        for (int i = 0; i < sides; i++)
        {
            float angleA =
                rotation + i * Mathf.PI * 2f / sides;

            float angleB =
                rotation + (i + 1) * Mathf.PI * 2f / sides;

            Vector3 radialA =
                axisX * Mathf.Cos(angleA) +
                axisY * Mathf.Sin(angleA);

            Vector3 radialB =
                axisX * Mathf.Cos(angleB) +
                axisY * Mathf.Sin(angleB);

            Vector3 bottomA =
                baseCenter + radialA * radius;

            Vector3 bottomB =
                baseCenter + radialB * radius;

            Vector3 upperA =
                shoulderCenter + radialA * radius * 0.72f;

            Vector3 upperB =
                shoulderCenter + radialB * radius * 0.72f;

            AddTriangle(
                vertices, triangles,
                bottomA, bottomB, upperB
            );

            AddTriangle(
                vertices, triangles,
                bottomA, upperB, upperA
            );

            AddTriangle(
                vertices, triangles,
                upperA, upperB, tip
            );
        }
    }

    private void AddTriangle(
        List<Vector3> vertices,
        List<int> triangles,
        Vector3 a,
        Vector3 b,
        Vector3 c)
    {
        int start = vertices.Count;

        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);

        triangles.Add(start);
        triangles.Add(start + 1);
        triangles.Add(start + 2);
    }

    private float RandomBetween(
        System.Random random,
        float min,
        float max)
    {
        return Mathf.Lerp(
            min,
            max,
            (float)random.NextDouble()
        );
    }

    private void CreateMesh(
        List<Vector3> vertices,
        List<int> triangles)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Generated Crystal Mesh";

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        crystalMeshFilter = GetComponent<MeshFilter>();
        crystalMeshRenderer = GetComponent<MeshRenderer>();

        Mesh previousMesh = generatedMesh;

        generatedMesh = mesh;

        crystalMeshFilter.sharedMesh = generatedMesh;
        crystalMeshRenderer.sharedMaterial = resourceMaterial;

        if (previousMesh != null)
        {
            if (Application.isPlaying)
                Destroy(previousMesh);
            else
                DestroyImmediate(previousMesh);
        }
    }

    private void OnDestroy()
    {
        if (generatedMesh == null)
            return;

        if (crystalMeshFilter != null &&
            crystalMeshFilter.sharedMesh == generatedMesh)
        {
            crystalMeshFilter.sharedMesh = null;
        }

        if (Application.isPlaying)
            Destroy(generatedMesh);
        else
            DestroyImmediate(generatedMesh);
    }
}
