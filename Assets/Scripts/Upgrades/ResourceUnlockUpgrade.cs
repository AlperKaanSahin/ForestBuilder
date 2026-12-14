using UnityEngine;

public class ResourceUnlockUpgrade : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerCurrency playerCurrency;
    [SerializeField] private ResourceUnlockSystem resourceUnlockSystem;

    [Header("Upgrade")]
    [SerializeField] private ResourceDefinition resourceToUnlock;
    [SerializeField, Tooltip("Legacy runs (v1-9)")] private int cost = 30;

    public int Cost => RunSeed.UsesResourceEconomy && resourceToUnlock ? resourceToUnlock.UnlockCost : cost;
    public ResourceDefinition ResourceToUnlock => resourceToUnlock;

    public bool IsUnlocked =>
        resourceUnlockSystem.IsUnlocked(resourceToUnlock);

    public void InitializeFrom(ResourceUnlockUpgrade source, ResourceDefinition resource, int price)
    {
        playerCurrency = source.playerCurrency;
        resourceUnlockSystem = source.resourceUnlockSystem;
        resourceToUnlock = resource;
        cost = price;
    }

    public bool TryPurchase()
    {
        if (IsUnlocked)
            return false;

        if (!playerCurrency.TrySpendCoins(Cost))
            return false;

        resourceUnlockSystem.Unlock(resourceToUnlock);

        return true;
    }
}
