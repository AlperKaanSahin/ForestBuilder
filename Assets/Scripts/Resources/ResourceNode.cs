using System;
using UnityEngine;

public abstract class ResourceNode : MonoBehaviour
{
    [SerializeField] private ResourceDefinition resource;

    private int currentHealth;
    private bool isInitialized;
    private bool isDepleted;

    public ResourceDefinition Resource => resource;
    public int InitialHealth { get; private set; }
    public int RemainingHealth => Mathf.Max(0, currentHealth);
    public bool CanRegrow { get; set; }

    public event Action Depleted;

    public virtual bool CanHarvestFrom(Vector3 position) => true;

    protected void InitializeNode(int health)
    {
        InitialHealth = health;
        currentHealth = health;
        isInitialized = true;
        isDepleted = false;
    }

    public void RestoreHealth(int health)
    {
        currentHealth = Mathf.Clamp(health, 0, InitialHealth);
        if (currentHealth == 0)
            RemoveNode();
    }

    public bool TakeDamage(int damage)
    {
        if (!isInitialized || isDepleted || damage <= 0)
            return false;

        currentHealth -= damage;



        if (currentHealth <= 0)
        {
            Deplete();
            return true;
        }

        return false;
    }

    public void Regrow()
    {
        InitializeNode(InitialHealth);
        gameObject.SetActive(true);
    }

    private void Deplete()
    {
        if (isDepleted)
            return;

        isDepleted = true;

        Depleted?.Invoke();

        RemoveNode();
    }

    private void RemoveNode()
    {
        isDepleted = true;
        gameObject.SetActive(false);
        if (!CanRegrow)
            Destroy(gameObject);
    }
}
