using UnityEngine;

public sealed class CropRowSpawner : MonoBehaviour, IClusterResourceSource
{
    [SerializeField] private CropResource cropPrefab;

    public ResourceDefinition Resource => cropPrefab != null ? cropPrefab.Resource : null;

    public void CollectResources(System.Action<ResourceDefinition> add)
    {
        add(Resource);
    }

    public void Spawn(SeededRandom random)
    {
        transform.localRotation = Quaternion.Euler(0f, random.Range(0, 6) * 60f, 0f);
        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 4; column++)
            {
                CropResource crop = Instantiate(cropPrefab, transform);
                crop.transform.SetLocalPositionAndRotation(
                    new Vector3((column - 1.5f) * 1.35f, 0f, (row - 1f) * 1.55f),
                    Quaternion.Euler(0f, random.Range(-15f, 15f), 0f));
                crop.Initialize(random);
            }
        }
    }
}
