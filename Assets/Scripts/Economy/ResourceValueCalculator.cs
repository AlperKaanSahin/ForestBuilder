using UnityEngine;

public class ResourceValueCalculator : MonoBehaviour
{
    private int pendingBonusHundredths;

    public int SpeedBonusPercent { get; private set; }
    public int ValueBonusPercent { get; private set; }
    public float SaleSpeedMultiplier => 1f + SpeedBonusPercent / 100f;

    public void IncreaseSpeedBonus(int percent)
    {
        SpeedBonusPercent += Mathf.Max(0, percent);
    }

    public void IncreaseValueBonus(int percent)
    {
        ValueBonusPercent += Mathf.Max(0, percent);
    }

    public int CalculateSalePayout(ResourceDefinition resource)
    {
        if (resource == null)
            return 0;

        long payout = PreviewPayout(resource.BaseSellValue, out int remainingBonus);
        pendingBonusHundredths = remainingBonus;
        return (int)payout;
    }

    public long PreviewPayout(long baseValue, out int remainingBonus)
    {
        // Carry fractional bonuses across sales, including one-coin resources.
        long bonusHundredths = (long)baseValue * ValueBonusPercent + pendingBonusHundredths;
        remainingBonus = (int)(bonusHundredths % 100);
        return baseValue + bonusHundredths / 100;
    }

    public void RestoreBonusRemainder(int hundredths) =>
        pendingBonusHundredths = Mathf.Clamp(hundredths, 0, 99);
}
