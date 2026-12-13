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
    [SerializeField] private int baseSellValue = 1;

    [Header("Visual")]
    [SerializeField] private GameObject stackVisualPrefab;
    [SerializeField] private ResourcePiece groundPiecePrefab;
    [SerializeField] private GameObject harvestToolPrefab;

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
    public int BaseSellValue => baseSellValue;
    public GameObject StackVisualPrefab => stackVisualPrefab;
    public ResourcePiece GroundPiecePrefab => groundPiecePrefab;
    public GameObject HarvestToolPrefab => harvestToolPrefab;
}
