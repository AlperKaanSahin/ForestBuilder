using System.Collections.Generic;
using UnityEngine;

public class SellStackVisual : MonoBehaviour
{
    [Header("Stack Layout")]
    [SerializeField, Min(1)] private int maxColumns = 4;
    [SerializeField, Min(1)] private int maxRows = 3;

    [SerializeField] private float horizontalSpacing = 0.6f;
    [SerializeField] private float depthSpacing = 0.5f;
    [SerializeField] private float verticalSpacing = 0.25f;

    private readonly List<SellStackItem> items =
        new List<SellStackItem>();

    public int Count => items.Count;

    public SellStackItem AddResource(ResourceDefinition resource, GameObject visual)
    {
        if (resource == null)
            return null;

        if (visual == null)
        {
            if (resource.StackVisualPrefab == null)
                return null;

            visual = Instantiate(resource.StackVisualPrefab, transform);
        }

        GetNextPlacement(out Vector3 position, out Quaternion rotation);
        visual.transform.SetParent(transform, true);
        visual.transform.SetPositionAndRotation(position, rotation);

        SellStackItem item =
            new SellStackItem(resource, visual);

        items.Add(item);

        return item;
    }

    public SellStackItem RemoveLastItem()
    {
        if (items.Count == 0)
            return null;

        int lastIndex = items.Count - 1;

        SellStackItem item = items[lastIndex];
        items.RemoveAt(lastIndex);

        return item;
    }

    public void GetNextPlacement(out Vector3 position, out Quaternion rotation)
    {
        int columns = Mathf.Max(1, maxColumns);
        int rows = Mathf.Max(1, maxRows);
        int layerSize = columns * rows;
        int layer = items.Count / layerSize;
        int slot = items.Count % layerSize;
        int column = CenterOutIndex(slot % columns, columns);
        int row = CenterOutIndex(slot / columns, rows);
        float stagger = (row % 2 == 0 ? -1f : 1f) * horizontalSpacing * 0.12f;

        Vector3 offset = new Vector3(
            (column - (columns - 1) * 0.5f) * horizontalSpacing + stagger,
            layer * verticalSpacing,
            (row - (rows - 1) * 0.5f) * depthSpacing
        );
        float yaw = (slot % 3 - 1) * 7f;
        position = transform.TransformPoint(offset);
        rotation = transform.rotation * Quaternion.Euler(90f, yaw, 0f);
    }

    private static int CenterOutIndex(int index, int count)
    {
        int middle = (count - 1) / 2;
        int step = (index + 1) / 2;
        return middle + (index % 2 == 0 ? -step : step);
    }
}
