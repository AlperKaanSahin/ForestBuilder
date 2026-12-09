using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResourceUnlockUpgradeUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ResourceUnlockUpgrade upgrade;

    [Header("UI")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text infoText;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private Button purchaseButton;

    private bool? displayedUnlocked;

    public void Bind(ResourceUnlockUpgrade resourceUpgrade)
    {
        upgrade = resourceUpgrade;
        displayedUnlocked = null;
        nameText.text = $"Unlock {upgrade.ResourceToUnlock.DisplayName}";
    }

    private void Update()
    {
        bool unlocked = upgrade.IsUnlocked;
        if (displayedUnlocked == unlocked)
            return;

        displayedUnlocked = unlocked;
        infoText.text = unlocked ? "Unlocked" : "Locked";
        costText.text = unlocked ? "" : $"{upgrade.Cost} Coins";
        purchaseButton.interactable = !unlocked;
    }

    public void Purchase()
    {
        upgrade.TryPurchase();
    }
}
