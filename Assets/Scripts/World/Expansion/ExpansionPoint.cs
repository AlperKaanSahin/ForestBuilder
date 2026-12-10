using UnityEngine;

public class ExpansionPoint : MonoBehaviour
{
    [SerializeField] private HexDirection direction;
    [SerializeField] private GameObject platformVisual;

    private Region ownerRegion;
    private RegionManager regionManager;

    public HexDirection Direction => direction;

    public void Initialize(Region region, RegionManager manager)
    {
        if (regionManager != null)
            regionManager.RegionRegistered -= OnRegionRegistered;

        ownerRegion = region;
        regionManager = manager;

        if (platformVisual != null)
        {
            Vector3 outward = HexGridUtility.CoordinatesToWorldPosition(
                GetTargetCoordinates(), ownerRegion.Radius) - ownerRegion.Center;
            outward.y = 0f;
            if (outward.sqrMagnitude > 0.001f)
            {
                outward.Normalize();
                Vector3 besidePath = Vector3.Cross(Vector3.up, outward) * 0.8f;
                platformVisual.transform.SetPositionAndRotation(
                    transform.position - outward * 1.1f + besidePath,
                    Quaternion.LookRotation(-outward));
            }
        }

        regionManager.RegionRegistered += OnRegionRegistered;

        RefreshAvailability();
    }

    public HexCoordinates GetTargetCoordinates()
    {
        return ownerRegion.Coordinates.GetNeighbor(direction);
    }

    private void OnRegionRegistered(Region newRegion)
    {
        RefreshAvailability();
    }

    private void RefreshAvailability()
    {
        if (ownerRegion == null || regionManager == null)
            return;

        HexCoordinates target = GetTargetCoordinates();

        bool isAvailable = IsAvailable;

        if (platformVisual != null)
            platformVisual.SetActive(isAvailable);
    }
    public bool IsAvailable
    {
        get
        {
            if (ownerRegion == null || regionManager == null)
                return false;

            return regionManager.CanRegisterMore && !regionManager.HasRegion(GetTargetCoordinates());
        }
    }

    private void OnDestroy()
    {
        if (regionManager != null)
            regionManager.RegionRegistered -= OnRegionRegistered;
    }
}
