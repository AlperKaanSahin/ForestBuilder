using System.Collections.Generic;
using UnityEngine;

public class ResourceHarvester : MonoBehaviour
{
    [SerializeField] private float detectionRadius = 4f;
    [SerializeField] private float harvestInterval = 0.5f;
    [SerializeField] private int damagePerHit = 1;

    public int DamagePerHit => damagePerHit;
    public ResourceNode Target => currentResource;
    public float SwingProgress => Mathf.Clamp01(harvestTimer / Mathf.Max(0.01f, harvestInterval));
    public float LastHitTime { get; private set; } = float.NegativeInfinity;

    [SerializeField] private ResourceUnlockSystem resourceUnlockSystem;

    private readonly List<ResourceNode> resourcesInRange =
        new List<ResourceNode>();

    private ResourceNode currentResource;
    private float harvestTimer;

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;

        DetectResources();

        if (currentResource is not FishingSpot)
        {
            foreach (ResourceNode resource in resourcesInRange)
            {
                if (resource is FishingSpot && CanHarvest(resource))
                {
                    currentResource = resource;
                    harvestTimer = 0f;
                    break;
                }
            }
        }

        if (currentResource == null)
        {
            SelectNextResource();
            return;
        }

        harvestTimer += Time.deltaTime;

        if (harvestTimer >= harvestInterval)
        {
            LastHitTime = Time.time;
            bool depleted =
                currentResource.TakeDamage(damagePerHit);

            if (depleted)
            {
                currentResource = null;
            }

            harvestTimer = 0f;
        }
    }

    public void IncreaseDamage(int amount)
    {
        if (amount <= 0)
            return;

        damagePerHit += amount;
    }
    private void DetectResources()
    {
        resourcesInRange.Clear();

        Collider[] colliders = Physics.OverlapSphere(
            transform.position,
            detectionRadius
        );

        foreach (Collider collider in colliders)
        {


            ResourceNode resource =
                collider.GetComponentInParent<ResourceNode>();

            if (resource != null &&
                !resourcesInRange.Contains(resource))
            {
                resourcesInRange.Add(resource);
            }
        }

        if (currentResource != null &&
            (!resourcesInRange.Contains(currentResource) || !currentResource.CanHarvestFrom(transform.position)))
        {
            currentResource = null;
            harvestTimer = 0f;
        }
    }

    private void SelectNextResource()
    {
        foreach (ResourceNode resource in resourcesInRange)
        {
            if (!CanHarvest(resource))
                continue;

            currentResource = resource;
            harvestTimer = 0f;



            return;
        }
    }

    private bool CanHarvest(ResourceNode resource) =>
        resourceUnlockSystem.IsUnlocked(resource.Resource) && resource.CanHarvestFrom(transform.position);
}
