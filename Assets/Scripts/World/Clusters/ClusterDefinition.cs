using System;
using UnityEngine;

[Serializable]
public class ClusterDefinition
{
    [SerializeField] private ResourceCluster prefab;
    [SerializeField] private int minCount = 1;
    [SerializeField] private int maxCount = 1;

    // Preserve cluster order and resource indices for seeds and saves through v11.
    [SerializeField, HideInInspector] private int legacyMinCount;
    [SerializeField, HideInInspector] private int legacyMaxCount;
    private bool UseLegacyCounts => RunSeed.GenerationVersion < 12 && legacyMaxCount > 0;

    [SerializeField, Min(1)] private int introducedInGeneration = 1;

    public bool IsAvailable => introducedInGeneration <= RunSeed.GenerationVersion;
    public ResourceCluster Prefab => prefab;
    public int MinCount => UseLegacyCounts ? legacyMinCount : minCount;
    public int MaxCount => UseLegacyCounts ? legacyMaxCount : maxCount;
}