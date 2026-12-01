
using System;
using System.Collections.Generic;
using UnityEngine;

public static class NuggetMeshBuilder
{
    public static Mesh Build(
        ResourcePieceVisualDefinition definition,
        int seed)
    {
        System.Random random = new System.Random(seed);

        Vector3 size = definition.Dimensions;

        float width = Mathf.Max(0.01f, size.x);
        float height = Mathf.Max(0.01f, size.y);
        float depth = Mathf.Max(0.01f, size.z);

        float irregularity = definition.Irregularity;
        float flatness = definition.Flatness;
        float sharpness = definition.Sharpness;

        int sides = 8;
        int ringCount = 3;

        List<Vector3> points = new List<Vector3>();
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();

        float[] ringHeights =
        {
            0.18f,
            0.50f,
            0.82f
        };

        float[] ringWidths =
        {
            Mathf.Lerp(0.65f, 0.85f, flatness),
            1f,
            Mathf.Lerp(0.65f, 0.85f, flatness)
        };

        float rotation = RandomRange(
            random,
            0f,
            Mathf.PI * 2f
        );

        // A slightly distorted polygonal ring structure.
        for (int ring = 0; ring < ringCount; ring++)
        {
            float y = height * ringHeights[ring];

            for (int i = 0; i < sides; i++)
            {
                float angle =
                    rotation +
                    i * Mathf.PI * 2f / sides;

                float radialVariation = RandomRange(
                    random,
                    1f - irregularity * 0.35f,
                    1f + irregularity * 0.35f
                );

                float heightVariation = RandomRange(
                    random,
                    -1f,
                    1f
                ) * height * irregularity * 0.12f;

                float x =
                    Mathf.Cos(angle) *
                    width * 0.5f *
                    ringWidths[ring] *
                    radialVariation;

                float z =
                    Mathf.Sin(angle) *
                    depth * 0.5f *
                    ringWidths[ring] *
                    radialVariation;

                points.Add(new Vector3(
                    x,
                    y + heightVariation,
                    z
                ));
            }
        }

        Vector3 bottom = new Vector3(
            RandomRange(random, -0.06f, 0.06f) * width,
            0f,
            RandomRange(random, -0.06f, 0.06f) * depth
        );

        Vector3 top = new Vector3(
            RandomRange(random, -0.06f, 0.06f) * width,
            height,
            RandomRange(random, -0.06f, 0.06f) * depth
        );

        Vector3 center = new Vector3(
            0f,
            height * 0.5f,
            0f
        );

        // Bottom cap.
        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;

            AddFace(
                bottom,
                points[next],
                points[i],
                center,
                vertices,
                triangles
            );
        }

        // Side faces between rings.
        for (int ring = 0; ring < ringCount - 1; ring++)
        {
            int currentStart = ring * sides;
            int nextStart = (ring + 1) * sides;

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;

                Vector3 a = points[currentStart + i];
                Vector3 b = points[currentStart + next];
                Vector3 c = points[nextStart + i];
                Vector3 d = points[nextStart + next];

                // Alternate diagonal patterns for a faceted look.
                if (random.NextDouble() < sharpness)
                {
                    AddFace(a, b, c, center, vertices, triangles);
                    AddFace(b, d, c, center, vertices, triangles);
                }
                else
                {
                    AddFace(a, b, d, center, vertices, triangles);
                    AddFace(a, d, c, center, vertices, triangles);
                }
            }
        }

        // Top cap.
        int lastRing = (ringCount - 1) * sides;

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;

            AddFace(
                points[lastRing + i],
                points[lastRing + next],
                top,
                center,
                vertices,
                triangles
            );
        }

        Mesh mesh = new Mesh();
        mesh.name = "Generated Nugget";

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);

        // Every triangle has separate vertices: flat shading.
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

        // Keep triangle normals facing outward.
        if (Vector3.Dot(
            normal,
            faceCenter - meshCenter
        ) < 0f)
        {
            Vector3 temporary = b;
            b = c;
            c = temporary;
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
