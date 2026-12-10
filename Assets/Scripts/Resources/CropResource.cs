using UnityEngine;

[RequireComponent(typeof(RandomVisualSelector))]
public sealed class CropResource : ResourceNode
{
    public void Initialize(SeededRandom random)
    {
        transform.localScale = Vector3.one * random.Range(0.85f, 1.15f);
        GetComponent<RandomVisualSelector>().SelectRandomVariant(random);
        GetComponent<ResourceDropper>().Initialize(random.Range(1, 3));
        InitializeNode(1);
    }
}
