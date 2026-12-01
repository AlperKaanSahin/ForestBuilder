
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class ResourcePiece : MonoBehaviour
{
    [SerializeField] private ResourceDefinition resource;
    [SerializeField, Min(1)] private int amount = 1;

    public ResourceDefinition Resource => resource;
    public int Amount => amount;

    public bool IsCollectible { get; private set; }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            IsCollectible = true;
        }
    }
}
