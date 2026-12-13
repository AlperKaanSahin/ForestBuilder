using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class SellZone : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private PlayerCurrency playerCurrency;
    [SerializeField] private SellStackVisual sellStackVisual;
    [SerializeField] private CarryStackVisual carryStackVisual;
    [SerializeField] private SellCoinEffect sellCoinEffect;
    [SerializeField] private ResourceValueCalculator resourceValueCalculator;

    [Header("Transfer")]
    [SerializeField] private float transferInterval = 0.15f;
    [SerializeField] private float transferDuration = 0.25f;

    [Header("Selling")]
    [SerializeField] private float startingSellInterval = 0.20f;
    [SerializeField] private float minimumSellInterval = 0.06f;
    [SerializeField] private float sellAcceleration = 0.02f;

    private BoxCollider zoneCollider;

    private bool playerInside;

    private Coroutine transferCoroutine;
    private Coroutine sellCoroutine;
    private readonly List<ResourceDefinition> pendingSales = new();
    private float SaleSpeedMultiplier => resourceValueCalculator.SaleSpeedMultiplier;

    public long PendingBaseValue
    {
        get
        {
            long total = 0;
            foreach (ResourceDefinition resource in pendingSales)
                total += resource.BaseSellValue;
            return total;
        }
    }

    private void Awake()
    {
        zoneCollider = GetComponent<BoxCollider>();
    }

    public void Initialize(
    Transform player,
    PlayerInventory inventory,
    PlayerCurrency currency,
    CarryStackVisual carryVisual,
    ResourceValueCalculator valueCalculator)
    {
        this.player = player;
        playerInventory = inventory;
        playerCurrency = currency;
        carryStackVisual = carryVisual;
        resourceValueCalculator = valueCalculator;
    }

    private void Update()
    {
        if (player == null || Time.timeScale <= 0f)
            return;

        Bounds bounds = zoneCollider.bounds;

        bool isInside =
            player.position.x >= bounds.min.x &&
            player.position.x <= bounds.max.x &&
            player.position.z >= bounds.min.z &&
            player.position.z <= bounds.max.z;

        if (isInside && !playerInside)
        {
            playerInside = true;
            StartTransfer();
        }
        else if (!isInside && playerInside)
        {
            playerInside = false;
        }
    }

    private void StartTransfer()
    {
        if (transferCoroutine != null || carryStackVisual.Count == 0)
            return;

        transferCoroutine = StartCoroutine(TransferResources());
    }

    private IEnumerator TransferResources()
    {
        while (playerInside && carryStackVisual.Count > 0)
        {
            CarryStackItem carryItem =
                carryStackVisual.TakeLastItem();

            if (carryItem == null)
                break;

            if (playerInventory.TryRemoveResource(
                    carryItem.Resource,
                    1))
            {
                pendingSales.Add(carryItem.Resource);
                SellStackItem incoming = sellStackVisual.BeginTransfer(carryItem.Resource, carryItem.Visual);
                yield return MoveResourceToSellStack(incoming);
                sellStackVisual.FinishTransfer();

                StartSelling();
            }
            else
            {
                Debug.LogWarning(
                    $"Could not remove " +
                    $"{carryItem.Resource.DisplayName} " +
                    $"from inventory."
                );

                break;
            }

            yield return new WaitForSeconds(
                transferInterval / SaleSpeedMultiplier
            );
        }

        transferCoroutine = null;
    }

    private IEnumerator MoveResourceToSellStack(SellStackItem incoming)
    {
        GameObject resourceVisual = incoming.Visual;
        Vector3 startPosition =
            resourceVisual.transform.position;

        Quaternion startRotation =
            resourceVisual.transform.rotation;

        Vector3 startScale = resourceVisual.transform.localScale;

        float elapsedTime = 0f;

        float duration = transferDuration / SaleSpeedMultiplier;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsedTime / duration
            );

            t = Mathf.SmoothStep(0f, 1f, t);

            Vector3 targetPosition = sellStackVisual.transform.TransformPoint(incoming.Target);
            Quaternion targetRotation = sellStackVisual.transform.rotation * incoming.Rotation;
            resourceVisual.transform.localScale = Vector3.Lerp(startScale, incoming.Scale, t);
            Vector3 lift = Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.45f);
            resourceVisual.transform.position = Vector3.Lerp(startPosition, targetPosition, t) + lift;

            resourceVisual.transform.rotation =
                Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    t
                );

            yield return null;
        }
    }

    private void StartSelling()
    {
        if (sellCoroutine != null)
            return;

        sellCoroutine = StartCoroutine(
            SellResources()
        );
    }

    private IEnumerator SellResources()
    {
        float currentSellInterval =
            startingSellInterval;

        while (sellStackVisual.Count > 0)
        {
            yield return new WaitForSeconds(
                currentSellInterval / SaleSpeedMultiplier
            );

            SellStackItem sellItem =
                sellStackVisual.RemoveLastItem();

            if (sellItem == null)
                break;

            Vector3 coinStartPosition =
                sellStackVisual.transform.position;

            if (sellItem.Visual != null)
            {
                coinStartPosition =
                    sellItem.Visual.transform.position;

                Destroy(sellItem.Visual);
            }

            if (sellCoinEffect != null)
            {
                yield return StartCoroutine(
                    sellCoinEffect.PlayCoinEffect(
                        coinStartPosition,
                        SaleSpeedMultiplier
                    )
                );
            }

            int sellValue =
                resourceValueCalculator.CalculateSalePayout(
                    sellItem.Resource
                );

            pendingSales.Remove(sellItem.Resource);
            playerCurrency.AddCoins(sellValue);

            currentSellInterval = Mathf.Max(
                minimumSellInterval,
                currentSellInterval - sellAcceleration
            );
        }

        sellCoroutine = null;
    }
}
