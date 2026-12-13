using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class RunSaveSession : MonoBehaviour
{
    [SerializeField] private GameCompletionSystem run;
    [SerializeField] private RegionManager regions;
    [SerializeField] private ExpansionSystem expansion;
    [SerializeField] private RerollSystem rerolls;
    [SerializeField] private PlayerCurrency currency;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private CharacterController player;
    [SerializeField] private CarryStackVisual carryStack;
    [SerializeField] private ResourceUnlockSystem resourceUnlocks;
    [SerializeField] private SellZone sellZone;
    [SerializeField] private ResourceValueCalculator sales;
    [SerializeField] private ResourceDefinition[] resources;

    private const float SaveInterval = 5f;
    private readonly Dictionary<string, ResourceDefinition> resourcesById = new();
    private RepeatableUpgrade[] upgrades;
    private float nextSave;
    private bool ready;
    private bool completionWritten;
    private string runId;
    public bool RewardSaved { get; private set; }
    private bool saveRequested;
    private bool lastSaveSucceeded;

    public bool IsManaged { get; private set; }

    public bool TryCheckpoint()
    {
        if (!IsManaged)
            return true;
        Save();
        return lastSaveSucceeded;
    }

    private void Start()
    {
        IsManaged = RunSaveStore.ConsumeLaunch(out RunSaveData snapshot);
        if (!IsManaged || !regions.HasRegion(new HexCoordinates(0, 0)))
            return;

        upgrades = FindObjectsByType<RepeatableUpgrade>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (ResourceDefinition resource in resources)
            resourcesById.Add(resource.SaveId, resource);

        if (snapshot != null)
        {
            if (snapshot.format >= 2)
            {
                if (!expansion.RestoreWorld(snapshot, run.RequiredRegions))
                {
                    Debug.LogError("The saved region layout could not be restored. The save file was preserved.", this);
                    return;
                }
                rerolls.RestoreCount(snapshot.availableRerolls);
            }
            if (snapshot.format >= 3 && !RestoreResources(snapshot))
            {
                Debug.LogError("The saved resource state could not be restored. The save file was preserved.", this);
                return;
            }
            Restore(snapshot);
        }

        runId = string.IsNullOrEmpty(snapshot?.runId) ? Guid.NewGuid().ToString("N") : snapshot.runId;
        ready = true;
        run.StarterWoodRegrew += RequestSave;
        expansion.WorldChanged += RequestSave;
        rerolls.RerollsChanged += OnRerollsChanged;
        Save();
    }

    private void LateUpdate()
    {
        if (saveRequested || (Application.isFocused && Time.unscaledTime >= nextSave))
            Save();
    }

    private void RequestSave() => saveRequested = true;
    private void OnRerollsChanged(int _) => RequestSave();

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
        {
            run.StarterWoodRegrew -= RequestSave;
        }
        if (expansion != null)
            expansion.WorldChanged -= RequestSave;
        if (rerolls != null)
            rerolls.RerollsChanged -= OnRerollsChanged;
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

        sales.RestoreBonusRemainder(snapshot.saleBonusRemainder);
        currency.AddCoins((int)Math.Min(int.MaxValue, snapshot.coins + snapshot.pendingPayout));
        run.RestoreElapsedTime(snapshot.elapsedSeconds);

        foreach (Region region in regions.Regions)
        {
            if (!region.ContainsPoint(snapshot.position) || Mathf.Abs(snapshot.position.y - region.Center.y) >= 2f)
                continue;

            player.enabled = false;
            player.transform.SetPositionAndRotation(snapshot.position, Quaternion.Euler(0f, snapshot.facing, 0f));
            player.enabled = true;
            Physics.SyncTransforms();
            break;
        }
    }

    private bool RestoreResources(RunSaveData snapshot)
    {
        var nodes = new Dictionary<ResourceNode, int>();
        foreach (SavedNodeState state in snapshot.harvestedNodes)
        {
            if (!regions.TryGetRegion(new HexCoordinates(state.q, state.r), out Region region) ||
                state.index < 0 || state.index >= region.GeneratedNodes.Count)
                return false;

            ResourceNode node = region.GeneratedNodes[state.index];
            if (node == null || state.health < 0 || state.health >= node.InitialHealth ||
                !nodes.TryAdd(node, state.health))
                return false;
        }

        foreach (SavedGroundPiece state in snapshot.groundPieces)
        {
            if (state.amount <= 0 || string.IsNullOrEmpty(state.resourceId) ||
                !resourcesById.TryGetValue(state.resourceId, out ResourceDefinition resource) ||
                resource.GroundPiecePrefab == null || resource.GroundPiecePrefab.Resource != resource ||
                !IsFinite(state.position) || !IsFinite(state.velocity) || !IsFinite(state.angularVelocity) ||
                !IsFinite(state.visualScale) || !IsFinite(new Vector3(state.rotation.x, state.rotation.y, state.rotation.z)) ||
                !float.IsFinite(state.rotation.w))
                return false;
        }

        foreach (var node in nodes)
            node.Key.RestoreHealth(node.Value);

        foreach (SavedGroundPiece state in snapshot.groundPieces)
        {
            ResourcePiece piece = Instantiate(resourcesById[state.resourceId].GroundPiecePrefab,
                state.position, state.rotation);
            piece.RestorePickupState(state.amount, state.collectible);
            var visual = piece.GetComponentInChildren<RandomPieceVisualSelector>();
            if (visual != null)
                visual.ApplyVariant(state.visualVariant, state.visualScale);

            Rigidbody body = piece.GetComponent<Rigidbody>();
            body.linearVelocity = state.velocity;
            body.angularVelocity = state.angularVelocity;
            if (state.sleeping)
                body.Sleep();
        }

        Physics.SyncTransforms();
        return true;
    }

    private static bool IsFinite(Vector3 vector) =>
        float.IsFinite(vector.x) && float.IsFinite(vector.y) && float.IsFinite(vector.z);

    private static void CaptureResourceNodes(Region region, RunSaveData snapshot)
    {
        // Generation order defines stable slots. Destroyed nodes leave their slot empty.
        for (int index = 0; index < region.GeneratedNodes.Count; index++)
        {
            ResourceNode node = region.GeneratedNodes[index];
            if (node != null && node.RemainingHealth == node.InitialHealth)
                continue;

            snapshot.harvestedNodes.Add(new SavedNodeState
            {
                q = region.Coordinates.Q,
                r = region.Coordinates.R,
                index = index,
                health = node != null ? node.RemainingHealth : 0
            });
        }
    }

    private static void CaptureGroundPieces(RunSaveData snapshot)
    {
        foreach (ResourcePiece piece in FindObjectsByType<ResourcePiece>(FindObjectsSortMode.None))
        {
            var visual = piece.GetComponentInChildren<RandomPieceVisualSelector>();
            Rigidbody body = piece.GetComponent<Rigidbody>();
            snapshot.groundPieces.Add(new SavedGroundPiece
            {
                resourceId = piece.Resource.SaveId,
                amount = piece.Amount,
                position = body.position,
                rotation = body.rotation,
                velocity = body.linearVelocity,
                angularVelocity = body.angularVelocity,
                collectible = piece.IsCollectible,
                sleeping = body.IsSleeping(),
                visualVariant = visual != null ? visual.VariantIndex : -1,
                visualScale = visual != null ? visual.transform.localScale : Vector3.one
            });
        }
    }

    private void Save()
    {
        saveRequested = false;
        if (!ready || completionWritten)
            return;

        nextSave = Time.unscaledTime + SaveInterval;
        if (run.IsCompleted)
        {
            RewardSaved = PlayerProfile.TryRewardCompletion(RunSaveStore.ProfileDirectory, runId);
            lastSaveSucceeded = completionWritten = RewardSaved &&
                RunSaveStore.Write(new RunSaveData { completed = true, runId = runId });
            return;
        }

        var snapshot = new RunSaveData
        {
            runId = runId,
            seed = run.Seed,
            elapsedSeconds = run.ElapsedSeconds,
            position = player.transform.position,
            facing = player.transform.eulerAngles.y,
            coins = currency.Coins,
            availableRerolls = rerolls.AvailableRerolls
        };

        long pendingBaseValue = sellZone.PendingBaseValue;
        foreach (Region region in regions.Regions)
        {
            CaptureResourceNodes(region, snapshot);
            SellZone station = region.GetComponentInChildren<SellZone>();
            if (station != null && station != sellZone)
                pendingBaseValue += station.PendingBaseValue;
        }
        snapshot.pendingPayout = sales.PreviewPayout(pendingBaseValue, out snapshot.saleBonusRemainder);
        CaptureGroundPieces(snapshot);

        expansion.CaptureWorld(snapshot);
        foreach (var item in inventory.Resources)
            snapshot.inventory.Add(new SavedAmount(item.Key.SaveId, item.Value));
        foreach (RepeatableUpgrade upgrade in upgrades)
            snapshot.upgrades.Add(new SavedAmount(upgrade.GetType().Name, upgrade.CurrentLevel));
        foreach (ResourceDefinition resource in resources)
        {
            if (resourceUnlocks.IsUnlocked(resource))
                snapshot.unlocks.Add(resource.SaveId);
        }

        lastSaveSucceeded = RunSaveStore.Write(snapshot);
    }
}
