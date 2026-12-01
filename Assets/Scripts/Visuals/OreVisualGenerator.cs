using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class OreVisualGenerator : ResourceVisualGeneratorBase
{
    [Header("Ore - Size Distribution")]
    [SerializeField, Range(0f, 1f)]
    private float smallDepositChance = 0.5f;

    [SerializeField, Range(0f, 1f)]
    private float mediumDepositChance = 0.35f;

    [SerializeField]
    private Vector2 smallSizeRange = new(0.04f, 0.10f);

    [SerializeField]
    private Vector2 mediumSizeRange = new(0.10f, 0.20f);

    [SerializeField]
    private Vector2 largeSizeRange = new(0.20f, 0.40f);

    [Header("Ore - Geometry")]
    [SerializeField, Range(0f, 1f)]
    private float raisedDepositChance = 0.4f;

    private Mesh generatedMesh;
    private MeshFilter depositMeshFilter;
    private MeshRenderer depositRenderer;

    private struct Face
    {
        public Vector3 a;
        public Vector3 b;
        public Vector3 c;
        public Vector3 center;
        public Vector3 normal;
    }

    private enum DepositShape
    {
        Irregular,
        Rounded,
        Square
    }

    private void Start()
    {
        Generate();
    }

    [ContextMenu("Generate Ore Deposits")]
    public void Generate()
    {
        if (!HasValidReferences())
        {
            Debug.LogWarning(
                "OreVisualGenerator: Missing references.",
                this
            );
            return;
        }

        List<Face> faces = ReadRockFaces();

        if (faces.Count == 0)
            return;

        System.Random random = new(seed);

        bool[] selectedFaces =
            SelectDepositFaces(faces, random);

        BuildDepositMesh(faces, selectedFaces, random);
    }

    private List<Face> ReadRockFaces()
    {
        Mesh mesh = rockMeshFilter.sharedMesh;

        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;

        List<Face> faces = new();

        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 a = ToLocal(vertices[triangles[i]]);
            Vector3 b = ToLocal(vertices[triangles[i + 1]]);
            Vector3 c = ToLocal(vertices[triangles[i + 2]]);

            Vector3 normal =
                Vector3.Cross(b - a, c - a).normalized;

            if (normal.sqrMagnitude < 0.001f)
                continue;

            if (normal.y < minimumSurfaceUp)
                continue;

            faces.Add(new Face
            {
                a = a,
                b = b,
                c = c,
                center = (a + b + c) / 3f,
                normal = normal
            });
        }

        return faces;
    }

    private Vector3 ToLocal(Vector3 rockVertex)
    {
        Vector3 worldPosition =
            rockMeshFilter.transform.TransformPoint(rockVertex);

        return transform.InverseTransformPoint(worldPosition);
    }

    private bool[] SelectDepositFaces(
        List<Face> faces,
        System.Random random)
    {
        bool[] selected = new bool[faces.Count];

        List<int> validFaces = new();

        for (int i = 0; i < faces.Count; i++)
            validFaces.Add(i);

        if (validFaces.Count == 0)
            return selected;

        List<int> anchors = PickSpreadAnchors(
            faces,
            validFaces,
            Mathf.Min(groupCount, validFaces.Count),
            random
        );

        foreach (int anchorIndex in anchors)
        {
            List<int> candidates = new();

            foreach (int faceIndex in validFaces)
            {
                if (selected[faceIndex])
                    continue;

                float normalDot = Vector3.Dot(
                    faces[faceIndex].normal,
                    faces[anchorIndex].normal
                );

                if (normalDot < 0.1f)
                    continue;

                candidates.Add(faceIndex);
            }

            candidates.Sort((a, b) =>
            {
                float distA = (
                    faces[a].center -
                    faces[anchorIndex].center
                ).sqrMagnitude;

                float distB = (
                    faces[b].center -
                    faces[anchorIndex].center
                ).sqrMagnitude;

                return distA.CompareTo(distB);
            });

            int count = Mathf.Min(
                elementsPerGroup,
                candidates.Count
            );

            for (int i = 0; i < count; i++)
                selected[candidates[i]] = true;
        }

        return selected;
    }

    private List<int> PickSpreadAnchors(
        List<Face> faces,
        List<int> validFaces,
        int anchorCount,
        System.Random random)
    {
        List<int> anchors = new();

        if (validFaces.Count == 0)
            return anchors;

        int firstAnchor =
            validFaces[random.Next(validFaces.Count)];

        anchors.Add(firstAnchor);

        while (anchors.Count < anchorCount)
        {
            int bestCandidate = -1;
            float bestScore = float.MinValue;

            foreach (int candidate in validFaces)
            {
                if (anchors.Contains(candidate))
                    continue;

                float minimumScore = float.MaxValue;

                foreach (int anchor in anchors)
                {
                    float distance = Vector3.Distance(
                        faces[candidate].center,
                        faces[anchor].center
                    );

                    float normalDifference =
                        1f - Vector3.Dot(
                            faces[candidate].normal,
                            faces[anchor].normal
                        );

                    float score =
                        distance + normalDifference * 2f;

                    minimumScore = Mathf.Min(
                        minimumScore,
                        score
                    );
                }

                if (minimumScore > bestScore)
                {
                    bestScore = minimumScore;
                    bestCandidate = candidate;
                }
            }

            if (bestCandidate == -1)
                break;

            anchors.Add(bestCandidate);
        }

        return anchors;
    }

    private void BuildDepositMesh(
        List<Face> faces,
        bool[] selectedFaces,
        System.Random random)
    {
        List<Vector3> vertices = new();
        List<int> triangles = new();

        for (int i = 0; i < faces.Count; i++)
        {
            if (!selectedFaces[i])
                continue;

            DepositShape shape = ChooseShape(random);

            AddDeposit(
                faces[i],
                shape,
                random,
                vertices,
                triangles
            );
        }

        Mesh mesh = new Mesh();
        mesh.name = "Generated Ore Deposits";

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        depositMeshFilter = GetComponent<MeshFilter>();
        depositRenderer = GetComponent<MeshRenderer>();

        Mesh previousMesh = generatedMesh;

        generatedMesh = mesh;

        depositMeshFilter.sharedMesh = generatedMesh;
        depositRenderer.sharedMaterial = resourceMaterial;

        if (previousMesh != null)
        {
            if (Application.isPlaying)
                Destroy(previousMesh);
            else
                DestroyImmediate(previousMesh);
        }

        Debug.Log(
            $"Ore deposits generated: {triangles.Count / 3} triangles.",
            this
        );
    }

    private DepositShape ChooseShape(System.Random random)
    {
        double roll = random.NextDouble();

        if (roll < 0.5)
            return DepositShape.Irregular;

        if (roll < 0.8)
            return DepositShape.Rounded;

        return DepositShape.Square;
    }

    private float GetRandomDepositSize(
        System.Random random)
    {
        double roll = random.NextDouble();

        float smallChance =
            Mathf.Clamp01(smallDepositChance);

        float mediumChance = Mathf.Min(
            Mathf.Clamp01(mediumDepositChance),
            1f - smallChance
        );

        Vector2 range;

        if (roll < smallChance)
            range = smallSizeRange;
        else if (roll < smallChance + mediumChance)
            range = mediumSizeRange;
        else
            range = largeSizeRange;

        float requestedSize = RandomRange(random, range);

        // Shared size limit from the base class.
        return Mathf.Clamp(
            requestedSize,
            Mathf.Min(sizeRange.x, sizeRange.y),
            Mathf.Max(sizeRange.x, sizeRange.y)
        );
    }

    private void AddDeposit(
        Face face,
        DepositShape shape,
        System.Random random,
        List<Vector3> vertices,
        List<int> triangles)
    {
        int sides = shape switch
        {
            DepositShape.Irregular => random.Next(5, 8),
            DepositShape.Rounded => random.Next(6, 9),
            DepositShape.Square => 4,
            _ => 5
        };

        float requestedRadius =
            GetRandomDepositSize(random);

        float availableRadius = Mathf.Min(
            DistanceToEdge(face.center, face.a, face.b),
            DistanceToEdge(face.center, face.b, face.c),
            DistanceToEdge(face.center, face.c, face.a)
        );

        float radius = Mathf.Min(
            requestedRadius,
            availableRadius * 0.8f
        );

        if (radius < 0.005f)
            return;

        bool isRaised =
            random.NextDouble() < raisedDepositChance;

        float sizeFactor = Mathf.InverseLerp(
            Mathf.Min(sizeRange.x, sizeRange.y),
            Mathf.Max(sizeRange.x, sizeRange.y),
            requestedRadius
        );

        float minHeight =
            Mathf.Min(heightRange.x, heightRange.y);

        float maxHeight =
            Mathf.Max(heightRange.x, heightRange.y);

        float height = isRaised
            ? Mathf.Lerp(minHeight, maxHeight, sizeFactor)
            : 0f;

        if (isRaised)
        {
            height *= Mathf.Lerp(
                0.75f,
                1.25f,
                (float)random.NextDouble()
            );
        }

        Vector3 tangent =
            (face.b - face.a).normalized;

        Vector3 bitangent =
            Vector3.Cross(face.normal, tangent).normalized;

        float startingAngle =
            (float)random.NextDouble() * Mathf.PI * 2f;

        int start = vertices.Count;

        for (int i = 0; i < sides; i++)
        {
            float angle =
                startingAngle +
                i * Mathf.PI * 2f / sides;

            float variation = shape switch
            {
                DepositShape.Irregular =>
                    RandomBetween(random, 0.65f, 1f),

                DepositShape.Rounded =>
                    RandomBetween(random, 0.9f, 1f),

                _ => 1f
            };

            float currentRadius = radius * variation;

            Vector3 direction =
                tangent * Mathf.Cos(angle) +
                bitangent * Mathf.Sin(angle);

            Vector3 point =
                face.center +
                direction * currentRadius +
                face.normal * surfaceOffset;

            vertices.Add(point);
        }

        int centerIndex = vertices.Count;

        vertices.Add(
            face.center +
            face.normal * (surfaceOffset + height)
        );

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;

            triangles.Add(start + i);
            triangles.Add(start + next);
            triangles.Add(centerIndex);
        }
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

    private float DistanceToEdge(
        Vector3 point,
        Vector3 a,
        Vector3 b)
    {
        Vector3 edge = b - a;

        if (edge.sqrMagnitude < 0.000001f)
            return 0f;

        return Vector3.Cross(
            edge,
            point - a
        ).magnitude / edge.magnitude;
    }

    private void OnDestroy()
    {
        if (generatedMesh == null)
            return;

        if (depositMeshFilter != null &&
            depositMeshFilter.sharedMesh == generatedMesh)
        {
            depositMeshFilter.sharedMesh = null;
        }

        if (Application.isPlaying)
            Destroy(generatedMesh);
        else
            DestroyImmediate(generatedMesh);
    }
}
