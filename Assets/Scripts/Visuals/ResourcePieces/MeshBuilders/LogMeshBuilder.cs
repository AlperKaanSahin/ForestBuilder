
using System;
using System.Collections.Generic;
using UnityEngine;

public static class LogMeshBuilder
{
    public static Mesh Build(
        ResourcePieceVisualDefinition definition,
        int seed)
    {
        System.Random random = new System.Random(seed);

        Vector3 dimensions = definition.Dimensions;

        float length = Mathf.Max(0.01f, dimensions.x);
        float height = Mathf.Max(0.01f, dimensions.y);
        float depth = Mathf.Max(0.01f, dimensions.z);

        float irregularity =
            Mathf.Clamp01(definition.Irregularity);

        float flatness =
            Mathf.Clamp01(definition.Flatness);

        float sharpness =
            Mathf.Clamp01(definition.Sharpness);

        length *= RandomRange(random, 0.90f, 1.10f);

        int sides = random.Next(7, 11);
        int ringCount = 3;

        float radiusY = height * 0.5f;
        float radiusZ = depth * 0.5f;

        float[] ringPositions =
        {
            -length * 0.5f,
            0f,
            length * 0.5f
        };

        float[] ringScales = new float[ringCount];

        for (int i = 0; i < ringCount; i++)
        {
            ringScales[i] = RandomRange(
                random,
                1f - irregularity * 0.20f,
                1f + irregularity * 0.20f
            );
        }

        // Shared cross-section distortion keeps the trunk coherent.
        float[] radialVariations = new float[sides];

        for (int i = 0; i < sides; i++)
        {
            radialVariations[i] = RandomRange(
                random,
                1f - irregularity * 0.22f,
                1f + irregularity * 0.22f
            );
        }

        float rotation = RandomRange(
            random,
            0f,
            Mathf.PI * 2f
        );

        float bendY = RandomRange(
            random,
            -irregularity,
            irregularity
        ) * height * 0.10f;

        float bendZ = RandomRange(
            random,
            -irregularity,
            irregularity
        ) * depth * 0.15f;

        Vector3[][] rings = new Vector3[ringCount][];

        for (int ring = 0; ring < ringCount; ring++)
        {
            rings[ring] = new Vector3[sides];

            float bendFactor = ring == 1 ? 1f : 0f;

            for (int i = 0; i < sides; i++)
            {
                float angle =
                    rotation +
                    (Mathf.PI * 2f * i / sides);

                float radial =
                    radialVariations[i] * ringScales[ring];

                float y =
                    radiusY +
                    Mathf.Cos(angle) *
                    radiusY *
                    radial *
                    (1f - flatness * 0.12f);

                float z =
                    Mathf.Sin(angle) *
                    radiusZ *
                    radial;

                y += bendY * bendFactor;
                z += bendZ * bendFactor;

                // Additional mild irregularity on the middle ring.
                if (ring == 1)
                {
                    float noise = RandomRange(
                        random, -1f, 1f
                    );

                    y += noise *
                         irregularity *
                         height *
                         0.025f;
                }

                rings[ring][i] = new Vector3(
                    ringPositions[ring],
                    y,
                    z
                );
            }
        }

        List<Vector3> vertices = new();
        List<int> barkTriangles = new();
        List<int> cutTriangles = new();

        // Build bark along the length of the log.
        for (int ring = 0; ring < ringCount - 1; ring++)
        {
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;

                Vector3 a = rings[ring][i];
                Vector3 b = rings[ring][next];
                Vector3 c = rings[ring + 1][i];
                Vector3 d = rings[ring + 1][next];

                Vector3 radialDirection = new Vector3(
                    0f,
                    (a.y + b.y + c.y + d.y) * 0.25f -
                        radiusY,
                    (a.z + b.z + c.z + d.z) * 0.25f
                ).normalized;

                // Alternate triangulation to vary the bark facets.
                if (random.NextDouble() < sharpness)
                {
                    AddFace(
                        a, b, c,
                        radialDirection,
                        vertices, barkTriangles
                    );

                    AddFace(
                        b, d, c,
                        radialDirection,
                        vertices, barkTriangles
                    );
                }
                else
                {
                    AddFace(
                        a, b, d,
                        radialDirection,
                        vertices, barkTriangles
                    );

                    AddFace(
                        a, d, c,
                        radialDirection,
                        vertices, barkTriangles
                    );
                }
            }
        }

        // Left cut end.
        Vector3 leftCenter = new Vector3(
            -length * 0.5f,
            radiusY,
            0f
        );

        // Right cut end.
        Vector3 rightCenter = new Vector3(
            length * 0.5f,
            radiusY,
            0f
        );

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;

            AddFace(
                leftCenter,
                rings[0][i],
                rings[0][next],
                Vector3.left,
                vertices, cutTriangles
            );

            AddFace(
                rightCenter,
                rings[ringCount - 1][i],
                rings[ringCount - 1][next],
                Vector3.right,
                vertices, cutTriangles
            );
        }

        Mesh mesh = new Mesh
        {
            name = "Generated Log Piece",
            subMeshCount = 2
        };

        mesh.SetVertices(vertices);

        // Submesh 0: bark.
        mesh.SetTriangles(barkTriangles, 0);

        // Submesh 1: cut ends.
        mesh.SetTriangles(cutTriangles, 1);

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    private static void AddFace(
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector3 expectedNormal,
        List<Vector3> vertices,
        List<int> triangles)
    {
        Vector3 normal = Vector3.Cross(
            b - a,
            c - a
        );

        if (Vector3.Dot(normal, expectedNormal) < 0f)
        {
            (b, c) = (c, b);
        }

        int start = vertices.Count;

        // Separate vertices create flat-shaded surfaces.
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
