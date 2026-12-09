
using UnityEngine;
using UnityEngine.Serialization;

public class MineralSpawner : MonoBehaviour
{
    [Header("Resource")]
    [SerializeField] private RockResource rockPrefab;
    public ResourceDefinition Resource => rockPrefab != null ? rockPrefab.Resource : null;

    [SerializeField, Min(1)]
    private int rockCount = 5;

    [Header("Scale")]
    [SerializeField] private float minScale = 0.8f;
    [SerializeField] private float maxScale = 1.2f;

    [Header("Resource Rewards")]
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

    [Header("Durability")]
    [SerializeField, Min(1)] private int smallHealth = 4;
    [SerializeField, Min(1)] private int mediumHealth = 6;
    [SerializeField, Min(1)] private int largeHealth = 8;

    private ResourceCluster cluster;

    private void Awake()
    {
        cluster = GetComponentInParent<ResourceCluster>();
    }

    private void Start()
    {
        SpawnRocks();
    }

    private void SpawnRocks()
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
            SpawnRock();
        }
    }

    private void SpawnRock()
    {
        Vector3 position = cluster.GetRandomPoint();

        RockResource rock = Instantiate(
            rockPrefab,
            position,
            Quaternion.identity,
            transform
        );

        float scale = Random.Range(
            Mathf.Min(minScale, maxScale),
            Mathf.Max(minScale, maxScale)
        );

        int health;
        int resourceAmount;

        if (scale < 0.95f)
        {
            health = smallHealth;
            resourceAmount = RandomAmount(smallResourceRange);
        }
        else if (scale < 1.1f)
        {
            health = mediumHealth;
            resourceAmount = RandomAmount(mediumResourceRange);
        }
        else
        {
            health = largeHealth;
            resourceAmount = RandomAmount(largeResourceRange);
        }

        rock.Initialize(health, scale);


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

    private int RandomAmount(Vector2Int range)
    {
        int min = Mathf.Max(0, Mathf.Min(range.x, range.y));
        int max = Mathf.Max(min, Mathf.Max(range.x, range.y));

        return Random.Range(min, max + 1);
    }
}
