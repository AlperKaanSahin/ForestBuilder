using System.Collections;
using UnityEngine;

public sealed class OysterShell : MonoBehaviour
{
    [SerializeField] private ResourceNode oyster;
    [SerializeField] private Transform lid;

    private void OnEnable()
    {
        oyster.Depleted += Open;
    }

    private void OnDisable()
    {
        oyster.Depleted -= Open;
    }

    private void Open()
    {
        transform.SetParent(oyster.transform.parent, true);
        StartCoroutine(AnimateOpening());
    }

    private IEnumerator AnimateOpening()
    {
        const float duration = 0.18f;
        Quaternion closed = lid.localRotation;
        Quaternion open = closed * Quaternion.Euler(-72f, 0f, 0f);
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            lid.localRotation = Quaternion.Slerp(closed, open, elapsed / duration);
            yield return null;
        }

        lid.localRotation = open;
        yield return new WaitForSeconds(0.55f);
        Destroy(gameObject);
    }
}
