using UnityEngine;

public sealed class ExplorerAnimation : MonoBehaviour
{
    [SerializeField] private Transform leftArm;
    [SerializeField] private Transform rightArm;
    [SerializeField] private Transform leftLeg;
    [SerializeField] private Transform rightLeg;
    [SerializeField] private Transform carryAnchor;
    [SerializeField] private Transform frameShelf;

    private CharacterController controller;
    private ResourceHarvester harvester;
    private Transform player;
    private Vector3 restPosition;
    private float stride;
    private float gait;
    private float harvestBlend;
    private GameObject equippedTool;
    private GameObject equippedToolPrefab;
    private bool sweeping;
    private bool fishing;
    private bool foraging;
    private float reachBlend;
    private Transform shakingTree;
    private Quaternion treeRestRotation;

    private void OnDisable() => ReleaseTree();

    private void ReleaseTree()
    {
        if (shakingTree != null)
            shakingTree.localRotation = treeRestRotation;
        shakingTree = null;
    }

    private void UpdateTreeShake(ResourceNode target)
    {
        Transform next = target is ForageResource fruit && fruit.ShakeTree ? target.transform : null;
        if (next != shakingTree)
        {
            ReleaseTree();
            shakingTree = next;
            if (next != null)
                treeRestRotation = next.localRotation;
        }

        if (next == null)
            return;

        float rocking = Mathf.Sin(harvester.SwingProgress * 4f * Mathf.PI);
        next.localRotation = treeRestRotation * Quaternion.Euler(0f, 0f, 4f * rocking);
        leftArm.localRotation = Quaternion.Euler(-76f + 9f * rocking, 0f, 9f);
        rightArm.localRotation = Quaternion.Euler(-76f + 9f * rocking, 0f, -9f);
    }

    private void Awake()
    {
        restPosition = transform.localPosition;
        controller = GetComponentInParent<CharacterController>();
        if (controller == null)
            return;

        player = controller.transform;
        harvester = player.GetComponentInChildren<ResourceHarvester>();
        var carryStack = player.GetComponentInChildren<CarryStackVisual>();
        if (carryStack != null && carryAnchor != null)
        {
            carryStack.transform.SetParent(carryAnchor, false);
            carryStack.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            carryStack.AttachShelf(frameShelf);
        }
    }

    private void LateUpdate()
    {
        if (controller == null || Time.deltaTime <= 0f)
            return;

        Vector3 heading = controller.velocity;
        heading.y = 0f;
        float speed = heading.magnitude;
        bool walking = speed > 0.12f;
        ResourceNode target = harvester != null ? harvester.Target : null;
        bool recovering = harvester != null && Time.time - harvester.LastHitTime < 0.13f;
        if (target != null)
        {
            sweeping = target is CropResource;
            fishing = target is FishingSpot;
            foraging = target is ForageResource fruit && !fruit.ShakeTree;
        }
        else if (!recovering)
        {
            sweeping = false;
            fishing = false;
            foraging = false;
        }
        UpdateTool(target, recovering);
        if (!walking && target != null)
        {
            Vector3 lookPosition = target is FishingSpot spot ? spot.LookPosition : target.transform.position;
            heading = lookPosition - player.position;
            heading.y = 0f;
        }

        if (heading.sqrMagnitude > 0.001f)
            player.rotation = Quaternion.RotateTowards(player.rotation, Quaternion.LookRotation(heading), 1000f * Time.deltaTime);

        gait = Mathf.MoveTowards(gait, walking ? Mathf.Clamp01(speed / 4f) : 0f, 7f * Time.deltaTime);
        harvestBlend = Mathf.MoveTowards(harvestBlend, target != null || recovering ? 1f : 0f, 15f * Time.deltaTime);
        stride = Mathf.Repeat(stride + speed * 2.9f * Time.deltaTime, 2f * Mathf.PI);
        float swing = Mathf.Sin(stride) * gait;
        float idle = Mathf.Sin(Time.time * 2.6f);
        float bob = Mathf.Abs(Mathf.Cos(stride)) * 0.045f * gait + idle * 0.014f * (1f - gait);
        float reach = foraging
            ? recovering
                ? 1f - Mathf.Clamp01((Time.time - harvester.LastHitTime) / 0.13f)
                : Mathf.SmoothStep(0f, 1f, harvester.SwingProgress)
            : 0f;
        reachBlend = Mathf.MoveTowards(reachBlend, reach, 15f * Time.deltaTime);
        transform.localPosition = restPosition + Vector3.up * (bob - 0.2f * reachBlend);
        transform.localRotation = Quaternion.Euler(gait * 5f + 34f * reachBlend, 0f, swing * 3f);

        leftLeg.localRotation = Quaternion.Euler(swing * 29f - 23f * reachBlend, 0f, 0f);
        rightLeg.localRotation = Quaternion.Euler(-swing * 29f - 23f * reachBlend, 0f, 0f);
        leftArm.localRotation = Quaternion.Euler(-swing * 23f + idle * 2f - 12f * harvestBlend, 0f, 0f);

        float chop = recovering
            ? Mathf.Lerp(-57f, -12f, (Time.time - harvester.LastHitTime) / 0.13f)
            : target != null ? SwingAngle(harvester.SwingProgress) : 0f;
        float sweep = recovering
            ? Mathf.Lerp(45f, 0f, (Time.time - harvester.LastHitTime) / 0.13f)
            : target != null ? Mathf.Lerp(-65f, 45f, Mathf.SmoothStep(0f, 1f, harvester.SwingProgress)) : 0f;
        float cast = target != null ? Mathf.Lerp(-120f, -48f, Mathf.SmoothStep(0f, 1f, harvester.SwingProgress)) : -48f;
        rightArm.localRotation = foraging || reachBlend > 0f
            ? Quaternion.Euler(Mathf.Lerp(swing * 23f, -67f, reachBlend), 0f, -7f * reachBlend)
            : fishing
            ? Quaternion.Euler(Mathf.Lerp(swing * 23f, cast, harvestBlend), 0f, 8f * harvestBlend)
            : sweeping
            ? Quaternion.Euler(Mathf.Lerp(swing * 23f, -55f, harvestBlend), sweep * harvestBlend, 13f * harvestBlend)
            : Quaternion.Euler(Mathf.Lerp(swing * 23f - idle * 2f, chop, harvestBlend), 0f, 14f * harvestBlend);
        UpdateTreeShake(target);
    }

    private void UpdateTool(ResourceNode target, bool recovering)
    {
        if (target == null && recovering)
            return;

        GameObject toolPrefab = target != null ? target.Resource.HarvestToolPrefab : null;
        if (toolPrefab == equippedToolPrefab)
            return;

        if (equippedTool != null)
            Destroy(equippedTool);
        equippedToolPrefab = toolPrefab;
        if (toolPrefab != null)
            equippedTool = Instantiate(toolPrefab, rightArm, false);
    }

    private static float SwingAngle(float progress)
    {
        if (progress < 0.26f)
            return -12f;
        if (progress < 0.74f)
            return Mathf.SmoothStep(-12f, -132f, (progress - 0.26f) / 0.48f);
        return Mathf.SmoothStep(-132f, -57f, (progress - 0.74f) / 0.26f);
    }
}
