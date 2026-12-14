using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "BiomeDefinition",
    menuName = "Forest Builder/Biome Definition"
)]
public class BiomeDefinition : ScriptableObject
{
    [System.Serializable]
    public struct Decoration
    {
        [SerializeField] private GameObject prefab;
        [SerializeField, Min(0)] private int count;
        [SerializeField, Min(0.01f)] private float scale;
        [SerializeField, Min(0)] private float clearanceRadius;
        public float ClearanceRadius => clearanceRadius;

        public GameObject Prefab => prefab;
        public int Count => count;
        public float Scale => Mathf.Max(0.01f, scale);
    }

    [Header("Identity")]
    [SerializeField] private string displayName;

    [Header("Clusters")]
    [SerializeField] private List<ClusterDefinition> clusterDefinitions = new();

    [Header("Visuals")]
    [SerializeField, ColorUsage(false)] private Color minimapColor = new Color32(126, 166, 101, 255);
    [SerializeField] private Material groundMaterial;
    [SerializeField] private List<Decoration> decorations = new();
    [SerializeField, Min(0)] private int decorationPatchCount;
    [SerializeField, Min(0.1f)] private float decorationPatchRadius = 4f;

    [Header("Generation")]
    [SerializeField, Min(0f)]
    private float selectionWeight = 1f;
    [SerializeField, Min(1)] private int introducedInGeneration = 1;

    public float SelectionWeight => selectionWeight;
    public int IntroducedInGeneration => introducedInGeneration;

    public string DisplayName => displayName;
    public IReadOnlyList<ClusterDefinition> ClusterDefinitions => clusterDefinitions;

    public Color MinimapColor => minimapColor;
    public Material GroundMaterial => groundMaterial;
    public IReadOnlyList<Decoration> Decorations => decorations;
    public int DecorationPatchCount => decorationPatchCount;
    public float DecorationPatchRadius => decorationPatchRadius;
}
