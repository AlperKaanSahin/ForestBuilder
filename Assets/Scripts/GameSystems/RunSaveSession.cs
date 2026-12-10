using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class RunSaveSession : MonoBehaviour
{
    [SerializeField] private GameCompletionSystem run;
    [SerializeField] private RegionManager regions;
    [SerializeField] private PlayerCurrency currency;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private CharacterController player;
    [SerializeField] private CarryStackVisual carryStack;
    [SerializeField] private ResourceUnlockSystem resourceUnlocks;
    [SerializeField] private SellZone sellZone;
    [SerializeField] private ResourceDefinition[] resources;

    private const float SaveInterval = 5f;
    private readonly Dictionary<string, ResourceDefinition> resourcesById = new();
    private RepeatableUpgrade[] upgrades;
    private float nextSave;
    private bool ready;
    private bool completionWritten;

    public bool IsManaged { get; private set; }

    private void Start()
    {
        IsManaged = RunSaveStore.ConsumeLaunch(out RunSaveData snapshot);
        if (!IsManaged || !regions.HasRegion(new HexCoordinates(0, 0)))
            return;

        upgrades = FindObjectsByType<RepeatableUpgrade>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (ResourceDefinition resource in resources)
            resourcesById.Add(resource.SaveId, resource);

        if (snapshot != null)
            Restore(snapshot);

        ready = true;
        run.GameCompleted += Save;
        Save();
    }

    private void LateUpdate()
    {
        if (Application.isFocused && Time.unscaledTime >= nextSave)
            Save();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            Save();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused)
            Save();
    }

    private void OnApplicationQuit() => Save();

    private void OnDestroy()
    {
        if (run != null)
            run.GameCompleted -= Save;
    }

    private void Restore(RunSaveData snapshot)
    {
        foreach (RepeatableUpgrade upgrade in upgrades)
        {
            foreach (SavedAmount entry in snapshot.upgrades)
            {
                if (entry.id == upgrade.GetType().Name)
                    upgrade.RestoreLevel(entry.amount);
            }
        }

        foreach (string id in snapshot.unlocks)
        {
            if (!string.IsNullOrEmpty(id) && resourcesById.TryGetValue(id, out ResourceDefinition resource))
                resourceUnlocks.Unlock(resource);
        }

        foreach (SavedAmount entry in snapshot.inventory)
        {
            if (string.IsNullOrEmpty(entry.id) || !resourcesById.TryGetValue(entry.id, out ResourceDefinition resource) ||
                entry.amount <= 0 || entry.amount > inventory.MaxCapacity - inventory.TotalAmount ||
                !inventory.TryAddResource(resource, entry.amount))
                continue;

            for (int i = 0; i < entry.amount; i++)
                carryStack.AddResource(resource);
        }

        currency.AddCoins((int)Math.Min(int.MaxValue, snapshot.coins + snapshot.pendingPayout));
        run.RestoreElapsedTime(snapshot.elapsedSeconds);

        // Expanded regions will be restored in a later save format.
        if (regions.TryGetRegion(new HexCoordinates(0, 0), out Region start) &&
            start.ContainsPoint(snapshot.position) && Mathf.Abs(snapshot.position.y - start.Center.y) < 2f)
        {
            player.enabled = false;
            player.transform.SetPositionAndRotation(snapshot.position, Quaternion.Euler(0f, snapshot.facing, 0f));
            player.enabled = true;
            Physics.SyncTransforms();
        }
    }

    private void Save()
    {
        if (!ready || completionWritten)
            return;

        nextSave = Time.unscaledTime + SaveInterval;
        if (run.IsCompleted)
        {
            completionWritten = RunSaveStore.Write(new RunSaveData { completed = true });
            return;
        }

        var snapshot = new RunSaveData
        {
            seed = run.Seed,
            elapsedSeconds = run.ElapsedSeconds,
            position = player.transform.position,
            facing = player.transform.eulerAngles.y,
            coins = currency.Coins,
            pendingPayout = sellZone.PendingPayout
        };

        foreach (var item in inventory.Resources)
            snapshot.inventory.Add(new SavedAmount(item.Key.SaveId, item.Value));
        foreach (RepeatableUpgrade upgrade in upgrades)
            snapshot.upgrades.Add(new SavedAmount(upgrade.GetType().Name, upgrade.CurrentLevel));
        foreach (ResourceDefinition resource in resources)
        {
            if (resourceUnlocks.IsUnlocked(resource))
                snapshot.unlocks.Add(resource.SaveId);
        }

        RunSaveStore.Write(snapshot);
    }
}
