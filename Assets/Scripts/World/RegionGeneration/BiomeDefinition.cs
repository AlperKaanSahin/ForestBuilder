using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "BiomeDefinition",
    menuName = "Forest Builder/Biome Definition"
)]
public class BiomeDefinition : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string displayName;

    [Header("Clusters")]
    [SerializeField] private List<ClusterDefinition> clusterDefinitions = new();

    [Header("Visuals")]
    [SerializeField] private Material groundMaterial;

    [Header("Generation")]
    [SerializeField, Min(0f)]
    private float selectionWeight = 1f;

    public float SelectionWeight => selectionWeight;

    public string DisplayName => displayName;
    public IReadOnlyList<ClusterDefinition> ClusterDefinitions => clusterDefinitions;

    public Material GroundMaterial => groundMaterial;
}