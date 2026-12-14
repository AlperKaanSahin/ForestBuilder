using UnityEngine;

public sealed class BambooGroveSpawner : MonoBehaviour, IClusterResourceSource
{
    [SerializeField] private CropResource bambooPrefab;
    [SerializeField] private ForageResource shootPrefab;

    // The first four clumps form a loose arc. Extra stalks fill its outer edge.
    private static readonly Vector2[] Stands =
    {
        new(-2.1f, 0.2f), new(-0.85f, 1.1f), new(0.75f, 0.8f), new(2.15f, 0.05f),
        new(-1.9f, 1.95f), new(1.75f, 1.9f), new(0.05f, 2.45f)
    };

    public void CollectResources(System.Action<ResourceDefinition> add)
    {
        add(bambooPrefab != null ? bambooPrefab.Resource : null);
        add(shootPrefab != null ? shootPrefab.Resource : null);
    }

    public void Spawn(SeededRandom random)
    {
        transform.localRotation = Quaternion.Euler(0f, random.Range(0f, 360f), 0f);
        int count = random.Range(4, Stands.Length + 1);
        for (int i = 0; i < count; i++)
        {
            Vector2 point = Stands[i] + random.InsideUnitCircle() * .16f;
            CropResource bamboo = Instantiate(bambooPrefab, transform);
            bamboo.transform.SetLocalPositionAndRotation(new Vector3(point.x, 0f, point.y),
                Quaternion.Euler(0f, random.Range(0f, 360f), 0f));
            bamboo.Initialize(random);
        }

        // Keep both shoots accessible from the open side of the grove.
        for (int side = -1; side <= 1; side += 2)
        {
            ForageResource shoot = Instantiate(shootPrefab, transform);
            shoot.transform.localPosition = new Vector3(side * random.Range(.8f, 1.65f), 0f,
                random.Range(-1.85f, -1.05f));
            shoot.Initialize(RunSeed.UsesResourceEconomy ? shoot.Resource.Standard.health : 1, random.Range(.9f, 1.15f), random);
            shoot.GetComponent<ResourceDropper>().Initialize(RunSeed.UsesResourceEconomy ? shoot.Resource.Standard.Roll(random) : 1);
        }
    }
}
