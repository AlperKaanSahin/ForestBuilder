using UnityEngine;

public sealed class FishingSpot : ResourceNode
{
    [SerializeField] private Vector3 fishingOffset = new(0f, 0.25f, -1.05f);

    public Vector3 LookPosition => transform.TransformPoint(fishingOffset);

    public void Initialize(SeededRandom random)
    {
        GetComponent<ResourceDropper>().Initialize(random.Range(2, 5));
        InitializeNode(2);
    }

    public override bool CanHarvestFrom(Vector3 position)
    {
        Vector3 relative = transform.InverseTransformPoint(position);
        return Mathf.Abs(relative.x) <= 1.4f && Mathf.Abs(relative.z) <= 0.75f &&
               relative.y >= -0.2f && relative.y <= 1.25f;
    }
}
