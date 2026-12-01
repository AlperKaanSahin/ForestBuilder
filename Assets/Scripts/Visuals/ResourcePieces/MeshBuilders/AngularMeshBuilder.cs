
using System;
using System.Collections.Generic;
using UnityEngine;

public static class AngularMeshBuilder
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
        float flatness = definition.Flatness;
        float sharpness = definition.Sharpness;

        int sides = random.Next(6, 10);

        List<Vector3> points = new();
        List<Vector3> vertices = new();
        List<int> triangles = new();

        float rotation = RandomRange(
            random, 0f, Mathf.PI * 2f
        );

        // Bottom and top ring heights.
        float bottomY = height * 0.15f;
        float topY = height * Mathf.Lerp(
            0.85f, 0.65f, flatness
        );

        // Different radius for each vertex.
        for (int i = 0; i < sides; i++)
        {
            float angle =
                rotation + i * Mathf.PI * 2f / sides;

            float variation = RandomRange(
                random,
                1f - irregularity * 0.5f,
                1f + irregularity * 0.5f
            );

            float x =
                Mathf.Cos(angle) * width * 0.5f * variation;

            float z =
                Mathf.Sin(angle) * depth * 0.5f * variation;

            float yVariation = RandomRange(
                random, -1f, 1f
            ) * height * irregularity * 0.15f;

            points.Add(new Vector3(
                x, bottomY + yVariation, z
            ));
        }

        // Top ring is narrower and shifted.
        float topOffsetX = RandomRange(
            random, -0.12f, 0.12f
        ) * width;

        float topOffsetZ = RandomRange(
            random, -0.12f, 0.12f
        ) * depth;

        for (int i = 0; i < sides; i++)
        {
            Vector3 lower = points[i];

            float contraction = RandomRange(
                random,
                0.45f,
                Mathf.Lerp(0.8f, 0.55f, sharpness)
            );

            points.Add(new Vector3(
                lower.x * contraction + topOffsetX,
                topY + RandomRange(
                    random, -0.08f, 0.08f
                ) * height,
                lower.z * contraction + topOffsetZ
            ));
        }

        Vector3 bottomCenter = new(
            0f, 0f, 0f
        );

        Vector3 topCenter = new(
            topOffsetX,
            height,
            topOffsetZ
        );

        Vector3 meshCenter = new(
            0f, height * 0.5f, 0f
        );

        // Bottom faces.
        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;

            AddFace(
                bottomCenter,
                points[next],
                points[i],
                meshCenter,
                vertices,
                triangles
            );
        }

        // Angular side faces.
        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;

            Vector3 a = points[i];
            Vector3 b = points[next];
            Vector3 c = points[sides + i];
            Vector3 d = points[sides + next];

            if (random.NextDouble() < sharpness)
            {
                AddFace(
                    a, b, c,
                    meshCenter, vertices, triangles
                );

                AddFace(
                    b, d, c,
                    meshCenter, vertices, triangles
                );
            }
            else
            {
                AddFace(
                    a, b, d,
                    meshCenter, vertices, triangles
                );

                AddFace(
                    a, d, c,
                    meshCenter, vertices, triangles
                );
            }
        }

        // Sharp upper facets.
        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;

            AddFace(
                points[sides + i],
                points[sides + next],
                topCenter,
                meshCenter,
                vertices,
                triangles
            );
        }

        Mesh mesh = new Mesh
        {
            name = "Generated Angular Piece"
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
            b - a, c - a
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
