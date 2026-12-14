using System;
using System.Globalization;
using UnityEngine;

public class GameCompletionSystem : MonoBehaviour
{
    [SerializeField] private RegionManager regionManager;
    [SerializeField] private PlayerCurrency playerCurrency;
    [SerializeField] private ExpansionSystem expansion;
    [SerializeField] private ResourceUnlockSystem resourceUnlocks;
    [SerializeField] private PlayerInventory inventory;

    [Header("Victory Requirements")]
    [SerializeField, Min(1)] private int requiredRegions = 10;
    [SerializeField, Min(0)] private int requiredCoins = 500;

    public const int ScoreRulesVersion = 3;
    private double elapsedSeconds;
    private float previousTimeScale;
    private bool applicationPaused;
    private bool applicationFocused;
    private float nextResourceCheck;

    public bool IsCompleted { get; private set; }
    public bool CanReplantStarterWood { get; private set; }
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
    public event Action StarterWoodRegrew;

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
        else if (Time.time >= nextResourceCheck)
        {
            nextResourceCheck = Time.time + 1f;
            CanReplantStarterWood = CanRecoverWood(out _);
        }
    }

    private bool CanRecoverWood(out Region starter)
    {
        starter = null;
        int target = CurrentRegions < requiredRegions ? expansion.CurrentCost : requiredCoins;
        if (CurrentCoins >= target || inventory.TotalAmount > 0 ||
            !regionManager.TryGetRegion(new HexCoordinates(0, 0), out starter))
            return false;

        foreach (Region region in regionManager.Regions)
        {
            SellZone station = region.GetComponentInChildren<SellZone>();
            if (station != null && station.PendingBaseValue > 0)
                return false;

            foreach (ResourceNode node in region.GeneratedNodes)
            {
                if (node != null && node.RemainingHealth > 0 && resourceUnlocks.IsUnlocked(node.Resource))
                    return false;
            }
        }

        foreach (ResourcePiece piece in FindObjectsByType<ResourcePiece>(FindObjectsSortMode.None))
        {
            if (!piece.IsCollectible && piece.GetComponent<Rigidbody>().IsSleeping())
                continue;

            Vector3 position = piece.transform.position;
            foreach (Region region in regionManager.Regions)
            {
                if (position.y >= region.Center.y - 0.5f && region.ContainsPoint(position))
                    return false;
            }
        }

        foreach (ResourceNode node in starter.GeneratedNodes)
        {
            if (node != null && node.CanRegrow && node.RemainingHealth == 0)
                return true;
        }

        return false;
    }

    public bool TryReplantStarterWood()
    {
        if (IsCompleted || Time.timeScale <= 0f || !CanReplantStarterWood)
            return false;

        CanReplantStarterWood = false;
        if (!CanRecoverWood(out Region starter))
            return false;

        foreach (ResourceNode node in starter.GeneratedNodes)
        {
            if (node != null && node.CanRegrow && node.RemainingHealth == 0)
                node.Regrow();
        }

        StarterWoodRegrew?.Invoke();
        return true;
    }

    private void CompleteGame()
    {
        IsCompleted = true;
        string recordKey = FormattableString.Invariant(
            $"ForestBuilder.BestTime.g{RunSeed.GenerationVersion}.s{ScoreRulesVersion}.{Seed}.{requiredRegions}.{requiredCoins}");
        if (RunSeed.BiomeMask != 0)
            recordKey += FormattableString.Invariant($".pool{RunSeed.BiomeMask:X5}");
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
        if (TryGetComponent(out RunSaveSession session))
            session.TryCheckpoint();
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
