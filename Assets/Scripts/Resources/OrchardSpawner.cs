using UnityEngine;

public sealed class OrchardSpawner : MonoBehaviour, IClusterResourceSource
{
    [SerializeField] private CropResource applePrefab;
    [SerializeField] private CropResource honeyPrefab;

    public void CollectResources(System.Action<ResourceDefinition> add)
    {
        add(applePrefab != null ? applePrefab.Resource : null);
        add(honeyPrefab != null ? honeyPrefab.Resource : null);
    }

    public void Spawn(SeededRandom random)
    {
        transform.localRotation = Quaternion.Euler(0f, random.Range(0, 6) * 60f, 0f);
        // Keep the entrances facing the clearing, away from the tree trunks.
        for (int i = -1; i <= 1; i++)
            Place(applePrefab, i * 2.84f, i == 0 ? 2.14f : .52f, random.Range(0f, 360f), random);

        int side = random.Range(0, 2) == 0 ? -1 : 1;
        Place(honeyPrefab, side * 1.58f, -1.83f, side * 18f, random);
        if (random.Range(0, 2) == 1)
            Place(honeyPrefab, -side * 1.58f, -1.83f, -side * 18f, random);
    }

    private void Place(CropResource prefab, float x, float z, float yaw, SeededRandom random)
    {
        Vector2 jitter = random.InsideUnitCircle() * .16f;
        CropResource node = Instantiate(prefab, transform);
        node.transform.SetLocalPositionAndRotation(new Vector3(x + jitter.x, 0f, z + jitter.y),
            Quaternion.Euler(0f, yaw, 0f));
        node.Initialize(random);
    }
}
