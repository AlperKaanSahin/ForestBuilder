using System.Collections.Generic;
using UnityEngine;

public class TreeSpawner : MonoBehaviour, IClusterResourceSource
{
    [Header("Tree")]
    [SerializeField] private TreeResource treePrefab;
    public ResourceDefinition Resource => treePrefab != null ? treePrefab.Resource : null;
    [SerializeField] private int treeCount = 15;

    [Header("Spawn Restrictions")]
    [SerializeField] private float noSpawnRadius = 1.5f;
    [SerializeField] private int maxSpawnAttempts = 30;

    [Header("Scale")]
    [SerializeField] private float minScale = 0.8f;
    [SerializeField] private float maxScale = 1.3f;

    [Header("Legacy rewards (v1-9 only)")]
    [SerializeField] private Vector2Int smallWoodRange = new Vector2Int(3, 4);
    [SerializeField] private Vector2Int mediumWoodRange = new Vector2Int(5, 6);
    [SerializeField] private Vector2Int largeWoodRange = new Vector2Int(7, 9);

    public void CollectResources(System.Action<ResourceDefinition> add)
    {
        add(Resource);
    }

    public void Spawn(ResourceCluster cluster, SeededRandom random)
    {
        if (treePrefab == null)
            return;

        List<Vector3> positions = new List<Vector3>(treeCount);
        float minimumDistanceSquared = noSpawnRadius * noSpawnRadius;
        for (int i = 0; i < treeCount; i++)
        {
            for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
            {
                Vector3 position = cluster.GetRandomPoint(random);
                if (positions.Exists(other => (other - position).sqrMagnitude < minimumDistanceSquared))
                    continue;

                positions.Add(position);
                SpawnTree(position, random);
                break;
            }
        }
    }

    private void SpawnTree(Vector3 spawnPosition, SeededRandom random)
    {
        TreeResource tree = Instantiate(
            treePrefab,
            spawnPosition,
            Quaternion.identity,
            transform
        );

        float scale = random.Range(minScale, maxScale);

        int health;
        int woodAmount;

        if (RunSeed.UsesResourceEconomy)
        {
            var rule = tree.Resource.ForScale(scale, 1.15f);
            health = rule.health;
            woodAmount = rule.Roll(random);
        }
        else if (scale < 0.95f)
        {
            health = 3;
            woodAmount = random.Range(
                smallWoodRange.x,
                smallWoodRange.y + 1
            );
        }
        else if (scale < 1.15f)
        {
            health = 4;
            woodAmount = random.Range(
                mediumWoodRange.x,
                mediumWoodRange.y + 1
            );
        }
        else
        {
            health = 5;
            woodAmount = random.Range(
                largeWoodRange.x,
                largeWoodRange.y + 1
            );
        }

        tree.Initialize(health, scale, random);

        ResourceDropper resourceDropper =
            tree.GetComponent<ResourceDropper>();

        if (resourceDropper != null)
        {
            resourceDropper.Initialize(woodAmount);
        }
    }

}
