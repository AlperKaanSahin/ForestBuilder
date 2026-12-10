using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class LocalSaveCheck
{
    private const string RunningKey = "ForestBuilder.LocalSaveCheck";
    private static readonly HexCoordinates FirstHex = new(1, 0);
    private static readonly HexCoordinates SecondHex = new(2, 0);
    private static readonly HexCoordinates FrontierHex = new(2, -1);
    private const int SavedCoins = 347;
    private const string SaveNameKey = "ForestBuilder.TestSaveName";
    private static string SavePath => Path.Combine(Application.persistentDataPath,
        SessionState.GetString(SaveNameKey, ""));
    private static int phase;
    private static int seed;
    private static int nextCost;
    private static int remainingRerolls;
    private static Vector3 testPosition;
    private static string[] expectedWorld;
    private static string[] expectedOffer;
    private static double deadline;

    [MenuItem("Forest Builder/Verify Local Save")]
    public static void Verify()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before verifying the local save.");
        SessionState.SetString(SaveNameKey, $"local-save-check-{Guid.NewGuid():N}.json");
        SessionState.SetBool(RunningKey, true);
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    private static void Register()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (!SessionState.GetBool(RunningKey, false))
                return;

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                phase = 0;
                deadline = EditorApplication.timeSinceStartup + 45;
                EditorApplication.update += Check;
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
                Finish(false);
        };
    }

    private static void Check()
    {
        try
        {
            Require(EditorApplication.timeSinceStartup < deadline, "Local save check timed out.");
            var menu = Object.FindFirstObjectByType<MainMenu>();
            var run = Object.FindFirstObjectByType<GameCompletionSystem>();
            switch (phase)
            {
                case 0 when menu != null:
                    Require(FindContinue() == null, "Continue appeared with no save.");
                    menu.StartNewGame();
                    phase++;
                    break;
                case 1 when run != null && RunSaveStore.Load() != null:
                    seed = run.Seed;
                    var expansion = Object.FindFirstObjectByType<ExpansionSystem>();
                    var rerolls = Object.FindFirstObjectByType<RerollSystem>();
                    var manager = Object.FindFirstObjectByType<RegionManager>();
                    var currency = Object.FindFirstObjectByType<PlayerCurrency>();
                    currency.AddCoins(SavedCoins + expansion.CurrentCost);
                    var first = expansion.GetOrCreateOffer(FirstHex);
                    Require(expansion.TryReroll(FirstHex) && expansion.TryExpand(FirstHex, first.Candidates[1]),
                        "Could not buy the first rerolled region.");
                    var second = expansion.GetOrCreateOffer(SecondHex);
                    currency.AddCoins(expansion.CurrentCost);
                    Require(expansion.TryExpand(SecondHex, second.Candidates[2]),
                        "Could not buy the region adjacent to the first expansion.");
                    var offer = expansion.GetOrCreateOffer(FrontierHex);
                    Require(expansion.TryReroll(FrontierHex), "Could not reroll the unclaimed frontier.");
                    rerolls.GrantRerolls(1);
                    remainingRerolls = rerolls.AvailableRerolls;
                    nextCost = expansion.CurrentCost;
                    expectedWorld = WorldSignature(manager);
                    expectedOffer = OfferSignature(offer);
                    Require(manager.TryGetRegion(SecondHex, out Region destination), "The second region was not registered.");
                    testPosition = destination.Center + new Vector3(0f, 0.15f, 0f);
                    var capacity = Object.FindFirstObjectByType<CarryCapacityUpgrade>(FindObjectsInactive.Include);
                    capacity.RestoreLevel(1);
                    var inventory = Object.FindFirstObjectByType<PlayerInventory>();
                    var carry = Object.FindFirstObjectByType<CarryStackVisual>();
                    AddResource(inventory, carry, "Wood", 3);
                    AddResource(inventory, carry, "Stone", 2);
                    var controller = Object.FindFirstObjectByType<CharacterController>();
                    controller.enabled = false;
                    controller.transform.SetPositionAndRotation(testPosition, Quaternion.Euler(0f, 71f, 0f));
                    controller.enabled = true;
                    run.RestoreElapsedTime(42.375);
                    run.gameObject.SendMessage("OnApplicationPause", true);
                    RunSaveData snapshot = RunSaveStore.Load();
                    Require(snapshot.seed == seed && snapshot.elapsedSeconds == 42.375 && snapshot.coins == SavedCoins &&
                        snapshot.expansions.Count == 2 && snapshot.rerolledOffers.Count == 1,
                        "Pause did not write the live state.");
                    SceneManager.LoadSceneAsync("MainMenu");
                    phase++;
                    break;
                case 2 when menu != null:
                    Button continueButton = FindContinue();
                    Require(continueButton != null, "Continue is missing for a valid save.");
                    menu.StartNewGame();
                    Require(RunSaveStore.Load()?.seed == seed && continueButton.interactable,
                        "The first New Game tap must keep the saved run.");
                    continueButton.onClick.Invoke();
                    phase++;
                    break;
                case 3 when run != null && run.CurrentRegions > 0:
                    Require(run.Seed == seed && run.CurrentCoins == SavedCoins && run.ElapsedSeconds >= 42.375,
                        "Continue did not restore seed, coins and elapsed time.");
                    Require(Object.FindFirstObjectByType<PlayerInventory>().TotalAmount == 5 &&
                        Object.FindFirstObjectByType<CarryStackVisual>().Count == 5 &&
                        Object.FindFirstObjectByType<CarryCapacityUpgrade>(FindObjectsInactive.Include).CurrentLevel == 1,
                        "Continue did not restore inventory, visual stack or capacity upgrade.");
                    var player = Object.FindFirstObjectByType<CharacterController>().transform;
                    Require(Vector3.Distance(player.position, testPosition) < 0.5f &&
                        Mathf.Abs(Mathf.DeltaAngle(71f, player.eulerAngles.y)) < 0.1f,
                        "Continue did not restore the player's position or facing.");
                    var restored = Object.FindFirstObjectByType<ExpansionSystem>();
                    Require(restored.ExpansionCount == 2 && restored.CurrentCost == nextCost &&
                        expectedWorld.SequenceEqual(WorldSignature(Object.FindFirstObjectByType<RegionManager>())),
                        "Continue did not reproduce the selected regions or their resource placement.");
                    var restoredOffer = restored.GetOrCreateOffer(FrontierHex);
                    Require(restoredOffer.RerollIndex == 1 && expectedOffer.SequenceEqual(OfferSignature(restoredOffer)) &&
                        Object.FindFirstObjectByType<RerollSystem>().AvailableRerolls == remainingRerolls,
                        "Continue did not reproduce the frontier cards or reroll balance.");
                    var generator = Object.FindFirstObjectByType<RegionCandidateGenerator>();
                    var nextCandidates = generator.GenerateCandidates(1, RunSeed.OfferSeed(FrontierHex, 2));
                    Require(restored.TryReroll(FrontierHex) && restoredOffer.RerollIndex == 2 &&
                        nextCandidates.Select(CardSignature).SequenceEqual(OfferSignature(restoredOffer)),
                        "The next reroll after Continue diverged.");
                    run.gameObject.SendMessage("OnApplicationFocus", true);
                    phase++;
                    break;
                case 4 when run != null && run.ElapsedSeconds > 42.375:
                    File.WriteAllText(SavePath, "{invalid json");
                    Require(RunSaveStore.Load() == null, "A corrupt save was accepted.");
                    Debug.Log("Local save check passed: player state, timer, expanded hexes, resource placement, offer order, next reroll and corrupt file.");
                    Finish(true);
                    break;
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Finish(false);
        }
    }

    private static void AddResource(PlayerInventory inventory, CarryStackVisual carry, string resourceName, int amount)
    {
        var resource = AssetDatabase.LoadAssetAtPath<ResourceDefinition>(
            $"Assets/ScriptableObjects/Resources/{resourceName}Definition.asset");
        Require(inventory.TryAddResource(resource, amount), $"Could not add {resourceName}.");
        for (int i = 0; i < amount; i++)
            carry.AddResource(resource);
    }

    private static string CardSignature(RegionData card) =>
        $"{card.Biome.name}:{card.Seed}:{string.Join(",", card.Features.Select(feature => feature.name))}";

    private static string[] OfferSignature(RegionOffer offer) => offer.Candidates.Select(CardSignature).ToArray();

    private static string[] WorldSignature(RegionManager manager) => manager.Regions
        .SelectMany(region => region.GetComponentsInChildren<ResourceNode>().Select(node =>
        {
            Vector3 position = node.transform.position;
            int dropCount = new SerializedObject(node.GetComponent<ResourceDropper>()).FindProperty("dropCount").intValue;
            return FormattableString.Invariant(
                $"{region.Coordinates.Q},{region.Coordinates.R}:{CardSignature(region.Data)}:{node.Resource.name}:{position.x:R},{position.y:R},{position.z:R}:{dropCount}");
        }))
        .OrderBy(item => item, StringComparer.Ordinal).ToArray();

    private static Button FindContinue() => Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
        .FirstOrDefault(button => button.name == "Continue Button");

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Finish(bool passed)
    {
        EditorApplication.update -= Check;
        SessionState.SetBool(RunningKey, false);
        // Unload the active save session before removing the isolated test file.
        if (EditorApplication.isPlaying)
        {
            EditorApplication.playModeStateChanged += RestoreAfterPlay;
            EditorApplication.ExitPlaymode();
        }
        else
            RestoreAfterPlay(PlayModeStateChange.EnteredEditMode);

        void RestoreAfterPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode)
                return;

            EditorApplication.playModeStateChanged -= RestoreAfterPlay;
            if (File.Exists(SavePath))
                File.Delete(SavePath);
            SessionState.EraseString(SaveNameKey);
            if (Application.isBatchMode)
                EditorApplication.Exit(passed ? 0 : 1);
        }
    }
}
