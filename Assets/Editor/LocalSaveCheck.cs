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
    private static readonly Vector3 TestPosition = new(2f, 0.15f, 3f);
    private const string SaveNameKey = "ForestBuilder.TestSaveName";
    private static string SavePath => Path.Combine(Application.persistentDataPath,
        SessionState.GetString(SaveNameKey, ""));
    private static int phase;
    private static int seed;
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
                    Object.FindFirstObjectByType<PlayerCurrency>().AddCoins(347);
                    var capacity = Object.FindFirstObjectByType<CarryCapacityUpgrade>(FindObjectsInactive.Include);
                    capacity.RestoreLevel(1);
                    var inventory = Object.FindFirstObjectByType<PlayerInventory>();
                    var carry = Object.FindFirstObjectByType<CarryStackVisual>();
                    AddResource(inventory, carry, "Wood", 3);
                    AddResource(inventory, carry, "Stone", 2);
                    var controller = Object.FindFirstObjectByType<CharacterController>();
                    controller.enabled = false;
                    controller.transform.SetPositionAndRotation(TestPosition, Quaternion.Euler(0f, 71f, 0f));
                    controller.enabled = true;
                    run.RestoreElapsedTime(42.375);
                    run.gameObject.SendMessage("OnApplicationPause", true);
                    RunSaveData snapshot = RunSaveStore.Load();
                    Require(snapshot.seed == seed && snapshot.elapsedSeconds == 42.375 && snapshot.coins == 347,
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
                case 3 when run != null && run.CurrentRegions == 1:
                    Require(run.Seed == seed && run.CurrentCoins == 347 && run.ElapsedSeconds >= 42.375,
                        "Continue did not restore seed, coins and elapsed time.");
                    Require(Object.FindFirstObjectByType<PlayerInventory>().TotalAmount == 5 &&
                        Object.FindFirstObjectByType<CarryStackVisual>().Count == 5 &&
                        Object.FindFirstObjectByType<CarryCapacityUpgrade>(FindObjectsInactive.Include).CurrentLevel == 1,
                        "Continue did not restore inventory, visual stack or capacity upgrade.");
                    var player = Object.FindFirstObjectByType<CharacterController>().transform;
                    Require(Vector3.Distance(player.position, TestPosition) < 0.5f &&
                        Mathf.Abs(Mathf.DeltaAngle(71f, player.eulerAngles.y)) < 0.1f,
                        "Continue did not restore the player's position or facing.");
                    run.gameObject.SendMessage("OnApplicationFocus", true);
                    phase++;
                    break;
                case 4 when run != null && run.ElapsedSeconds > 42.375:
                    File.WriteAllText(SavePath, "{invalid json");
                    Require(RunSaveStore.Load() == null, "A corrupt save was accepted.");
                    Debug.Log("Local save check passed: New Game, pause save, Continue, player state, timer and corrupt file.");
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
