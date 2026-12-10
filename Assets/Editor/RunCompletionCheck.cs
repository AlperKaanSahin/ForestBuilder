using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class RunCompletionCheck
{
    private static int phase;
    private static int seed;
    private static double deadline;
    private static long firstTime;
    private static string recordKey;

    [MenuItem("Forest Builder/Verify Run Completion")]
    private static void Verify()
    {
        seed = BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0);
        recordKey = FormattableString.Invariant($"ForestBuilder.BestTime.g{RunSeed.GenerationVersion}.s{GameCompletionSystem.ScoreRulesVersion}.{seed}.10.500");
        RunSeed.Begin(seed);
        phase = 1;
        deadline = EditorApplication.timeSinceStartup + 30;
        EditorApplication.update += Check;
        SceneManager.LoadSceneAsync("SampleScene");
    }

    [MenuItem("Forest Builder/Verify Run Completion", true)]
    private static bool CanVerify() => EditorApplication.isPlaying && phase == 0;

    private static void Check()
    {
        try
        {
            Require(EditorApplication.isPlaying && EditorApplication.timeSinceStartup < deadline,
                "Run completion check timed out.");
            if (phase == 7)
            {
                if (SceneManager.GetActiveScene().name != "MainMenu")
                    return;

                Require(Time.timeScale > 0, "Returning to the menu must resume simulation.");
                Debug.Log("Run completion check passed: victory thresholds, region cap, seed clipboard, results buttons, seed replay and best-time persistence.");
                Stop();
                return;
            }

            var run = UnityEngine.Object.FindFirstObjectByType<GameCompletionSystem>();
            if (run == null || run.Seed != seed || run.CurrentRegions == 0)
                return;

            var currency = UnityEngine.Object.FindFirstObjectByType<PlayerCurrency>();
            var factory = UnityEngine.Object.FindFirstObjectByType<RegionFactory>();
            var manager = UnityEngine.Object.FindFirstObjectByType<RegionManager>();
            var starter = manager.Regions.First();
            switch (phase)
            {
                case 1:
                    Require(run.RequiredRegions == 10 && run.RequiredCoins == 500, "Unexpected victory settings.");
                    AddRegions(factory, starter.Data, 1, 8);
                    currency.AddCoins(500);
                    phase++;
                    break;
                case 2:
                    Require(!run.IsCompleted && run.CurrentRegions == 9 && run.CurrentCoins == 500,
                        "Nine regions must not complete a run.");
                    Require(currency.TrySpendCoins(1), "Could not set up the coin boundary.");
                    AddRegions(factory, starter.Data, 9, 9);
                    Require(!factory.CanCreateRegion(new HexCoordinates(10, 0)),
                        "An eleventh region must not be available.");
                    phase++;
                    break;
                case 3:
                    Require(!run.IsCompleted && run.CurrentCoins == 499, "499 coins must not complete a run.");
                    currency.AddCoins(1);
                    phase++;
                    break;
                case 4:
                    if (!run.IsCompleted)
                        return;
                    firstTime = run.ElapsedMilliseconds;
                    Require(firstTime > 0 && run.IsNewRecord && run.BestMilliseconds == firstTime && Time.timeScale == 0,
                        "The first finish must freeze the timer and set the record.");
                    string previousClipboard = GUIUtility.systemCopyBuffer;
                    try
                    {
                        ClickResultButton("Copy seed");
                        Require(GUIUtility.systemCopyBuffer == FormattableString.Invariant($"{seed}"),
                            "Copy seed did not place the run seed on the clipboard.");
                    }
                    finally
                    {
                        GUIUtility.systemCopyBuffer = previousClipboard;
                    }
                    phase++;
                    ClickResultButton("Replay same seed");
                    break;
                case 5:
                    if (run.IsCompleted)
                        return;
                    Require(run.CurrentRegions == 1 && run.CurrentCoins == 0 && Time.timeScale > 0,
                        "Replay must reset progress and resume simulation with the same seed.");
                    if (run.ElapsedMilliseconds <= firstTime + 150)
                        return;
                    AddRegions(factory, starter.Data, 1, 9);
                    currency.AddCoins(500);
                    phase++;
                    break;
                case 6:
                    if (!run.IsCompleted)
                        return;
                    Require(!run.IsNewRecord && run.BestMilliseconds == firstTime,
                        "A slower replay must keep the prior seed record.");
                    phase++;
                    ClickResultButton("Main menu");
                    break;
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Stop();
        }
    }

    private static void ClickResultButton(string name)
    {
        Button button = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .FirstOrDefault(candidate => candidate.name == name);
        Require(button != null, $"Missing results button: {name}.");
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)button.transform;
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)),
            button = PointerEventData.InputButton.Left
        };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button,
            $"Results button is obstructed: {name}.");
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }

    private static void AddRegions(RegionFactory factory, RegionData data, int first, int last)
    {
        for (int q = first; q <= last; q++)
            Require(factory.CreateRegion(new HexCoordinates(q, 0), data) != null, "Could not create a test region.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Stop()
    {
        EditorApplication.update -= Check;
        phase = 0;
        PlayerPrefs.DeleteKey(recordKey);
        PlayerPrefs.Save();
    }
}
