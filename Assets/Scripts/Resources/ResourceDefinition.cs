using UnityEngine;

[CreateAssetMenu(
    fileName = "ResourceDefinition",
    menuName = "Forest Builder/Resource Definition"
)]
public class ResourceDefinition : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string displayName;
    [SerializeField] private string saveId;

    [Header("Economy")]
    [SerializeField, Min(1)] private int baseSellValue = 1;
    [SerializeField, HideInInspector] private int legacySellValue;
    [SerializeField, Min(0)] private int unlockCost;

    [System.Serializable]
    public struct Harvest
    {
        [Min(1)] public int health;
        [Min(1)] public int minDrops;
        [Min(1)] public int maxDrops;

        public int Roll(SeededRandom random) =>
            random.Range(minDrops, Mathf.Max(minDrops, maxDrops) + 1);
    }

    [Header("Harvest per node")]
    [SerializeField] private Harvest standard = new Harvest { health = 1, minDrops = 1, maxDrops = 1 };
    [Tooltip("Trees and mineral spawners only. Zero health uses Standard.")]
    [SerializeField] private Harvest small;
    [Tooltip("Trees and mineral spawners only. Zero health uses Standard.")]
    [SerializeField] private Harvest large;

    public int UnlockCost => unlockCost;
    public Harvest Standard => standard;
    public Harvest ForScale(float scale, float largeThreshold)
    {
        if (scale < 0.95f && small.health > 0) return small;
        bool isLarge = scale >= largeThreshold && large.health > 0;
        var rule = isLarge ? large : standard;
        // v10 marble used 1-2 drops for medium deposits and 2 for large ones.
        if (RunSeed.GenerationVersion == 10 && saveId == "ancient_marble")
        {
            rule.minDrops = isLarge ? 2 : 1;
            rule.maxDrops = 2;
        }
        return rule;
    }

    [Header("Visual")]
    [SerializeField] private GameObject stackVisualPrefab;
    [SerializeField] private ResourcePiece groundPiecePrefab;
    [SerializeField] private GameObject harvestToolPrefab;

    [Header("Carry Settings")]
    [SerializeField, Min(1)] private int carryWeight = 1;
    [SerializeField, Min(0.01f)] private float carryScale = 1f;

    public int CarryWeight => RunSeed.GenerationVersion >= 11 ? Mathf.Max(1, carryWeight) : 1;
    public float CarryScale => RunSeed.GenerationVersion >= 11 ? carryScale : 1f;

    [Header("Carry Visual Settings")]
    [SerializeField] private bool carryInRows;
    [SerializeField, Min(0f)] private float carryLayerHeight;
    public float CarryLayerHeight => carryLayerHeight;
    public bool CarryInRows => carryInRows;

    [SerializeField]
    private Vector3 carryRotation = Vector3.zero;

    public Vector3 CarryRotation => carryRotation;

    [SerializeField]
    private Vector3 carryPositionOffset = Vector3.zero;

    public Vector3 CarryPositionOffset => carryPositionOffset;

    public string DisplayName => displayName;
    public string SaveId => saveId;
    public int BaseSellValue => RunSeed.UsesResourceEconomy || legacySellValue == 0
        ? baseSellValue : legacySellValue;
    public GameObject StackVisualPrefab => stackVisualPrefab;
    public ResourcePiece GroundPiecePrefab => groundPiecePrefab;
    public GameObject HarvestToolPrefab => harvestToolPrefab;
}
