using System;
using System.Collections.Generic;
using UnityEngine;

public class ExpansionSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerCurrency playerCurrency;
    [SerializeField] private RegionFactory regionFactory;
    [SerializeField] private RegionCandidateGenerator candidateGenerator;
    [SerializeField] private RerollSystem rerollSystem;

    [Header("Expansion Cost")]
    [SerializeField, Min(1)] private int startingCost = 50;
    [SerializeField, Min(0)] private int costIncrease = 50;

    private readonly Dictionary<Vector2Int, RegionOffer> offers = new();
    private readonly List<SavedExpansion> expansions = new();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public List<RegionData> DebugBiomes(RegionOffer offer) =>
        candidateGenerator.DebugBiomes(RunSeed.OfferSeed(offer.Coordinates, offer.RerollIndex));
#endif

    public int ExpansionCount => expansions.Count;
    public event Action WorldChanged;

    public int CurrentCost =>
        startingCost + ExpansionCount * costIncrease;

    public bool CanAffordExpansion =>
        playerCurrency != null &&
        playerCurrency.Coins >= CurrentCost;

    public bool TryExpand(
        HexCoordinates coordinates,
        RegionData data)
    {
        if (playerCurrency == null || regionFactory == null)
        {
            Debug.LogError("ExpansionSystem references are missing.");
            return false;
        }

        if (data == null || data.Biome == null || !regionFactory.CanCreateRegion(coordinates))
            return false;

        Vector2Int key = Key(coordinates);
        if (!offers.TryGetValue(key, out RegionOffer offer))
            return false;

        int selectedIndex = -1;
        for (int index = 0; index < offer.Candidates.Count; index++)
        {
            if (offer.Candidates[index] == data)
                selectedIndex = index;
        }
        var saved = new SavedExpansion(new SavedOffer(coordinates, offer.RerollIndex), selectedIndex);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (selectedIndex < 0 && DeveloperPanel.AllBiomes)
        {
            var match = DebugBiomes(offer).Find(x => x.Biome == data.Biome && x.Seed == data.Seed);
            if (match == null) return false;
            saved.debugBiome = match.Biome.name;
        }
        else
#endif
        if (selectedIndex < 0)
            return false;

        int cost = CurrentCost;

        if (!playerCurrency.TrySpendCoins(cost))
        {
            Debug.Log("Not enough coins to expand.");
            return false;
        }

        Region newRegion = regionFactory.CreateRegion(
            coordinates,
            data
        );

        if (newRegion == null)
        {
            playerCurrency.AddCoins(cost);

            Debug.LogWarning(
                "Expansion failed. Coins refunded."
            );

            return false;
        }

        expansions.Add(saved);
        offers.Remove(key);
        WorldChanged?.Invoke();

        Debug.Log(
            $"Expansion successful | " +
            $"Cost: {cost} | " +
            $"Total expansions: {ExpansionCount} | " +
            $"Next cost: {CurrentCost}"
        );

        return true;
    }
    public RegionOffer GetOrCreateOffer(HexCoordinates coordinates)
    {
        Vector2Int key = Key(coordinates);

        if (offers.TryGetValue(key, out RegionOffer existingOffer))
            return existingOffer;

        if (candidateGenerator == null)
        {
            Debug.LogError("CandidateGenerator reference is missing.");
            return null;
        }

        RegionOffer offer = GenerateOffer(new SavedOffer(coordinates, 0));
        if (offer.Candidates.Count == 0)
        {
            Debug.LogWarning("No candidates generated.");
            return null;
        }

        offers.Add(key, offer);

        return offer;
    }
    public bool TryReroll(HexCoordinates coordinates)
    {
        Vector2Int key = Key(coordinates);

        if (!offers.TryGetValue(key, out RegionOffer offer))
            return false;

        if (candidateGenerator == null || rerollSystem == null)
            return false;

        if (rerollSystem.AvailableRerolls <= 0 || offer.RerollIndex == int.MaxValue)
            return false;

        int seed = RunSeed.OfferSeed(coordinates, offer.RerollIndex + 1);

        List<RegionData> newCandidates =
            candidateGenerator.GenerateCandidates(1, seed);

        if (newCandidates.Count == 0)
            return false;

        if (!rerollSystem.TrySpendReroll())
            return false;

        offer.UpdateCandidates(newCandidates);
        WorldChanged?.Invoke();

        Debug.Log(
            $"Region offer rerolled: ({coordinates.Q}, {coordinates.R})"
        );

        return true;
    }

    public void CaptureWorld(RunSaveData snapshot)
    {
        snapshot.expansions.AddRange(expansions);
        foreach (RegionOffer offer in offers.Values)
        {
            if (offer.RerollIndex > 0)
                snapshot.rerolledOffers.Add(new SavedOffer(offer.Coordinates, offer.RerollIndex));
        }
    }

    public bool RestoreWorld(RunSaveData snapshot, int regionLimit)
    {
        if (snapshot.expansions.Count >= regionLimit || snapshot.rerolledOffers.Count > regionLimit * 6)
            return false;

        var visited = new HashSet<Vector2Int> { Vector2Int.zero };
        var selections = new List<RegionData>();
        foreach (SavedExpansion expansion in snapshot.expansions)
        {
            SavedOffer saved = expansion.offer;
            if (!IsFrontier(saved, visited, regionLimit) || !visited.Add(Key(saved.Coordinates)))
                return false;

            RegionOffer offer = GenerateOffer(saved);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!string.IsNullOrEmpty(expansion.debugBiome))
            {
                var match = DebugBiomes(offer).Find(x => x.Biome.name == expansion.debugBiome);
                if (match == null) return false;
                selections.Add(match);
                continue;
            }
#endif
            if (expansion.candidateIndex < 0 || expansion.candidateIndex >= offer.Candidates.Count)
                return false;
            selections.Add(offer.Candidates[expansion.candidateIndex]);
        }

        var restoredOffers = new Dictionary<Vector2Int, RegionOffer>();
        foreach (SavedOffer saved in snapshot.rerolledOffers)
        {
            Vector2Int key = Key(saved.Coordinates);
            if (saved.rerollIndex <= 0 || visited.Contains(key) ||
                restoredOffers.ContainsKey(key) || !IsFrontier(saved, visited, regionLimit))
                return false;

            RegionOffer offer = GenerateOffer(saved);
            if (offer.Candidates.Count == 0)
                return false;
            restoredOffers.Add(key, offer);
        }

        for (int index = 0; index < selections.Count; index++)
        {
            SavedExpansion expansion = snapshot.expansions[index];
            if (regionFactory.CreateRegion(expansion.offer.Coordinates, selections[index]) == null)
                return false;
            expansions.Add(expansion);
        }

        foreach (var item in restoredOffers)
            offers.Add(item.Key, item.Value);
        return true;
    }

    private RegionOffer GenerateOffer(SavedOffer saved)
    {
        int seed = RunSeed.OfferSeed(saved.Coordinates, saved.rerollIndex);
        return new RegionOffer(saved.Coordinates, candidateGenerator.GenerateCandidates(1, seed), saved.rerollIndex);
    }

    private static bool IsFrontier(SavedOffer saved, HashSet<Vector2Int> visited, int limit)
    {
        if (saved.rerollIndex < 0 || Math.Abs((long)saved.q) > limit || Math.Abs((long)saved.r) > limit)
            return false;

        for (int direction = 0; direction < 6; direction++)
        {
            if (visited.Contains(Key(saved.Coordinates.GetNeighbor((HexDirection)direction))))
                return true;
        }
        return false;
    }

    private static Vector2Int Key(HexCoordinates coordinates) => new(coordinates.Q, coordinates.R);
}
