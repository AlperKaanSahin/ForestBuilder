using UnityEngine;

public sealed class JungleGroveSpawner : MonoBehaviour, IClusterResourceSource
{
    [SerializeField] private CropResource bananaPrefab;
    [SerializeField] private CropResource rubberPrefab;

    public void CollectResources(System.Action<ResourceDefinition> add)
    {
        add(bananaPrefab != null ? bananaPrefab.Resource : null);
        add(rubberPrefab != null ? rubberPrefab.Resource : null);
    }

    public void Spawn(SeededRandom random)
    {
        transform.localRotation = Quaternion.Euler(0f, random.Range(0f, 360f), 0f);
        int count = random.Range(4, 6);
        int rubberCount = random.Range(1, 3);
        for (int i = 0; i < count; i++)
        {
            // Separate the taller crowns and leave a walkable opening in the middle.
            bool rubber = i == 0 || (i == 2 && rubberCount == 2);
            float angle = i * 2f * Mathf.PI / count;
            Vector2 offset = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle))
                * random.Range(2.32f, 2.68f) + random.InsideUnitCircle() * .14f;
            CropResource tree = Instantiate(rubber ? rubberPrefab : bananaPrefab, transform);
            tree.transform.SetLocalPositionAndRotation(new Vector3(offset.x, 0f, offset.y),
                Quaternion.Euler(0f, random.Range(0f, 360f), 0f));
            tree.Initialize(random);
        }
    }
}
