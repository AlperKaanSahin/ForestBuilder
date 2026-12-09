using UnityEngine;

public class SaleValueUpgrade : RepeatableUpgrade
{
    [SerializeField] private ResourceValueCalculator sales;
    [SerializeField, Min(1)] private int bonusPerLevel = 10;

    public override string DisplayName => "Sale Value";
    public override string ProgressText =>
        $"+{sales.ValueBonusPercent}% → +{sales.ValueBonusPercent + bonusPerLevel}% Coins";

    protected override void ApplyUpgrade()
    {
        sales.IncreaseValueBonus(bonusPerLevel);
    }
}
