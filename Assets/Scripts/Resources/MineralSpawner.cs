
using UnityEngine;
using UnityEngine.Serialization;

public class MineralSpawner : MonoBehaviour, IClusterResourceSource
{
    [Header("Resource")]
    [SerializeField] private RockResource rockPrefab;
    public ResourceDefinition Resource => rockPrefab != null ? rockPrefab.Resource : null;

    [SerializeField, Min(1)]
    private int rockCount = 5;

    [SerializeField] private Vector3[] localSpawnPoints = System.Array.Empty<Vector3>();
    [SerializeField, Min(0f)] private float spawnJitter;

    [Header("Scale")]
    [SerializeField] private float minScale = 0.8f;
    [SerializeField] private float maxScale = 1.2f;

    [Header("Legacy rewards (v1-9 only)")]
    [FormerlySerializedAs("smallStoneRange")]
    [SerializeField]
    private Vector2Int smallResourceRange =
        new Vector2Int(2, 3);

    [FormerlySerializedAs("mediumStoneRange")]
    [SerializeField]
    private Vector2Int mediumResourceRange =
        new Vector2Int(3, 5);

    [FormerlySerializedAs("largeStoneRange")]
    [SerializeField]
    private Vector2Int largeResourceRange =
        new Vector2Int(5, 7);

    [Header("Legacy durability (v1-9 only)")]
    [SerializeField, Min(1)] private int smallHealth = 4;
    [SerializeField, Min(1)] private int mediumHealth = 6;
    [SerializeField, Min(1)] private int largeHealth = 8;

    public void CollectResources(System.Action<ResourceDefinition> add)
    {
        add(Resource);
    }

    public void Spawn(ResourceCluster cluster, SeededRandom random)
    {
        if (cluster == null || rockPrefab == null)
        {
            Debug.LogWarning(
                "RockSpawner: Missing cluster or rock prefab.",
                this
            );
            return;
        }

        for (int i = 0; i < rockCount; i++)
        {
            Vector3 position;
            if (i < localSpawnPoints.Length)
            {
                // Use the same seeded circle sample as free placement to preserve subsequent rolls.
                Vector2 offset = random.InsideUnitCircle() * spawnJitter;
                position = transform.TransformPoint(localSpawnPoints[i] + new Vector3(offset.x, 0f, offset.y));
            }
            else
            {
                position = cluster.GetRandomPoint(random);
            }

            SpawnRock(position, random);
        }
    }

    private void SpawnRock(Vector3 position, SeededRandom random)
    {
        RockResource rock = Instantiate(
            rockPrefab,
            position,
            Quaternion.identity,
            transform
        );

        float scale = random.Range(
            Mathf.Min(minScale, maxScale),
            Mathf.Max(minScale, maxScale)
        );

        int health;
        int resourceAmount;

        if (RunSeed.UsesResourceEconomy)
        {
            var rule = rock.Resource.ForScale(scale, 1.1f);
            health = rule.health;
            resourceAmount = rule.Roll(random);
        }
        else if (scale < 0.95f)
        {
            health = smallHealth;
            resourceAmount = RandomAmount(smallResourceRange, random);
        }
        else if (scale < 1.1f)
        {
            health = mediumHealth;
            resourceAmount = RandomAmount(mediumResourceRange, random);
        }
        else
        {
            health = largeHealth;
            resourceAmount = RandomAmount(largeResourceRange, random);
        }

        rock.Initialize(health, scale, random);


        ResourceDropper dropper =
            rock.GetComponent<ResourceDropper>();

        if (dropper != null)
        {
            dropper.Initialize(resourceAmount);
        }
        else
        {
            Debug.LogWarning(
                $"ResourceDropper missing on {rock.name}.",
                rock
            );
        }
    }

    private int RandomAmount(Vector2Int range, SeededRandom random)
    {
        int min = Mathf.Max(0, Mathf.Min(range.x, range.y));
        int max = Mathf.Max(min, Mathf.Max(range.x, range.y));

        return random.Range(min, max + 1);
    }
}
