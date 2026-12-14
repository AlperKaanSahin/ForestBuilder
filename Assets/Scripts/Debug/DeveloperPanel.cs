
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class DeveloperPanel : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject panelRoot;

    [Header("Currency")]
    [SerializeField] private PlayerCurrency playerCurrency;

    [Header("Upgrades")]
    [SerializeField] private RepeatableUpgrade movementSpeedUpgrade;
    [SerializeField] private RepeatableUpgrade harvestPowerUpgrade;
    [SerializeField] private RepeatableUpgrade carryCapacityUpgrade;

    [Header("Progression")]
    [SerializeField] private RerollSystem rerollSystem;

    [SerializeField] private ResourceUnlockSystem resourceUnlockSystem;
    [SerializeField] private ResourceDefinition stoneResource;

    [Header("Developer Resource Unlocks")]
    [SerializeField]
    private ResourceDefinition[] allResources;

    [SerializeField] private ResourceNode[] harvestPrefabs;

    public PlayerCurrency Currency => playerCurrency;

    public RepeatableUpgrade MovementSpeedUpgrade => movementSpeedUpgrade;
    public RepeatableUpgrade HarvestPowerUpgrade => harvestPowerUpgrade;
    public RepeatableUpgrade CarryCapacityUpgrade => carryCapacityUpgrade;

    private void Awake()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);

#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
        gameObject.SetActive(false);
#endif
    }

    private void Update()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD

        bool togglePressed = false;

#if ENABLE_INPUT_SYSTEM
        togglePressed =
            Keyboard.current != null &&
            Keyboard.current.f1Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        togglePressed = Input.GetKeyDown(KeyCode.F1);
#endif

        if (togglePressed && panelRoot != null)
        {
            panelRoot.transform.SetAsLastSibling();
            panelRoot.SetActive(!panelRoot.activeSelf);
        }

