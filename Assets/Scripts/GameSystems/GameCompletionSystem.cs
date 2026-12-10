using System;
using System.Globalization;
using UnityEngine;

public class GameCompletionSystem : MonoBehaviour
{
    [SerializeField] private RegionManager regionManager;
    [SerializeField] private PlayerCurrency playerCurrency;

    [Header("Victory Requirements")]
    [SerializeField, Min(1)] private int requiredRegions = 10;
    [SerializeField, Min(0)] private int requiredCoins = 500;

    private const int ScoreRulesVersion = 1;
    private double elapsedSeconds;
    private float previousTimeScale;
    private bool applicationPaused;
    private bool applicationFocused;

    public bool IsCompleted { get; private set; }
    public int RequiredRegions => requiredRegions;
    public int RequiredCoins => requiredCoins;
    public int CurrentRegions => regionManager.RegionCount;
    public int CurrentCoins => playerCurrency.Coins;
    public int Seed { get; private set; }
    public long ElapsedMilliseconds => (long)(elapsedSeconds * 1000);
    public double ElapsedSeconds => elapsedSeconds;
    public long BestMilliseconds { get; private set; }
    public bool IsNewRecord { get; private set; }

    public event Action GameCompleted;

    public void RestoreElapsedTime(double seconds) => elapsedSeconds = seconds;

    private void Awake()
    {
        Seed = RunSeed.Value;
        applicationFocused = Application.isFocused;

        if (regionManager == null || playerCurrency == null)
        {
            Debug.LogError("GameCompletionSystem requires a region manager and player currency.", this);
            enabled = false;
            return;
        }

        regionManager.RegionLimit = requiredRegions;
    }

    private void LateUpdate()
    {
        if (IsCompleted || applicationPaused || !applicationFocused || Time.timeScale <= 0f)
            return;

        elapsedSeconds += Time.unscaledDeltaTime;
        if (CurrentRegions >= requiredRegions && CurrentCoins >= requiredCoins)
            CompleteGame();
    }

    private void CompleteGame()
    {
        IsCompleted = true;
        string recordKey = FormattableString.Invariant(
            $"ForestBuilder.BestTime.g{RunSeed.GenerationVersion}.s{ScoreRulesVersion}.{Seed}.{requiredRegions}.{requiredCoins}");
        IsNewRecord = !long.TryParse(PlayerPrefs.GetString(recordKey), NumberStyles.None,
            CultureInfo.InvariantCulture, out long previousBest) || ElapsedMilliseconds < previousBest;
        BestMilliseconds = IsNewRecord ? ElapsedMilliseconds : previousBest;
        if (IsNewRecord)
        {
            PlayerPrefs.SetString(recordKey, BestMilliseconds.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        GameCompleted?.Invoke();
    }

    private void OnApplicationFocus(bool hasFocus) => applicationFocused = hasFocus;

    private void OnApplicationPause(bool paused) => applicationPaused = paused;

    private void OnDestroy()
    {
        if (IsCompleted)
            Time.timeScale = previousTimeScale;
    }
}
