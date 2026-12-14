using UnityEngine;
using UnityEngine.UI;

public sealed class ContinueArtwork : RawImage
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        // Atlas coordinates, measured from the top left. Keep the frame and title intact.
        Quad(75, 1117, 865, 1235, 1117, 1235);
        Quad(75, 1235, 337, 1284, 1235, 1284);
        Quad(757, 1235, 865, 1284, 1235, 1284);
        Quad(75, 1284, 865, 1324, 1284, 1324);

        // Reconstruct the gold behind the baked-in digits from the clean rows
        // above and below them, retaining the horizontal shading in each row.
        Quad(337, 1235, 757, 1284, 1235, 1235);
        Quad(337, 1235, 757, 1284, 1284, 1284, true);

        void Quad(float left, float top, float right, float bottom, float sourceTop,
            float sourceBottom, bool fade = false)
        {
            int i = mesh.currentVertCount;
            var uv = MainMenuBackdrop.Slice(left, sourceTop, right - left, sourceBottom - sourceTop);
            var r = rectTransform.rect;
            float x = r.xMin + left - 75;
            float y = r.yMax - top + 1117;
            float x2 = x + right - left;
            float y2 = y - (bottom - top);
            Color upper = fade ? new Color(color.r, color.g, color.b, 0f) : color;
            mesh.AddVert(new Vector3(x, y2), color, uv.min);
            mesh.AddVert(new Vector3(x, y), upper, new Vector2(uv.xMin, uv.yMax));
            mesh.AddVert(new Vector3(x2, y), upper, uv.max);
            mesh.AddVert(new Vector3(x2, y2), color, new Vector2(uv.xMax, uv.yMin));
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
