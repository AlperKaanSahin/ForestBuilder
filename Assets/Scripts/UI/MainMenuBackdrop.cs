using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenuBackdrop : Graphic
{
    [SerializeField] private Texture2D atlas;
    public override Texture mainTexture => atlas;

    // Source rectangles use the top left of the menu artwork as their origin.
    public static Rect Slice(float x, float y, float width, float height) =>
        new Rect(x / 941f, 1f - (y + height) / 1672f, width / 941f, height / 1672f);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        float safeTop = Screen.height > 0 ? Screen.safeArea.yMax / Screen.height : 1f;
        float safeBottom = Screen.height > 0 ? Screen.safeArea.yMin / Screen.height : 0f;
        float top = Mathf.Lerp(r.yMin, r.yMax, safeTop);
        float bottom = Mathf.Lerp(r.yMin, r.yMax, safeBottom);
        float height = top - bottom;
        float width = Mathf.Min(r.width, height * .71f);
        float artHeight = Mathf.Min(height * .674f, width * 1.29f);
        float start = top - (height * .674f - artHeight) * .5f;
        float end = start - artHeight;
        // Extend the sky and forest into the device insets without moving the logo.
        Band(mesh, r.width, r.yMin, r.yMax, Slice(10, 1090, 920, 4));
        Band(mesh, width, start, r.yMax, Slice(0, 0, 941, 3));
        Band(mesh, width, end, start, Slice(0, 0, 941, 1100));
        float fade = end - height * .035f;
        Band(mesh, width, r.yMin, fade, Slice(0, 1500, 941, 23));
        Band(mesh, width, fade, end, Slice(0, 1098, 941, 2));
        Band(mesh, width, fade, end, Slice(0, 1500, 941, 23), true);
    }

    private static void Band(VertexHelper mesh, float width, float bottom, float top, Rect uv, bool fadeTop = false)
    {
        int i = mesh.currentVertCount;
        float x = width * .5f;
        Color topTint = fadeTop ? new Color(1, 1, 1, 0) : Color.white;
        mesh.AddVert(new Vector3(-x, bottom), Color.white, uv.min);
        mesh.AddVert(new Vector3(-x, top), topTint, new Vector2(uv.xMin, uv.yMax));
        mesh.AddVert(new Vector3(x, top), topTint, uv.max);
        mesh.AddVert(new Vector3(x, bottom), Color.white, new Vector2(uv.xMax, uv.yMin));
        mesh.AddTriangle(i, i + 1, i + 2);
        mesh.AddTriangle(i, i + 2, i + 3);
    }
}
