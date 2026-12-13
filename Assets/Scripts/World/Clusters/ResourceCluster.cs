using UnityEngine;

public interface IClusterResourceSource
{
    void CollectResources(System.Action<ResourceDefinition> add);
}

public class ResourceCluster : MonoBehaviour
{
    [Header("Cluster Area")]
    [SerializeField] private float radius = 5f;

    public float Radius => radius;
    public Vector3 Center => transform.position;

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(Center, radius);
    }

    public void SpawnResources(int seed, int? variant = null)
    {
        SeededRandom random = new SeededRandom(seed);
        foreach (TreeSpawner spawner in GetComponentsInChildren<TreeSpawner>())
            spawner.Spawn(this, new SeededRandom(random.NextSeed()));
        foreach (MineralSpawner spawner in GetComponentsInChildren<MineralSpawner>())
            spawner.Spawn(this, new SeededRandom(random.NextSeed()));
        foreach (CropRowSpawner spawner in GetComponentsInChildren<CropRowSpawner>())
            spawner.Spawn(new SeededRandom(random.NextSeed()));
        foreach (CreekSpawner spawner in GetComponentsInChildren<CreekSpawner>())
            spawner.Spawn(new SeededRandom(random.NextSeed()));
        foreach (ReedPondSpawner spawner in GetComponentsInChildren<ReedPondSpawner>())
            spawner.Spawn(new SeededRandom(random.NextSeed()), variant ?? (seed & int.MaxValue));
        foreach (BambooGroveSpawner spawner in GetComponentsInChildren<BambooGroveSpawner>())
            spawner.Spawn(new SeededRandom(random.NextSeed()));
        foreach (JungleGroveSpawner spawner in GetComponentsInChildren<JungleGroveSpawner>())
            spawner.Spawn(new SeededRandom(random.NextSeed()));
        foreach (OrchardSpawner spawner in GetComponentsInChildren<OrchardSpawner>())
            spawner.Spawn(new SeededRandom(random.NextSeed()));
    }

    public Vector3 GetRandomPoint(SeededRandom random)
    {
        Vector2 randomPoint = random.InsideUnitCircle() * radius;

        return Center + new Vector3(
            randomPoint.x,
            0f,
            randomPoint.y
        );
    }
}
