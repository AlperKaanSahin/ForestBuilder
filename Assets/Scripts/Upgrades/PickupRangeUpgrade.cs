using UnityEngine;

public class PickupRangeUpgrade : RepeatableUpgrade
{
    [SerializeField] private ResourcePickup resourcePickup;
    [SerializeField, Min(0.1f)] private float radiusIncrease = 0.4f;

    public override string DisplayName => "Pickup Range";

    public override string ProgressText =>
        $"{resourcePickup.PickupRadius:0.0} → {resourcePickup.PickupRadius + radiusIncrease:0.0} m";

    protected override void ApplyUpgrade()
    {
        resourcePickup.IncreaseRadius(radiusIncrease);
    }
}
