using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class PlayerProfileCheck
{
    private const string SaveKey = "ForestBuilder.TestSaveName";

    [MenuItem("Tools/Forest Builder/Check Player Profile")]
    public static void Run()
    {
        string directory = Path.GetFullPath("Library/ProfileCheck-" + Guid.NewGuid());
        string previous = SessionState.GetString(SaveKey, "");
        string run = Path.Combine(directory, "active-run.json");
        string profile = Path.Combine(directory, "player-profile.json");
        try
        {
            Directory.CreateDirectory(directory);
            SessionState.SetString(SaveKey, run);
            File.WriteAllText(run, JsonUtility.ToJson(new RunSaveData
                { format = 3, generation = 9, seed = 12345, coins = 347 }));
            string snapshot = File.ReadAllText(run);
            var biomes = AssetDatabase.FindAssets("t:BiomeDefinition", new[] { "Assets" })
                .Select(id => AssetDatabase.LoadAssetAtPath<BiomeDefinition>(AssetDatabase.GUIDToAssetPath(id)))
                .ToArray();
            var initial = PlayerProfile.LoadOrCreate(directory);
            var opened = biomes.Where(initial.IsUnlocked).Select(b => b.name).OrderBy(name => name);
            if (biomes.Length != 20 || initial.HexShards != 0 ||
                string.Join(",", opened) != "Creek,Farm,ForestBiome,RockyBiome")
                throw new InvalidDataException("Unexpected starting biomes or balance.");

            File.WriteAllText(profile, File.ReadAllText(profile)
                .Replace("\"hexShards\": 0", "\"hexShards\": 17")
                .Replace("\"Farm\"", "\"Farm\", \"Canyon\""));
            var loaded = PlayerProfile.LoadOrCreate(directory);
            if (loaded.HexShards != 17 || biomes.Count(loaded.IsUnlocked) != 5 ||
                !loaded.IsUnlocked(biomes.Single(b => b.name == "Canyon")))
                throw new InvalidDataException("Profile reload failed.");

            foreach (string invalid in new[] { "broken", "{\"format\":99}" })
            {
                File.WriteAllText(profile, invalid);
                if (PlayerProfile.LoadOrCreate(directory).HexShards != 0 || File.ReadAllText(profile) != invalid)
                    throw new InvalidDataException("Invalid profile was overwritten.");
            }

            var saved = RunSaveStore.Load();
            if (saved?.seed != 12345 || saved.coins != 347 || File.ReadAllText(run) != snapshot)
                throw new InvalidDataException("Continue save failed.");
            string invalidProfile = File.ReadAllText(profile);
            if (PlayerProfile.TryRewardCompletion(directory, "bad") || File.ReadAllText(profile) != invalidProfile)
                throw new InvalidDataException("Invalid profile accepted a reward.");

            string rewards = RunSaveStore.ProfileDirectory;
            saved.runId = Guid.NewGuid().ToString("N");
            if (!RunSaveStore.Write(saved) || RunSaveStore.Load()?.runId != saved.runId ||
                PlayerProfile.LoadOrCreate(rewards).HexShards != 0)
                throw new InvalidDataException("Unfinished run or Continue ID failed.");
            if (!PlayerProfile.TryRewardCompletion(rewards, saved.runId) ||
                !PlayerProfile.TryRewardCompletion(rewards, RunSaveStore.Load().runId) ||
                PlayerProfile.LoadOrCreate(rewards).HexShards != 100)
                throw new InvalidDataException("Duplicate completion reward.");
            saved.runId = Guid.NewGuid().ToString("N");
            if (!RunSaveStore.Write(saved) || RunSaveStore.Load()?.seed != 12345 ||
                !PlayerProfile.TryRewardCompletion(rewards, RunSaveStore.Load().runId) ||
                PlayerProfile.LoadOrCreate(rewards).HexShards != 200)
                throw new InvalidDataException("Same-seed replay reward failed.");
            var wallet = PlayerProfile.LoadOrCreate(rewards);
            var locked = biomes.Where(b => !wallet.IsUnlocked(b)).ToArray();
            if (!wallet.TryUnlock(rewards, locked[0]) || wallet.TryUnlock(rewards, locked[0]) ||
                !wallet.TryUnlock(rewards, locked[1]) || wallet.TryUnlock(rewards, locked[2]))
                throw new InvalidDataException("Purchase validation failed.");
            wallet = PlayerProfile.LoadOrCreate(rewards);
            if (wallet.HexShards != 0 || !wallet.IsUnlocked(locked[0]) || !wallet.IsUnlocked(locked[1]))
                throw new InvalidDataException("Purchase reload failed.");
            Debug.Log("PROFILE PASS: starters, Continue, invalid data, rewards, unlocks and reload.");
        }
        finally
        {
            SessionState.SetString(SaveKey, previous);
            File.Delete(run);
            File.Delete(profile);
            File.Delete(Path.Combine(run + ".profile", "player-profile.json"));
            if (Directory.Exists(run + ".profile"))
                Directory.Delete(run + ".profile");
            Directory.Delete(directory);
        }
    }
}
