using UnityEngine;

public class SellStackItem
{
    public ResourceDefinition Resource { get; }
    public GameObject Visual { get; }
    public Bounds Bounds { get; }
    public Quaternion Rotation { get; }
    public Vector3 OriginalScale { get; }
    public int Slot { get; set; }
    public Vector3 Target { get; set; }
    public Vector3 Scale { get; set; }

    public SellStackItem(ResourceDefinition resource, GameObject visual, float carryScale = 1f)
    {
        Resource = resource;
        Visual = visual;
        OriginalScale = visual.transform.localScale / carryScale;

        // Carry meshes have different pivots. Measure the actual variant once in pad space.
        Renderer renderer = visual.GetComponentInChildren<Renderer>();
        Bounds bounds = renderer.localBounds;
        if (renderer.transform != visual.transform)
        {
            Matrix4x4 childToRoot = visual.transform.worldToLocalMatrix * renderer.localToWorldMatrix;
            bounds.center = childToRoot.MultiplyPoint3x4(bounds.center);
            Vector3 half = bounds.extents;
            bounds.extents = Abs(childToRoot.MultiplyVector(Vector3.right * half.x))
                + Abs(childToRoot.MultiplyVector(Vector3.up * half.y))
                + Abs(childToRoot.MultiplyVector(Vector3.forward * half.z));
        }
        Vector3 size = Vector3.Scale(bounds.size, OriginalScale);
        bool turn = size.x > size.z * 1.5f;
        Rotation = turn ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;
        Bounds = new Bounds(Rotation * Vector3.Scale(bounds.center, OriginalScale),
            turn ? new Vector3(size.z, size.y, size.x) : size);
    }

    private static Vector3 Abs(Vector3 v) => new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    public void Place()
    {
        Visual.transform.localScale = Scale;
        Visual.transform.SetLocalPositionAndRotation(Target, Rotation);
    }
}
