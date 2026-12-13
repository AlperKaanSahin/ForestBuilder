using UnityEngine;

public sealed class ForageResource : RockResource
{
    [SerializeField] private bool shakeTree;
    public bool ShakeTree => shakeTree;

    public override bool CanHarvestFrom(Vector3 position)
    {
        Vector3 offset = position - transform.position;
        return Mathf.Abs(offset.y) <= 0.8f && offset.x * offset.x + offset.z * offset.z <= 1.45f * 1.45f;
    }
}