#endif
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD

    // Currency

    public void Add100Coins()
    {
        playerCurrency?.AddCoins(100);
    }

    public void Add1000Coins()
    {
        playerCurrency?.AddCoins(1000);
    }

    public void Add10000Coins()
    {
        playerCurrency?.AddCoins(10000);
    }

    // Upgrade +1

    public void SpeedPlus()
    {
        movementSpeedUpgrade?.DebugLevelUp();
    }

    public void HarvestPlus()
    {
        harvestPowerUpgrade?.DebugLevelUp();
    }

    public void CapacityPlus()
    {
        carryCapacityUpgrade?.DebugLevelUp();
    }

    // Upgrade MAX

    private void MaxUpgrade(RepeatableUpgrade upgrade)
    {
        if (upgrade == null)
            return;

        while (!upgrade.IsMaxLevel)
        {
            if (!upgrade.DebugLevelUp())
                break;
        }
    }

    public void SpeedMax()
    {
        MaxUpgrade(movementSpeedUpgrade);
    }

    public void HarvestMax()
    {
        MaxUpgrade(harvestPowerUpgrade);
    }

    public void CapacityMax()
    {
        MaxUpgrade(carryCapacityUpgrade);
    }

    public void MaxAllUpgrades()
    {
        foreach (var upgrade in FindObjectsByType<RepeatableUpgrade>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
            MaxUpgrade(upgrade);
    }

    public ResourceDefinition[] AvailableResources => allResources;

    public static bool AllBiomes { get; set; } = true;

    private int spawnSeed;

    public int SpawnNodes(ResourceDefinition resource, int amount)
    {
        var pickup = FindFirstObjectByType<ResourcePickup>();
        if (!pickup || !resource || harvestPrefabs == null) return 0;
        var prefab = System.Array.Find(harvestPrefabs, n => n && n.Resource == resource);
        if (!prefab) return 0;

        Transform player = pickup.transform;
        int spawned = 0;
        int requested = Mathf.Clamp(amount, 1, 10);
        for (int i = 0; i < 24 && spawned < requested; i++)
        {
            float angle = i < 8 ? i * 45f : (i - 8) * 22.5f;
            Vector3 direction = Quaternion.Euler(0, angle, 0) * player.forward;
            Vector3 origin = player.position + direction * (i < 8 ? 4f : 8f) + Vector3.up * 4f;
            if (!Physics.Raycast(origin, Vector3.down, out var hit, 8f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                !hit.collider.CompareTag("Ground"))
                continue;

            bool blocked = false;
            foreach (var collider in Physics.OverlapSphere(hit.point + Vector3.up * .6f, 1.35f,
                         Physics.AllLayers, QueryTriggerInteraction.Collide))
            {
                if (collider.CompareTag("Ground")) continue;
                if (collider.isTrigger && !collider.GetComponentInParent<ResourceNode>()) continue;
                blocked = true;
                break;
            }
            if (blocked) continue;

            var node = Instantiate(prefab, hit.point, Quaternion.identity);
            var random = new SeededRandom(++spawnSeed);
            var rule = resource.Standard;
            switch (node)
            {
                case FishingSpot fish:
                    fish.Initialize(random);
                    break;
                case CropResource crop:
                    crop.Initialize(random);
                    break;
                case TreeResource tree:
                    tree.Initialize(rule.health, 1f, random);
                    tree.GetComponent<ResourceDropper>().Initialize(rule.Roll(random));
                    break;
                case RockResource rock:
                    rock.Initialize(rule.health, 1f, random);
                    rock.GetComponent<ResourceDropper>().Initialize(rule.Roll(random));
                    break;
                default:
                    Destroy(node.gameObject);
                    return spawned;
            }
            spawned++;
        }
        return spawned;
    }

    public int SpawnPieces(ResourceDefinition resource, int amount)
    {
        var pickup = FindFirstObjectByType<ResourcePickup>();
        if (pickup == null || resource == null || resource.GroundPiecePrefab == null)
            return 0;

        Transform player = pickup.transform;
        float distance = pickup.PickupRadius + 1.25f;
        for (int i = 0; i < 12; i++)
        {
            Vector3 direction = Quaternion.Euler(0, i * 30, 0) * player.forward;
            Vector3 origin = player.position + direction * distance + Vector3.up * 4f;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 8f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                !hit.collider.CompareTag("Ground"))
                continue;

            int count = Mathf.Clamp(amount, 1, 10);
            var box = resource.GroundPiecePrefab.GetComponent<BoxCollider>();
            var size = box ? Vector3.Scale(box.size, box.transform.localScale) : Vector3.zero;
            float spacing = Mathf.Max(.35f, Mathf.Max(size.x, size.z) + .05f);
            for (int j = 0; j < count; j++)
            {
                Vector3 offset = player.right * ((j % 3 - 1) * spacing) +
                                 Vector3.up * (.5f + Mathf.Max(.4f, size.y + .05f) * (j / 3));
                Instantiate(resource.GroundPiecePrefab, hit.point + offset, Quaternion.identity);
            }
            return count;
        }

        return 0;
    }

    // Reroll

    public void AddRerolls()
    {
        rerollSystem?.GrantRerolls(5);
    }

    //Unlock System
    public void UnlockStone()
    {
        if (resourceUnlockSystem == null || stoneResource == null)
        {
            Debug.LogWarning("Stone unlock references are missing.");
            return;
        }

        if (resourceUnlockSystem.IsUnlocked(stoneResource))
        {
            Debug.Log("Stone is already unlocked.");
            return;
        }

        if (resourceUnlockSystem.Unlock(stoneResource))
        {
            Debug.Log("Stone unlocked through Developer Panel.");
        }
    }

    public void UnlockAllResources()
    {
        if (resourceUnlockSystem == null)
        {
            Debug.LogWarning(
                "ResourceUnlockSystem reference is missing."
            );
            return;
        }

        if (allResources == null || allResources.Length == 0)
        {
            Debug.LogWarning(
                "No resources assigned to Developer Panel."
            );
            return;
        }

        int unlockedCount = 0;

        foreach (ResourceDefinition resource in allResources)
        {
            if (resource == null)
                continue;

            if (resourceUnlockSystem.IsUnlocked(resource))
                continue;

            if (resourceUnlockSystem.Unlock(resource))
            {
                unlockedCount++;
            }
        }

        Debug.Log(
            $"Developer Panel: {unlockedCount} resources unlocked."
        );
    }


#endif
}
