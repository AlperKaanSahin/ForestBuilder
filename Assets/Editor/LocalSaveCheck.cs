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
    private static string sharedCode;
    private static string[] firstCards, rerolledCards, secondCards, originalWorld;
    private static int nextCost;
    private static int remainingRerolls;
    private static Vector3 testPosition;
    private static string[] expectedWorld;
    private static string[] expectedOffer;
    private static SavedGroundPiece[] expectedPieces;
    private static int damagedNodeIndex;
    private static int depletedNodeIndex;
    private static int damagedHealth;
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
                    sharedCode = RunSeed.Code;
                    Require(RunSeed.BiomeMask == 0x33 && RunSaveStore.Load().biomeMask == 0x33, "Starter pool missing.");
                    var sampler = Object.FindFirstObjectByType<RegionCandidateGenerator>();
                    var allowed = new[] { "ForestBiome", "RockyBiome", "Farm", "Creek" };
                    for (int i = 0; i < 100; i++)
                    {
                        var cards = sampler.GenerateCandidates(1, RunSeed.OfferSeed(FirstHex, i));
                        Require(cards.Count == 3 && cards.All(c => allowed.Contains(c.Biome.name)), "Locked biome offered.");
                    }
                    var expansion = Object.FindFirstObjectByType<ExpansionSystem>();
                    var rerolls = Object.FindFirstObjectByType<RerollSystem>();
                    var manager = Object.FindFirstObjectByType<RegionManager>();
                    var currency = Object.FindFirstObjectByType<PlayerCurrency>();
                    currency.AddCoins(SavedCoins + expansion.CurrentCost);
                    var first = expansion.GetOrCreateOffer(FirstHex);
                    firstCards = OfferSignature(first);
                    Require(expansion.TryReroll(FirstHex) && expansion.TryExpand(FirstHex, first.Candidates[1]),
                        "Could not buy the first rerolled region.");
                    rerolledCards = OfferSignature(first);
                    var second = expansion.GetOrCreateOffer(SecondHex);
                    secondCards = OfferSignature(second);
                    currency.AddCoins(expansion.CurrentCost);
                    Require(expansion.TryExpand(SecondHex, second.Candidates[2]),
                        "Could not buy the region adjacent to the first expansion.");
                    var offer = expansion.GetOrCreateOffer(FrontierHex);
                    Require(expansion.TryReroll(FrontierHex), "Could not reroll the unclaimed frontier.");
                    rerolls.GrantRerolls(1);
                    remainingRerolls = rerolls.AvailableRerolls;
                    nextCost = expansion.CurrentCost;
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
                    originalWorld = WorldSignature(manager);
                    HarvestTestNodes(manager, destination);
                    expectedWorld = WorldSignature(manager);
                    run.RestoreElapsedTime(42.375);
                    run.gameObject.SendMessage("OnApplicationPause", true);
                    RunSaveData snapshot = RunSaveStore.Load();
                    Require(snapshot.seed == seed && snapshot.elapsedSeconds == 42.375 && snapshot.coins == SavedCoins &&
                        snapshot.expansions.Count == 2 && snapshot.rerolledOffers.Count == 1,
                        "Pause did not write the live state.");
                    Require(snapshot.harvestedNodes.Count == 2, "Expected one depleted and one damaged node.");
                    expectedPieces = snapshot.groundPieces.ToArray();
                    Require(expectedPieces.Length >= 2 && expectedPieces.Any(piece => piece.collectible) &&
                        expectedPieces.Any(piece => !piece.collectible && piece.velocity.y > 0f),
                        "The save did not capture both resting and airborne pieces.");
                    SceneManager.LoadSceneAsync("MainMenu");
                    phase++;
                    break;
                case 2 when menu != null:
                    Button continueButton = FindContinue();
                    Require(continueButton != null, "Continue is missing for a valid save.");
                    menu.GetComponentsInChildren<Button>().Single(b => b.name == "Enter Seed").onClick.Invoke();
                    menu.GetComponentsInChildren<Button>().Single(b => b.name == "Back").onClick.Invoke();
                    Require(RunSaveStore.Load()?.seed == seed && continueButton.interactable,
                        "Cancelling seed entry must keep the saved run.");
                    string directory = RunSaveStore.ProfileDirectory;
                    var desert = AssetDatabase.LoadAssetAtPath<BiomeDefinition>("Assets/ScriptableObjects/Biomes/DesertBiome.asset");
                    Require(PlayerProfile.TryRewardCompletion(directory, "fixture") &&
                        PlayerProfile.LoadOrCreate(directory).TryUnlock(directory, desert), "Profile change failed.");
                    continueButton.onClick.Invoke();
                    phase++;
                    break;
                case 3 when run != null && run.CurrentRegions > 0:
                    Require(RunSeed.Code == sharedCode, "Continue changed pool.");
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
                    var restoredManager = Object.FindFirstObjectByType<RegionManager>();
                    Require(restored.ExpansionCount == 2 && restored.CurrentCost == nextCost &&
                        expectedWorld.SequenceEqual(WorldSignature(restoredManager)),
                        "Continue did not reproduce the selected regions or their resource placement.");
                    Require(restoredManager.TryGetRegion(new HexCoordinates(0, 0), out Region starter) &&
                        (starter.GeneratedNodes[depletedNodeIndex] == null ||
                            !starter.GeneratedNodes[depletedNodeIndex].gameObject.activeSelf),
                        "A depleted node returned after Continue.");
                    Require(restoredManager.TryGetRegion(SecondHex, out Region destinationRegion) &&
                        destinationRegion.GeneratedNodes[damagedNodeIndex].RemainingHealth == damagedHealth,
                        "The partially harvested node recovered health after Continue.");
                    VerifyGroundPieces(RunSaveStore.Load());
                    VerifyRestoredPickup(run, player.position);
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
                    SceneManager.LoadSceneAsync("MainMenu");
                    phase++;
                    break;
                case 5 when menu != null:
                    Require(menu.Profile.IsUnlocked(AssetDatabase.LoadAssetAtPath<BiomeDefinition>(
                        "Assets/ScriptableObjects/Biomes/DesertBiome.asset")), "Updated profile missing.");
                    menu.GetComponentsInChildren<Button>().Single(b => b.name == "Enter Seed").onClick.Invoke();
                    menu.GetComponentInChildren<TMPro.TMP_InputField>().text = sharedCode;
                    menu.GetComponentsInChildren<Button>().Single(b => b.name == "Start Run").onClick.Invoke();
                    phase++;
                    break;
                case 6 when run != null && run.CurrentRegions == 1:
                    Require(RunSeed.Code == sharedCode, "Shared code changed after unlock.");
                    var replay = Object.FindFirstObjectByType<ExpansionSystem>();
                    Object.FindFirstObjectByType<PlayerCurrency>().AddCoins(10000);
                    var offer1 = replay.GetOrCreateOffer(FirstHex);
                    Require(firstCards.SequenceEqual(OfferSignature(offer1)) && replay.TryReroll(FirstHex) &&
                        rerolledCards.SequenceEqual(OfferSignature(offer1)) && replay.TryExpand(FirstHex, offer1.Candidates[1]),
                        "First cards or reroll diverged.");
                    var offer2 = replay.GetOrCreateOffer(SecondHex);
                    Require(secondCards.SequenceEqual(OfferSignature(offer2)) && replay.TryExpand(SecondHex, offer2.Candidates[2]) &&
                        originalWorld.SequenceEqual(WorldSignature(Object.FindFirstObjectByType<RegionManager>())),
                        "Shared seed did not reproduce cards, resources, positions or amounts.");
                    Debug.Log("Shared seed and Continue passed: " + sharedCode);
                    SceneManager.LoadSceneAsync("MainMenu");
                    phase++;
                    break;
                case 7 when menu != null:
                    menu.StartNewGame();
                    phase++;
                    break;
                case 8 when run != null && run.CurrentRegions == 1:
                    Require(RunSeed.BiomeMask == 0x37, "New Game did not use updated pool.");
                    Require(RunSeed.TryParse("v8:-42", out int oldSeed, out int version, out int mask) &&
                        oldSeed == -42 && version == 8 && mask == 0 &&
                        RunSeed.TryParse("123", out _, out _, out int legacy) && legacy == 0 &&
                        !RunSeed.TryParse("v9:123:00001", out _, out _, out _), "Legacy or invalid seed handling failed.");
                    File.WriteAllText(SavePath, "{invalid json");
                    Require(RunSaveStore.Load() == null, "A corrupt save was accepted.");
                    Debug.Log("Local save check passed: hexes, rerolls, partial and depleted nodes, ground piece restore and pickup, player state and corrupt file.");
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

    private static void HarvestTestNodes(RegionManager manager, Region destination)
    {
        Require(manager.TryGetRegion(new HexCoordinates(0, 0), out Region starter), "Missing starter region.");
        damagedHealth = 0;
        for (int index = 0; index < destination.GeneratedNodes.Count; index++)
        {
            ResourceNode node = destination.GeneratedNodes[index];
            if (node.InitialHealth <= 1)
                continue;
            damagedNodeIndex = index;
            node.TakeDamage(1);
            damagedHealth = node.RemainingHealth;
            break;
        }
        Require(damagedHealth > 0, "No partially harvestable node in the destination.");
        ResourceNode depleted = starter.GeneratedNodes[0];
        depletedNodeIndex = 0;
        Require(depleted.TakeDamage(depleted.InitialHealth), "Could not deplete the starter node.");

        var pieces = Object.FindObjectsByType<ResourcePiece>(FindObjectsSortMode.None);
        Require(pieces.Length >= 3, "The depleted node did not spawn enough pieces for the test.");
        pieces[0].Collect();
        pieces[1].RestorePickupState(2, true);
        pieces[1].GetComponent<Rigidbody>().Sleep();
        Rigidbody airborne = pieces[2].GetComponent<Rigidbody>();
        airborne.linearVelocity = Vector3.up * 2f;
        airborne.angularVelocity = Vector3.right;
    }

    private static void VerifyGroundPieces(RunSaveData snapshot)
    {
        Require(snapshot != null && snapshot.groundPieces.Count == expectedPieces.Length &&
            Object.FindObjectsByType<ResourcePiece>(FindObjectsSortMode.None).Length == expectedPieces.Length,
            "A ground piece was lost, duplicated or respawned from a depleted node.");
        foreach (SavedGroundPiece expected in expectedPieces)
        {
            Require(snapshot.groundPieces.Any(actual => actual.resourceId == expected.resourceId &&
                actual.amount == expected.amount && Vector3.Distance(actual.position, expected.position) < 0.001f &&
                Quaternion.Angle(actual.rotation, expected.rotation) < 0.1f &&
                Vector3.Distance(actual.velocity, expected.velocity) < 0.001f &&
                Vector3.Distance(actual.angularVelocity, expected.angularVelocity) < 0.001f &&
                actual.collectible == expected.collectible && actual.visualVariant == expected.visualVariant &&
                Vector3.Distance(actual.visualScale, expected.visualScale) < 0.001f),
                "A ground piece changed state when restored.");
        }
    }

    private static void VerifyRestoredPickup(GameCompletionSystem run, Vector3 playerPosition)
    {
        ResourcePiece piece = Object.FindObjectsByType<ResourcePiece>(FindObjectsSortMode.None)
            .First(candidate => candidate.IsCollectible);
        var inventory = Object.FindFirstObjectByType<PlayerInventory>();
        int carriedBefore = inventory.GetAmount(piece.Resource);
        int amount = piece.Amount;
        piece.transform.position = playerPosition + Vector3.up * 0.25f;
        Physics.SyncTransforms();
        Object.FindFirstObjectByType<ResourcePickup>().SendMessage("Update");
        Require(!piece.gameObject.activeSelf && inventory.GetAmount(piece.Resource) == carriedBefore + amount,
            "A restored piece was not collectible.");

        run.gameObject.SendMessage("OnApplicationPause", true);
        RunSaveData snapshot = RunSaveStore.Load();
        Require(snapshot != null && snapshot.groundPieces.Count == expectedPieces.Length - 1,
            "A collected piece was included in the next save.");
        run.gameObject.SendMessage("OnApplicationPause", false);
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
            if (Directory.Exists(SavePath + ".profile"))
            {
                File.Delete(Path.Combine(SavePath + ".profile", "player-profile.json"));
                Directory.Delete(SavePath + ".profile");
            }
            SessionState.EraseString(SaveNameKey);
            if (Application.isBatchMode)
                EditorApplication.Exit(passed ? 0 : 1);
        }
    }
}
