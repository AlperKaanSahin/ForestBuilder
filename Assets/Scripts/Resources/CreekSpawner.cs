using UnityEngine;

public sealed class CreekSpawner : MonoBehaviour, IClusterResourceSource
{
    [SerializeField] private FishingSpot fishingPrefab;
    [SerializeField] private RockResource clayPrefab;

    public void CollectResources(System.Action<ResourceDefinition> add)
    {
        add(fishingPrefab != null ? fishingPrefab.Resource : null);
        add(clayPrefab != null ? clayPrefab.Resource : null);
    }

    public void Spawn(SeededRandom random)
    {
        FishingSpot spot = Instantiate(fishingPrefab, transform);
        spot.transform.localPosition = new Vector3(0f, 0.26f, 0f);
        spot.Initialize(random);

        for (int bank = -1; bank <= 1; bank += 2)
        {
            for (int index = 0; index < 4; index++)
            {
                RockResource clay = Instantiate(clayPrefab, transform);
                clay.transform.localPosition = new Vector3(
                    bank * random.Range(2.4f, 3.15f), 0f, (index - 1.5f) * 2.1f + random.Range(-0.3f, 0.3f));
                clay.Initialize(RunSeed.UsesResourceEconomy ? clay.Resource.Standard.health : 2, random.Range(0.85f, 1.2f), random);
                clay.GetComponent<ResourceDropper>().Initialize(RunSeed.UsesResourceEconomy ? clay.Resource.Standard.Roll(random) : random.Range(2, 4));
            }
        }
    }
}
