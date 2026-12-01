
using UnityEngine;

public enum ResourcePieceShape
{
    Log,
    Rock,
    Nugget,
    Angular,
    Crystal
}

[CreateAssetMenu(
    fileName = "PieceVisualDefinition",
    menuName = "Forest Builder/Resources/Piece Visual Definition"
)]
public class ResourcePieceVisualDefinition : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string displayName;

    [Header("Appearance")]
    [SerializeField] private ResourcePieceShape shape;
    [SerializeField] private Material material;

    [Header("Secondary Material (Optional)")]
    [SerializeField] private Material secondaryMaterial;

    public Material SecondaryMaterial => secondaryMaterial;

    [Header("Dimensions")]
    [SerializeField]
    private Vector3 dimensions =
        new Vector3(0.3f, 0.25f, 0.3f);

    [Header("Shape Variation")]
    [SerializeField, Range(0f, 1f)]
    private float irregularity = 0.2f;

    [SerializeField, Range(0f, 1f)]
    private float flatness = 0.5f;

    [SerializeField, Range(0f, 1f)]
    private float sharpness = 0.5f;

    [Header("Crystal Settings")]
    [SerializeField, Range(3, 10)]
    private int crystalSides = 6;

    [SerializeField, Range(0.1f, 1f)]
    private float crystalTipLength = 0.3f;

    [Header("Randomization")]
    [SerializeField] private int seed = 42;
    [Header("Visual Source")]
    [SerializeField]
    private ResourceVisualSource visualSource =
    ResourceVisualSource.Procedural;

    [Header("Variants")]
    [SerializeField, Range(1, 12)]
    private int variantCount = 5;

    public int VariantCount => variantCount;

    [SerializeField]
    private GameObject visualPrefab;

    public ResourceVisualSource VisualSource => visualSource;
    public GameObject VisualPrefab => visualPrefab;

    public enum ResourceVisualSource
    {
        Prefab,
        Procedural
    }
    public string DisplayName => displayName;
    public ResourcePieceShape Shape => shape;
    public Material Material => material;
    public Vector3 Dimensions => dimensions;
    public float Irregularity => irregularity;
    public float Flatness => flatness;
    public float Sharpness => sharpness;
    public int CrystalSides => crystalSides;
    public float CrystalTipLength => crystalTipLength;
    public int Seed => seed;
}
