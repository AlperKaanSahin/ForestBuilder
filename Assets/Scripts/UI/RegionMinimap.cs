using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("Forest Builder/UI/Region Minimap")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class RegionMinimap : Graphic
{
    [SerializeField] private RegionManager regionManager;
    [SerializeField] private Transform player;

    private static readonly int GroundColorId = Shader.PropertyToID("_BaseColor");
    private static readonly Color FrameColor = new Color32(112, 130, 118, 230);
    private static readonly Color BackgroundColor = new Color32(23, 33, 29, 230);
    private static readonly Color OutlineColor = new Color32(35, 46, 41, 255);
    private static readonly Color DefaultRegionColor = new Color32(126, 166, 101, 255);
    private static readonly Color PlayerColor = new Color32(254, 249, 231, 255);

    private Vector2 worldCenter;
    private float worldToMapScale;
    private Vector2 lastPlayerMarker;

    protected override void OnEnable()
    {
        base.OnEnable();
        if (regionManager != null)
            regionManager.RegionRegistered += OnRegionRegistered;
    }

    protected override void OnDisable()
    {
        if (regionManager != null)
            regionManager.RegionRegistered -= OnRegionRegistered;

        base.OnDisable();
    }

    private void OnRegionRegistered(Region region)
    {
        SetVerticesDirty();
    }

    private void LateUpdate()
    {
        if (player == null || worldToMapScale <= 0f)
            return;

        Vector2 marker = WorldToMap(player.position);
        if ((marker - lastPlayerMarker).sqrMagnitude >= 0.25f)
            SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();
        Rect rect = rectTransform.rect;
        if (rect.width <= 0f || rect.height <= 0f)
            return;

        AddPanel(vertices, rect, FrameColor);
        AddPanel(vertices, Rect.MinMaxRect(rect.xMin + 3f, rect.yMin + 3f,
            rect.xMax - 3f, rect.yMax - 3f), BackgroundColor);

        worldToMapScale = 0f;
        if (regionManager == null || regionManager.RegionCount == 0)
            return;

        Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        foreach (Region region in regionManager.Regions)
        {
            Vector2 center = ToPlane(region.Center);
            Vector2 extent = new Vector2(region.Radius, region.Radius * Mathf.Sqrt(3f) * 0.5f);
            min = Vector2.Min(min, center - extent);
            max = Vector2.Max(max, center + extent);
        }

        // Keep the first hex readable while leaving room for the first expansion.
        Vector2 worldSpan = Vector2.Max(max - min, Vector2.one * 110f);
        worldCenter = (min + max) * 0.5f;
        worldToMapScale = Mathf.Min(
            Mathf.Max(0f, rect.width - 32f) / worldSpan.x,
            Mathf.Max(0f, rect.height - 32f) / worldSpan.y
        );

        foreach (Region region in regionManager.Regions)
        {
            Vector2 center = WorldToMap(region.Center);
            float radius = region.Radius * worldToMapScale;
            AddPolygon(vertices, center, radius, 6, OutlineColor);
            AddPolygon(vertices, center, Mathf.Max(0f, radius - 2f), 6, GetRegionColor(region));
        }

        if (player != null)
        {
            lastPlayerMarker = WorldToMap(player.position);
            AddPolygon(vertices, lastPlayerMarker, 9f, 12, OutlineColor);
            AddPolygon(vertices, lastPlayerMarker, 6f, 12, PlayerColor);
        }
    }

    private Vector2 WorldToMap(Vector3 position)
    {
        return rectTransform.rect.center + (ToPlane(position) - worldCenter) * worldToMapScale;
    }

    private static Vector2 ToPlane(Vector3 position)
    {
        return new Vector2(position.x, position.z);
    }

    private static Color GetRegionColor(Region region)
    {
        Material ground = region.Data?.Biome?.GroundMaterial;
        if (ground == null || !ground.HasProperty(GroundColorId))
            return DefaultRegionColor;

        Color biomeColor = Color.Lerp(ground.GetColor(GroundColorId), Color.white, 0.14f);
        biomeColor.a = 1f;
        return biomeColor;
    }

    private static void AddPanel(VertexHelper vertices, Rect rect, Color tint)
    {
        int start = vertices.currentVertCount;
        float corner = Mathf.Min(12f, Mathf.Min(rect.width, rect.height) * 0.25f);
        vertices.AddVert(new Vector2(rect.xMin + corner, rect.yMin), tint, Vector2.zero);
        vertices.AddVert(new Vector2(rect.xMax - corner, rect.yMin), tint, Vector2.zero);
        vertices.AddVert(new Vector2(rect.xMax, rect.yMin + corner), tint, Vector2.zero);
        vertices.AddVert(new Vector2(rect.xMax, rect.yMax - corner), tint, Vector2.zero);
        vertices.AddVert(new Vector2(rect.xMax - corner, rect.yMax), tint, Vector2.zero);
        vertices.AddVert(new Vector2(rect.xMin + corner, rect.yMax), tint, Vector2.zero);
        vertices.AddVert(new Vector2(rect.xMin, rect.yMax - corner), tint, Vector2.zero);
        vertices.AddVert(new Vector2(rect.xMin, rect.yMin + corner), tint, Vector2.zero);

        for (int i = 1; i < 7; i++)
            vertices.AddTriangle(start, start + i + 1, start + i);
    }

    private static void AddPolygon(VertexHelper vertices, Vector2 center, float radius, int sides, Color tint)
    {
        int start = vertices.currentVertCount;
        vertices.AddVert(center, tint, Vector2.zero);
        for (int i = 0; i < sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides;
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            vertices.AddVert(center + offset, tint, Vector2.zero);
        }

        for (int i = 0; i < sides; i++)
            vertices.AddTriangle(start, start + 1 + (i + 1) % sides, start + 1 + i);
    }
}
