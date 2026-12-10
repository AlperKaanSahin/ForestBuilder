using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenuBackdrop : Graphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        Color32 bottom = new Color32(20, 40, 33, 255);
        Color32 top = new Color32(39, 75, 59, 255);
        mesh.AddVert(new Vector2(rect.xMin, rect.yMin), bottom, Vector2.zero);
        mesh.AddVert(new Vector2(rect.xMin, rect.yMax), top, Vector2.zero);
        mesh.AddVert(new Vector2(rect.xMax, rect.yMax), top, Vector2.zero);
        mesh.AddVert(new Vector2(rect.xMax, rect.yMin), bottom, Vector2.zero);
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(0, 2, 3);

        Vector2 center = new Vector2(rect.center.x, Mathf.Lerp(rect.yMin, rect.yMax, 0.50f));
        float radius = Mathf.Min(rect.width * 0.185f, rect.height * 0.095f);
        for (int i = 0; i < 6; i++)
        {
            float angle = (30f + 60f * i) * Mathf.Deg2Rad;
            Vector2 neighbor = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius * 1.73f);
            AddHex(mesh, neighbor, radius * 0.925f, new Color32(47, 85, 66, 255));
        }

        AddHex(mesh, center + Vector2.down * (radius * 0.11f), radius, new Color32(30, 59, 44, 255));
        AddHex(mesh, center, radius, new Color32(111, 157, 94, 255));
        AddTree(mesh, center + new Vector2(-0.27f, -0.30f) * radius, radius * 0.85f);
        AddTree(mesh, center + new Vector2(0.27f, -0.37f) * radius, radius * 0.65f);
    }

    private static void AddHex(VertexHelper mesh, Vector2 center, float radius, Color32 tint)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(center, tint, Vector2.zero);
        for (int i = 0; i < 6; i++)
        {
            float angle = i * 60f * Mathf.Deg2Rad;
            Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            mesh.AddVert(point, tint, Vector2.zero);
        }

        for (int i = 0; i < 6; i++)
            mesh.AddTriangle(first, first + 1 + (i + 1) % 6, first + 1 + i);
    }

    private static void AddTree(VertexHelper mesh, Vector2 position, float size)
    {
        AddTreeTier(mesh, position, size, 0.03f, 0.55f, 0.36f, new Color32(35, 74, 48, 255));
        AddTreeTier(mesh, position, size, 0.24f, 0.75f, 0.30f, new Color32(42, 91, 54, 255));
        AddTreeTier(mesh, position, size, 0.45f, 0.94f, 0.23f, new Color32(52, 105, 63, 255));
    }

    private static void AddTreeTier(VertexHelper mesh, Vector2 position, float size,
        float bottom, float top, float width, Color32 tint)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(position + new Vector2(-width, bottom) * size, tint, Vector2.zero);
        mesh.AddVert(position + new Vector2(0f, top) * size, tint, Vector2.zero);
        mesh.AddVert(position + new Vector2(width, bottom) * size, tint, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
    }
}
