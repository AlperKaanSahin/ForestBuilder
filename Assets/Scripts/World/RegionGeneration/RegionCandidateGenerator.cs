using System;
using System.Collections.Generic;
using UnityEngine;

public class RegionCandidateGenerator : MonoBehaviour
{
    [SerializeField] private RegionGenerationSettings settings;
    [SerializeField, Min(1)] private int candidateCount = 3;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public List<RegionData> DebugBiomes(int seed)
    {
        var result = new List<RegionData>();
        var random = new SeededRandom(seed);
        foreach (var biome in settings.Biomes)
        {
            if (biome != null)
                result.Add(new RegionData(biome, 1, random.NextSeed(), null));
        }
        return result;
    }
#endif

    public List<RegionData> GenerateCandidates(int tier, int seed)
    {
        List<RegionData> candidates = new();

        if (settings == null)
        {
            Debug.LogError("Region generation settings missing.");
            return candidates;
        }

        SeededRandom random = new SeededRandom(seed);

        List<BiomeDefinition> availableBiomes = new();

        for (int i = 0; i < settings.Biomes.Count; i++)
        {
            if (RunSeed.BiomeMask != 0 && (RunSeed.BiomeMask & (1 << i)) == 0)
                continue;
            var biome = settings.Biomes[i];
            if (biome != null &&
                biome.IntroducedInGeneration <= RunSeed.GenerationVersion &&
                biome.SelectionWeight > 0f &&
                !availableBiomes.Contains(biome))
            {
                availableBiomes.Add(biome);
            }
        }

        int count = Mathf.Min(candidateCount, availableBiomes.Count);

        for (int i = 0; i < count; i++)
        {
            BiomeDefinition selectedBiome =
                SelectWeightedBiome(availableBiomes, random);

            if (selectedBiome == null)
                break;

            availableBiomes.Remove(selectedBiome);

            List<RegionFeatureDefinition> features =
                SelectFeatures(tier, random);

            RegionData candidate = new RegionData(
                selectedBiome,
                tier,
                random.NextSeed(),
                features
            );

            candidates.Add(candidate);
        }

        return candidates;
    }

    private BiomeDefinition SelectWeightedBiome(
    List<BiomeDefinition> biomes,
    SeededRandom random)
    {
        float totalWeight = 0f;

        foreach (BiomeDefinition biome in biomes)
            totalWeight += Mathf.Max(0f, biome.SelectionWeight);

        if (totalWeight <= 0f)
            return null;

        double roll = random.NextDouble() * totalWeight;

        foreach (BiomeDefinition biome in biomes)
        {
            float weight = Mathf.Max(0f, biome.SelectionWeight);

            if (weight <= 0f)
                continue;

            roll -= weight;

            if (roll < 0)
                return biome;
        }

        return null;
    }   

    private List<RegionFeatureDefinition> SelectFeatures(
        int tier,
        SeededRandom random)
    {
        List<RegionFeatureDefinition> selected = new();
        List<RegionFeatureDefinition> eligible = new();

        foreach (RegionFeatureDefinition feature in settings.Features)
        {
            if (feature == null)
                continue;

            if (feature.MinimumTier > tier)
                continue;

            if (feature.SelectionWeight <= 0f)
                continue;

            eligible.Add(feature);
        }

        if (eligible.Count == 0)
            return selected;

        // Şimdilik her adayda en fazla bir feature bulunabilir.
        float totalWeight = 0f;

        foreach (RegionFeatureDefinition feature in eligible)
            totalWeight += feature.SelectionWeight;

        double roll = random.NextDouble() * totalWeight;

        foreach (RegionFeatureDefinition feature in eligible)
        {
            roll -= feature.SelectionWeight;

            if (roll < 0)
            {
                selected.Add(feature);
                break;
            }
        }

        return selected;
    }

    [ContextMenu("Test Candidate Generation")]
    private void TestCandidates()
    {
        int testSeed = UnityEngine.Random.Range(1, int.MaxValue);

        List<RegionData> candidates =
            GenerateCandidates(1, testSeed);

        Debug.Log($"Test Seed: {testSeed}");

        foreach (RegionData candidate in candidates)
        {
            string featureName = candidate.Features.Count > 0
                ? candidate.Features[0].DisplayName
                : "None";

            Debug.Log(
                $"Biome: {candidate.Biome.DisplayName} | " +
                $"Tier: {candidate.Tier} | " +
                $"Feature: {featureName} | " +
                $"Seed: {candidate.Seed}"
            );
        }
    }
}
