using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public sealed class PlayerProfile
{
    // BiomeDefinition asset names are persistent keys. Migrate them if renamed.
    private static readonly string[] Starters = { "ForestBiome", "RockyBiome", "Farm", "Creek" };
    [SerializeField] private int format;
    [SerializeField] private int hexShards;
    [SerializeField] private string lastRewardedRun;
    private bool temporary;
    public const int CompletionReward = 100;
    [SerializeField] private List<string> unlockedBiomes;

    public int HexShards => hexShards;
    public bool IsUnlocked(BiomeDefinition biome) => biome && unlockedBiomes.Contains(biome.name);

    public int UnlockCost => 100 * (1 + (unlockedBiomes.Count - Starters.Length) / 4);

    public bool TryUnlock(string directory, BiomeDefinition biome)
    {
        if (temporary || !biome || IsUnlocked(biome) || hexShards < UnlockCost)
            return false;
        int cost = UnlockCost;
        hexShards -= cost;
        unlockedBiomes.Add(biome.name);
        if (Save(directory))
            return true;
        unlockedBiomes.Remove(biome.name);
        hexShards += cost;
        return false;
    }

    public static bool TryRewardCompletion(string directory, string runId)
    {
        if (string.IsNullOrEmpty(runId))
            return false;
        var profile = LoadOrCreate(directory);
        if (profile.temporary)
            return false;
        // Only one active run exists. Retrying its final save must be idempotent.
        if (profile.lastRewardedRun == runId)
            return true;
        if (profile.hexShards > int.MaxValue - CompletionReward)
            return false;

        profile.lastRewardedRun = runId;
        profile.hexShards += CompletionReward;
        return profile.Save(directory);
    }

    private bool Save(string directory)
    {
        string path = Path.Combine(directory, "player-profile.json");
        try
        {
            File.WriteAllText(path + ".tmp", JsonUtility.ToJson(this, true));
            File.Replace(path + ".tmp", path, null);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning($"Could not save profile: {e.Message}");
            return false;
        }
    }

    public static PlayerProfile LoadOrCreate(string directory)
    {
        var initial = new PlayerProfile { format = 1, hexShards = 0, unlockedBiomes = new(Starters) };
        string path = Path.Combine(directory, "player-profile.json");
        try
        {
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(path + ".tmp", JsonUtility.ToJson(initial, true));
                File.Move(path + ".tmp", path);
                return initial;
            }

            var saved = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(path));
            if (saved == null || saved.format != 1 || saved.hexShards < 0 ||
                saved.unlockedBiomes == null || !Array.TrueForAll(Starters, saved.unlockedBiomes.Contains))
                throw new InvalidDataException("Invalid or unsupported profile.");
            return saved;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
                                  e is InvalidDataException || e is ArgumentException)
        {
            Debug.LogWarning($"Using a temporary player profile. {e.Message}");
            initial.temporary = true;
            return initial;
        }
    }
}
