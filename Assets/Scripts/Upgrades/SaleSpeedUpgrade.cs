using UnityEngine;

public class SaleSpeedUpgrade : RepeatableUpgrade
{
    [SerializeField] private ResourceValueCalculator sales;
    [SerializeField, Min(1)] private int bonusPerLevel = 20;

    public override string DisplayName => "Sale Speed";
    public override string ProgressText =>
        $"{100 + sales.SpeedBonusPercent}% → {100 + sales.SpeedBonusPercent + bonusPerLevel}% Speed";

    protected override void ApplyUpgrade()
    {
        sales.IncreaseSpeedBonus(bonusPerLevel);
    }
}
