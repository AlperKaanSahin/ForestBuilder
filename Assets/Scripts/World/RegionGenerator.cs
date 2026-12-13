using UnityEngine;
using System.Collections.Generic;

public class RegionGenerator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Region region;


    [Header("Placement Rules")]
    [SerializeField] private ReservedArea[] reservedAreas;

    [SerializeField] private int maxPlacementAttempts = 50;

    [Header("Cluster Generation")]
    [SerializeField] private Transform clusterParent;

    private readonly List<ResourceCluster> placedClusters = new();

    public void Generate()
    {
        placedClusters.Clear();
        if (region != null)
            region.ClearGeneratedNodes();
        GenerateClusters();
    }

    private void GenerateClusters()
    {
        if (region == null || region.Data == null || region.Data.Biome == null)
        {
            Debug.LogWarning("RegionGenerator region data is missing.");
            return;
        }

        SeededRandom random = new SeededRandom(region.Data.Seed);
        List<ResourceCluster> deferred = null;
        foreach (ClusterDefinition definition in region.Data.Biome.ClusterDefinitions)
        {
            if (definition == null || !definition.IsAvailable || definition.Prefab == null)
                continue;

            int clusterCount = random.Range(
                definition.MinCount,
                definition.MaxCount + 1
            );

            int placedCount = 0;
            for (int i = 0; i < clusterCount; i++)
            {
                ResourceCluster cluster = Instantiate(
                    definition.Prefab,
                    clusterParent
                );

                if (TryPlaceCluster(cluster, random))
                {
                    int seed = random.NextSeed();
                    // Cycle through shapes without consuming extra placement random numbers.
                    int variant = (region.Data.Seed & 0x3fffffff) + placedCount++;
                    cluster.SpawnResources(seed, variant);
                    region.RegisterGeneratedNodes(cluster);
                }
                else if (RunSeed.GenerationVersion >= 8)
                {
                    (deferred ??= new List<ResourceCluster>()).Add(cluster);
                }
                else
                {
                    Discard(cluster);
                }
            }
        }

        // Append recovered clusters so existing node indices and random rolls stay intact.
        if (deferred == null)
            return;

        foreach (ResourceCluster cluster in deferred)
        {
            if (!TryFindFreeSpace(cluster))
            {
                Discard(cluster);
                continue;
            }

            cluster.SpawnResources(random.NextSeed());
            region.RegisterGeneratedNodes(cluster);
        }
    }

    private void Discard(ResourceCluster cluster)
    {
        Debug.LogWarning($"Could not place cluster: {cluster.name}", this);
        Destroy(cluster.gameObject);
    }

    private bool TryFindFreeSpace(ResourceCluster cluster)
    {
        // Only reached after the random attempts fail. Search outward from the hex center.
        int limit = Mathf.CeilToInt(region.Radius);
        for (int ring = 0; ring <= limit; ring++)
        {
            for (int x = -ring; x <= ring; x++)
            {
                int step = Mathf.Abs(x) == ring ? 1 : 2 * ring;
                for (int z = -ring; z <= ring; z += step)
                {
                    if (TryPlaceAt(cluster, region.Center + new Vector3(x, 0f, z)))
                        return true;
                }
            }
        }
        return false;
    }

    private bool TryPlaceAt(ResourceCluster cluster, Vector3 position)
    {
        if (!region.CanFitCircle(position, cluster.Radius) ||
            OverlapsReservedArea(position, cluster.Radius) ||
            OverlapsPlacedCluster(position, cluster.Radius))
            return false;

        cluster.transform.position = position;
        placedClusters.Add(cluster);
        return true;
    }

    private bool TryPlaceCluster(ResourceCluster cluster, SeededRandom random)
    {
        for (int attempt = 0; attempt < maxPlacementAttempts; attempt++)
        {
            Vector2 offset = random.InsideUnitCircle() * region.Radius;
            Vector3 position = region.Center + new Vector3(offset.x, 0f, offset.y);

            if (TryPlaceAt(cluster, position))
                return true;
        }

        return false;
    }

    private bool OverlapsPlacedCluster(
        Vector3 position,
        float radius)
    {
        foreach (ResourceCluster other in placedClusters)
        {
            if (other == null)
                continue;

            Vector2 currentPosition =
                new Vector2(position.x, position.z);

            Vector2 otherPosition =
                new Vector2(other.Center.x, other.Center.z);

            float minimumDistance =
                radius + other.Radius;

            if (Vector2.Distance(
                    currentPosition,
                    otherPosition) < minimumDistance)
            {
                return true;
            }
        }

        return false;
    }

    private bool OverlapsReservedArea(
    Vector3 position,
    float clusterRadius
)
    {
        if (reservedAreas == null)
            return false;

        foreach (ReservedArea reservedArea in reservedAreas)
        {
            if (reservedArea == null)
                continue;

            if (reservedArea.Overlaps(position, clusterRadius))
                return true;
        }

        return false;
    }
}
