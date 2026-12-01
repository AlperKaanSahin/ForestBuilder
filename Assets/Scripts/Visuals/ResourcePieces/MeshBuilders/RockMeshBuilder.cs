
using System;
using System.Collections.Generic;
using UnityEngine;

public static class RockMeshBuilder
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

        // Irregular rings give the stone a chunky silhouette.
        int sides = random.Next(7, 11);

        List<Vector3> points = new();
        List<Vector3> vertices = new();
        List<int> triangles = new();

        float rotation = RandomRange(
            random, 0f, Mathf.PI * 2f
        );

        float[] ringHeights =
        {
            0.18f,
            0.52f,
            0.82f
        };

        float[] ringRadii =
        {
            Mathf.Lerp(0.65f, 0.85f, flatness),
            1f,
            Mathf.Lerp(0.55f, 0.80f, flatness)
        };

        for (int ring = 0; ring < 3; ring++)
        {
            for (int i = 0; i < sides; i++)
            {
                float angle =
                    rotation + i * Mathf.PI * 2f / sides;

                float variation = RandomRange(
                    random,
                    1f - irregularity * 0.45f,
                    1f + irregularity * 0.45f
                );

                float x =
                    Mathf.Cos(angle) *
                    width * 0.5f *
                    ringRadii[ring] *
                    variation;

                float z =
                    Mathf.Sin(angle) *
                    depth * 0.5f *
                    ringRadii[ring] *
                    variation;

                float yVariation = RandomRange(
                    random, -1f, 1f
                ) * height * irregularity * 0.10f;

                float y =
                    height * ringHeights[ring] +
                    yVariation;

                points.Add(new Vector3(x, y, z));
            }
        }

        Vector3 bottomCenter = new(
            0f,
            height * 0.04f,
            0f
        );

        Vector3 topCenter = new(
            RandomRange(random, -0.08f, 0.08f) * width,
            height * Mathf.Lerp(0.95f, 0.82f, flatness),
            RandomRange(random, -0.08f, 0.08f) * depth
        );

        Vector3 meshCenter = new(
            0f,
            height * 0.5f,
            0f
        );

        // Bottom surface.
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

        // Sides between the three rings.
        for (int ring = 0; ring < 2; ring++)
        {
            int startA = ring * sides;
            int startB = (ring + 1) * sides;

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;

                Vector3 a = points[startA + i];
                Vector3 b = points[startA + next];
                Vector3 c = points[startB + i];
                Vector3 d = points[startB + next];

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
        }

        // Upper surface.
        int topRing = sides * 2;

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;

            AddFace(
                points[topRing + i],
                points[topRing + next],
                topCenter,
                meshCenter,
                vertices,
                triangles
            );
        }

        Mesh mesh = new Mesh
        {
            name = "Generated Rock Piece"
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

        // Separate vertices for flat shading.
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
