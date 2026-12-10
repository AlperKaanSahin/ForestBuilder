using UnityEngine;

public class TreeResource : ResourceNode
{

    private TreeVisual treeVisual;

    private void Awake()
    {
        treeVisual = GetComponent<TreeVisual>();
    }

    public void Initialize(int health, float scale, SeededRandom random)
    {


        transform.localScale = Vector3.one * scale;
        transform.rotation = Quaternion.Euler(
            0f,
            random.Range(0f, 360f),
            0f
        );

        treeVisual?.SelectRandomVariant(random);

        InitializeNode(health);


    }
}
