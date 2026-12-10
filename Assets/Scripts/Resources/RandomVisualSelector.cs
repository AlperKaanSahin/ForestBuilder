using UnityEngine;

public class RandomVisualSelector : MonoBehaviour
{
    [SerializeField] private GameObject[] visualVariants;

    public void SelectRandomVariant(SeededRandom random)
    {
        if (visualVariants == null || visualVariants.Length == 0)
            return;

        foreach (GameObject variant in visualVariants)
        {
            if (variant != null)
                variant.SetActive(false);
        }

        int randomIndex = random.Range(0, visualVariants.Length);

        if (visualVariants[randomIndex] != null)
            visualVariants[randomIndex].SetActive(true);
    }
}
