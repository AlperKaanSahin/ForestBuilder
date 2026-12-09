using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class RegionEdgeFog : MonoBehaviour
{
    private static readonly int FogColorId = Shader.PropertyToID("_FogColor");
    private const float EdgeHeight = -0.08f;
    private const float RevealHeight = 0.12f;

    private MeshRenderer fogRenderer;
    private MeshFilter meshFilter;
    private Material material;
    private Mesh edgeMesh;
    private Mesh revealMesh;
    private MaterialPropertyBlock properties;
    private Color color;
    private Coroutine fade;

    public static RegionEdgeFog Create(Transform parent, Vector3 start, Vector3 end, float depth, Color color)
    {
        Shader shader = Resources.Load<Shader>("ForestBuilder/EdgeFog");
        if (shader == null)
            return null;

        GameObject fog = new GameObject("EdgeFog");
        fog.transform.SetParent(parent, false);
        fog.transform.localPosition = Vector3.up * EdgeHeight;

        RegionEdgeFog edge = fog.AddComponent<RegionEdgeFog>();
        edge.Initialize(shader, color, start, end, depth);
        return edge;
    }

    private void Initialize(Shader shader, Color fogColor, Vector3 start, Vector3 end, float depth)
    {
        color = fogColor;
        properties = new MaterialPropertyBlock();
        material = new Material(shader);
        Vector3 midpoint = (start + end) * 0.5f;
        // Extend each corner along its radial line so neighboring wedges share it.
        float outerScale = 1f + depth / Mathf.Max(0.01f, midpoint.magnitude);
        edgeMesh = new Mesh
        {
            name = "Hex Edge Fog",
            vertices = new[] { start, end, start * outerScale, end * outerScale },
            uv = new[] { Vector2.zero, Vector2.zero, new Vector2(1f, depth), new Vector2(1f, depth) },
            triangles = new[] { 0, 2, 1, 1, 2, 3 }
        };
        edgeMesh.RecalculateBounds();
        meshFilter = gameObject.AddComponent<MeshFilter>();
        meshFilter.sharedMesh = edgeMesh;
        fogRenderer = gameObject.AddComponent<MeshRenderer>();
        fogRenderer.sharedMaterial = material;
        fogRenderer.shadowCastingMode = ShadowCastingMode.Off;
        fogRenderer.receiveShadows = false;
        SetOpacity(1f);
    }

    private Mesh CreateRevealMesh()
    {
        Vector3[] edgeVertices = edgeMesh.vertices;
        Vector3 center = edgeVertices[0] + edgeVertices[1];
        float radius = edgeVertices[0].magnitude;
        Vector3[] vertices = new Vector3[7];
        Vector2[] uv = new Vector2[7];
        int[] triangles = new int[18];
        vertices[0] = center;
        uv[0] = new Vector2(0.4f, 4f);

        for (int i = 0; i < 6; i++)
        {
            float angle = i * 60f * Mathf.Deg2Rad;
            vertices[i + 1] = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            uv[i + 1] = uv[0];
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = (i + 1) % 6 + 1;
            triangles[i * 3 + 2] = i + 1;
        }

        Mesh mesh = new Mesh { name = "Hex Fog Reveal", vertices = vertices, uv = uv, triangles = triangles };
        mesh.RecalculateBounds();
        return mesh;
    }

    public void SetVisible(bool visible, float duration)
    {
        if (fade != null)
        {
            StopCoroutine(fade);
            fade = null;
        }

        if (!visible && isActiveAndEnabled && duration > 0f && fogRenderer.enabled)
        {
            // Only the newly opened tile gets a temporary overlay above its ground.
            if (revealMesh == null)
                revealMesh = CreateRevealMesh();

            meshFilter.sharedMesh = revealMesh;
            transform.localPosition = Vector3.up * RevealHeight;
            fade = StartCoroutine(FadeOut(duration));
            return;
        }

        fogRenderer.enabled = visible;
        if (visible)
        {
            meshFilter.sharedMesh = edgeMesh;
            transform.localPosition = Vector3.up * EdgeHeight;
            SetOpacity(1f);
        }
    }

    private IEnumerator FadeOut(float duration)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            SetOpacity(1f - Mathf.SmoothStep(0f, 1f, elapsed / duration));
            yield return null;
        }

        fogRenderer.enabled = false;
        fade = null;
    }

    private void SetOpacity(float opacity)
    {
        Color tint = color;
        tint.a *= opacity;
        properties.SetColor(FogColorId, tint);
        fogRenderer.SetPropertyBlock(properties);
    }

    private void OnDestroy()
    {
        Destroy(edgeMesh);
        Destroy(revealMesh);
        Destroy(material);
    }
}
