
using System;
using System.Collections.Generic;
using UnityEngine;

public static class CrystalMeshBuilder
{
    public static Mesh Build(
        ResourcePieceVisualDefinition definition,
        int seed)
    {
        System.Random random = new System.Random(seed);

        Vector3 dimensions = definition.Dimensions;

        float width = Mathf.Max(0.01f, dimensions.x);
        float height = Mathf.Max(0.01f, dimensions.y);
        float depth = Mathf.Max(0.01f, dimensions.z);

        float irregularity = definition.Irregularity;
        float sharpness = definition.Sharpness;

        int sides = Mathf.Clamp(
            definition.CrystalSides, 3, 10
        );

        float tipFraction = Mathf.Clamp(
            definition.CrystalTipLength, 0.1f, 0.9f
        );

        float shoulderHeight =
            height * (1f - tipFraction);

        float baseHeight = height * 0.05f;

        float rotation = RandomRange(
            random, 0f, Mathf.PI * 2f
        );

        float tipOffsetX = RandomRange(
            random, -irregularity, irregularity
        ) * width * 0.25f;

        float tipOffsetZ = RandomRange(
            random, -irregularity, irregularity
        ) * depth * 0.25f;

        List<Vector3> vertices = new();
        List<int> triangles = new();

        Vector3[] bottomRing = new Vector3[sides];
        Vector3[] upperRing = new Vector3[sides];

        for (int i = 0; i < sides; i++)
        {
            float angle =
                rotation + i * Mathf.PI * 2f / sides;

            float variation = RandomRange(
                random,
                1f - irregularity * 0.3f,
                1f + irregularity * 0.3f
            );

            float x =
                Mathf.Cos(angle) * width * 0.5f * variation;

            float z =
                Mathf.Sin(angle) * depth * 0.5f * variation;

            float upperRadiusMultiplier =
                Mathf.Lerp(0.75f, 1f, sharpness);

            bottomRing[i] = new Vector3(
                x, baseHeight, z
            );

            upperRing[i] = new Vector3(
                x * upperRadiusMultiplier,
                shoulderHeight,
                z * upperRadiusMultiplier
            );
        }

        Vector3 tip = new Vector3(
            tipOffsetX,
            height,
            tipOffsetZ
        );

        Vector3 bottomCenter = new Vector3(
            0f, 0f, 0f
        );

        Vector3 meshCenter = new Vector3(
            0f, height * 0.45f, 0f
        );

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;

            // Hexagonal / polygonal crystal body.
            AddFace(
                bottomRing[i],
                bottomRing[next],
                upperRing[next],
                meshCenter,
                vertices,
                triangles
            );

            AddFace(
                bottomRing[i],
                upperRing[next],
                upperRing[i],
                meshCenter,
                vertices,
                triangles
            );

            // Pointed upper section.
            AddFace(
                upperRing[i],
                upperRing[next],
                tip,
                meshCenter,
                vertices,
                triangles
            );

            // Closed bottom.
            AddFace(
                bottomCenter,
                bottomRing[next],
                bottomRing[i],
                meshCenter,
                vertices,
                triangles
            );
        }

        Mesh mesh = new Mesh
        {
            name = "Generated Crystal Piece"
        };

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    private static void AddFace(
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector3 meshCenter,
        List<Vector3> vertices,
        List<int> triangles)
    {
        Vector3 normal = Vector3.Cross(
            b - a,
            c - a
        );

        Vector3 faceCenter = (a + b + c) / 3f;

        if (Vector3.Dot(
            normal,
            faceCenter - meshCenter
        ) < 0f)
        {
            (b, c) = (c, b);
        }

        int start = vertices.Count;

        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);

        triangles.Add(start);
        triangles.Add(start + 1);
        triangles.Add(start + 2);
    }

    private static float RandomRange(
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
}
