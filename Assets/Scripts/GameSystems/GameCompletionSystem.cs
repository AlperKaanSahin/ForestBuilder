
using System;
using UnityEngine;

public class GameCompletionSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RegionManager regionManager;
    [SerializeField] private PlayerCurrency playerCurrency;

    [Header("Victory Requirements")]
    [SerializeField, Min(1)] private int requiredRegions = 10;
    [SerializeField, Min(0)] private int requiredCoins = 500;

    private bool isCompleted;

    public bool IsCompleted => isCompleted;

    public int RequiredRegions => requiredRegions;
    public int RequiredCoins => requiredCoins;

    public int CurrentRegions =>
        regionManager != null ? regionManager.RegionCount : 0;

    public int CurrentCoins =>
        playerCurrency != null ? playerCurrency.Coins : 0;

    public event Action GameCompleted;

    private void Start()
    {
        Debug.Log("GameCompletionSystem started!");

        if (regionManager == null || playerCurrency == null)
        {
            Debug.LogError(
                "GameCompletionSystem: Missing references.",
                this
            );

            enabled = false;
            return;
        }

        regionManager.RegionRegistered += OnRegionRegistered;
        playerCurrency.CoinsChanged += OnCoinsChanged;

        Debug.Log(
            $"Initial state | Regions: {CurrentRegions} | " +
            $"Coins: {CurrentCoins}"
        );

        CheckCompletion();
    }

    private void OnDestroy()
    {
        if (regionManager != null)
            regionManager.RegionRegistered -= OnRegionRegistered;

        if (playerCurrency != null)
            playerCurrency.CoinsChanged -= OnCoinsChanged;
    }

    private void OnRegionRegistered(Region region)
    {
        CheckCompletion();
    }

    private void OnCoinsChanged(int coins)
    {
        CheckCompletion();
    }

    private void CheckCompletion()
    {
        bool regionsCompleted = CurrentRegions >= requiredRegions;
        bool coinsCompleted = CurrentCoins >= requiredCoins;

        Debug.Log(
            $"Completion check | " +
            $"Regions: {CurrentRegions}/{requiredRegions} ({regionsCompleted}) | " +
            $"Coins: {CurrentCoins}/{requiredCoins} ({coinsCompleted}) | " +
            $"Already Completed: {isCompleted}"
        );

        if (isCompleted)
            return;

        if (!regionsCompleted || !coinsCompleted)
            return;

        CompleteGame();
    }

    private void CompleteGame()
    {
        if (isCompleted)
            return;

        Debug.LogWarning(
            $"GAME COMPLETED! " +
            $"Regions: {CurrentRegions}/{requiredRegions} | " +
            $"Coins: {CurrentCoins}/{requiredCoins}"
        );

        isCompleted = true;

        GameCompleted?.Invoke();
    }
}
