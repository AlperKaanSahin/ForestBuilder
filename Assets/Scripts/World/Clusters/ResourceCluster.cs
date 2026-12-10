using UnityEngine;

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

    public void SpawnResources(int seed)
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
