using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SeedReplayCheck
{
    private const int TestSeed = -12345678;
    private static readonly HexCoordinates[] Targets = { new(0, -1), new(1, 0) };
    private static readonly FieldInfo HealthField =
        typeof(ResourceNode).GetField("currentHealth", BindingFlags.Instance | BindingFlags.NonPublic);
    private static List<string> firstSnapshot;
    private static int pass;
    private static double deadline;

    [MenuItem("Forest Builder/Verify Seed Replay")]
    private static void Verify()
    {
        if (!EditorApplication.isPlaying || pass != 0)
            return;

        pass = 1;
        deadline = EditorApplication.timeSinceStartup + 30;
        EditorApplication.update += CompareRuns;
        SceneManager.LoadSceneAsync("MainMenu");
    }

    [MenuItem("Forest Builder/Verify Seed Replay", true)]
    private static bool CanVerify() => EditorApplication.isPlaying && pass == 0;

    private static void CompareRuns()
    {
        try
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup > deadline)
                throw new InvalidOperationException("Seed replay check timed out before the scene loaded.");

            if (pass == 1 || pass == 3)
            {
                MainMenu menu = UnityEngine.Object.FindFirstObjectByType<MainMenu>();
                if (menu == null)
                    return;

                // LocalSaveCheck covers the menu. Keep this replay outside the active save slot.
                RunSeed.Begin(TestSeed, biomeMask: 0x33);
                SceneManager.LoadSceneAsync("SampleScene");
                pass++;
                return;
            }

            RegionManager manager = UnityEngine.Object.FindFirstObjectByType<RegionManager>();
            if (manager == null || manager.RegionCount != 1)
                return;

            if (RunSeed.Value != TestSeed || RunSeed.BiomeMask != 0x33)
                throw new InvalidOperationException("Replay did not retain its seed and biome pool.");

            List<string> snapshot = Capture(manager, reverseOrder: pass == 4);
            if (pass == 2)
            {
                firstSnapshot = snapshot;
                pass = 3;
                SceneManager.LoadSceneAsync("MainMenu");
                return;
            }

            if (!firstSnapshot.SequenceEqual(snapshot))
                throw new InvalidOperationException("Seed replay differs across the two runs.");

            Debug.Log($"Seed replay passed: {snapshot.Count} matching cards and resource nodes across two runs.");
            Stop();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Stop();
        }
    }

    private static List<string> Capture(RegionManager manager, bool reverseOrder)
    {
        var snapshot = new List<string>();
        ExpansionSystem expansions = UnityEngine.Object.FindFirstObjectByType<ExpansionSystem>();
        PlayerCurrency currency = UnityEngine.Object.FindFirstObjectByType<PlayerCurrency>();
        currency.AddCoins(10000);

        IEnumerable<HexCoordinates> targets = reverseOrder ? Targets.Reverse() : Targets;
        foreach (HexCoordinates target in targets)
        {
            RegionOffer offer = expansions.GetOrCreateOffer(target);
            if (offer == null || offer.Candidates.Count != 3)
                throw new InvalidOperationException("Expected three region candidates.");

            RecordOffer(snapshot, offer);
            if (!expansions.TryReroll(target))
                throw new InvalidOperationException("Could not reroll the offered regions.");
            RecordOffer(snapshot, offer);

            if (!expansions.TryExpand(target, offer.Candidates[0]))
                throw new InvalidOperationException("Could not buy a region during the test.");
        }

        foreach (Region region in manager.Regions)
        {
            ResourceNode[] nodes = region.GetComponentsInChildren<ResourceNode>();
            if (nodes.Length == 0)
                throw new InvalidOperationException($"No resource nodes in {region.name}.");

            foreach (ResourceNode node in nodes)
            {
                Vector3 position = node.transform.position;
                int health = (int?)HealthField?.GetValue(node)
                    ?? throw new InvalidOperationException("Resource health is unavailable.");
                int reward = new SerializedObject(node.GetComponent<ResourceDropper>())
                    .FindProperty("dropCount").intValue;
                snapshot.Add(FormattableString.Invariant(
                    $"{region.Coordinates.Q},{region.Coordinates.R}:{node.Resource.name}:{position.x:R},{position.y:R},{position.z:R}:{health}:{reward}"));
            }
        }

        snapshot.Sort(StringComparer.Ordinal);
        return snapshot;
    }

    private static void RecordOffer(List<string> snapshot, RegionOffer offer)
    {
        for (int i = 0; i < offer.Candidates.Count; i++)
        {
            RegionData card = offer.Candidates[i];
            snapshot.Add($"{offer.Coordinates.Q},{offer.Coordinates.R}:offer:{offer.RerollIndex}:{i}:{card.Biome.name}:{card.Seed}");
        }
    }

    private static void Stop()
    {
        EditorApplication.update -= CompareRuns;
        firstSnapshot = null;
        pass = 0;
    }
}
