using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DecorationSpawner : MonoBehaviour
{
    [Header("Decoration Prefabs")]
    [SerializeField] private GameObject[] grassPrefabs;
    [SerializeField] private GameObject[] bushPrefabs;
    [SerializeField] private GameObject[] rockPrefabs;
    [SerializeField] private GameObject[] flowerPrefabs;

    [Header("Decoration Counts")]
    [SerializeField] private int grassCount = 30;
    [SerializeField] private int bushCount = 10;
    [SerializeField] private int rockCount = 6;
    [SerializeField] private int flowerCount = 8;

    [Header("References")]
    [SerializeField] private Region region;

    [Header("Spawn Restrictions")]
    [SerializeField] private LayerMask noSpawnLayer;
    [SerializeField] private float noSpawnRadius = 0.75f;
    [SerializeField] private int maxSpawnAttempts = 30;

    [Header("Scale Variation")]
    [SerializeField] private float minScale = 0.8f;
    [SerializeField] private float maxScale = 1.2f;

    private IEnumerator Start()
    {
        // The scene's starting region receives its biome during Start.
        yield return null;

        BiomeDefinition biome = region != null ? region.Data?.Biome : null;
        if (biome != null)
        {
            List<Vector3> patches = new();
            for (int i = 0; i < biome.DecorationPatchCount; i++)
            {
                if (TryGetSpawnPosition(null, 0f, out Vector3 center))
                    patches.Add(center);
            }

            SpawnLandmarks(biome);
            foreach (BiomeDefinition.Decoration decoration in biome.Decorations)
            {
                if (decoration.ClearanceRadius > 0f) continue;
                for (int i = 0; i < decoration.Count; i++)
                    SpawnDecoration(decoration.Prefab, decoration.Scale, visualOnly: true,
                        patches, biome.DecorationPatchRadius);
            }

            yield break;
        }

        SpawnDecorations(grassPrefabs, grassCount);
        SpawnDecorations(bushPrefabs, bushCount);
        SpawnDecorations(rockPrefabs, rockCount);
        SpawnDecorations(flowerPrefabs, flowerCount);
    }
    private void SpawnLandmarks(BiomeDefinition biome)
    {
        // Keep large scenery independent of the global random stream and player position.
        System.Random rng = null;
        List<(Vector3 center, float radius)> placed = null;
        foreach (var entry in biome.Decorations)
        {
            if (entry.ClearanceRadius <= 0f || !entry.Prefab) continue;
            rng ??= new System.Random(region.Data.Seed ^ 0x672123);
            placed ??= new();
            for (int i = 0; i < entry.Count; i++)
            {
                float scale = entry.Scale * Mathf.Lerp(minScale, maxScale, (float)rng.NextDouble());
                float radius = entry.ClearanceRadius * scale;
                for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
                {
                    float Axis() => ((float)rng.NextDouble() * 2f - 1f) * region.Radius;
                    Vector3 point = region.Center + new Vector3(Axis(), 0f, Axis());
                    if (!region.CanFitCircle(point, radius + 3f) ||
                        Physics.CheckSphere(point, radius, noSpawnLayer) ||
                        placed.Exists(other => Vector3.Distance(point, other.center) < radius + other.radius + 1f))
                        continue;

                    bool nearResource = false;
                    foreach (var node in region.GeneratedNodes)
                    {
                        if (!node || Vector3.Distance(node.transform.position, point) >= radius + 1.8f) continue;
                        nearResource = true;
                        break;
                    }
                    if (nearResource) continue;

                    var rotation = Quaternion.Euler(0f, rng.Next(360), 0f);
                    Instantiate(entry.Prefab, point, rotation, transform).transform.localScale *= scale;
                    placed.Add((point, radius));
                    break;
                }
            }
        }
    }

    private void SpawnDecorations(GameObject[] prefabs, int count)
    {
        if (prefabs == null || prefabs.Length == 0)
            return;

        for (int i = 0; i < count; i++)
        {
            GameObject prefab = prefabs[
                Random.Range(0, prefabs.Length)
            ];
            SpawnDecoration(prefab, 1f, visualOnly: false);
        }
    }

    private void SpawnDecoration(GameObject prefab, float scale, bool visualOnly,
        IReadOnlyList<Vector3> patches = null, float patchRadius = 0f)
    {
        if (prefab == null || !TryGetSpawnPosition(patches, patchRadius, out Vector3 position))
            return;

        Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        GameObject decoration = Instantiate(prefab, position, rotation, transform);
        decoration.transform.localScale *= scale * Random.Range(minScale, maxScale);

        if (visualOnly)
        {
            foreach (Collider collider in decoration.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
        }
    }
    private bool TryGetSpawnPosition(
        IReadOnlyList<Vector3> patches, float patchRadius, out Vector3 spawnPosition)
    {
        if (region == null)
        {
            spawnPosition = Vector3.zero;
            return false;
        }

        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            Vector3 candidatePosition;
            if (patches != null && patches.Count > 0 && Random.value < 0.75f)
            {
                Vector2 offset = Random.insideUnitCircle * patchRadius;
                Vector3 center = patches[Random.Range(0, patches.Count)];
                candidatePosition = center + new Vector3(offset.x, 0f, offset.y);
                if (!region.CanFitCircle(candidatePosition, noSpawnRadius))
                    continue;
            }
            else if (!region.TryGetRandomPoint(noSpawnRadius, out candidatePosition))
            {
                continue;
            }

            bool blocked = Physics.CheckSphere(
                candidatePosition,
                noSpawnRadius,
                noSpawnLayer
            );

            if (!blocked)
            {
                spawnPosition = candidatePosition;
                return true;
            }
        }

        spawnPosition = Vector3.zero;
        return false;
    }


}
