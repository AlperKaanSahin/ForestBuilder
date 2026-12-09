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

            foreach (BiomeDefinition.Decoration decoration in biome.Decorations)
            {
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
