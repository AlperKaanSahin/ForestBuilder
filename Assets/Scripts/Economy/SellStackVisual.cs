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

    // Keep sale order independent of the spatial grouping.
    private readonly List<SellStackItem> items = new();
    private readonly Dictionary<ResourceDefinition, Pile> piles = new();
    private SellStackItem incoming;

    private struct Pile
    {
        public int index;
        public int count;
        public Vector3 size;
    }

    public int Count => items.Count;

    // Reserve the landing slot without making the moving item available for sale.
    public SellStackItem BeginTransfer(ResourceDefinition resource, GameObject visual)
    {
        bool fromBackpack = visual != null;
        if (!fromBackpack)
            visual = Instantiate(resource.StackVisualPrefab, transform);
        else
            visual.transform.SetParent(transform, true);

        incoming = new SellStackItem(resource, visual, fromBackpack ? resource.CarryScale : 1f);
        Layout();
        return incoming;
    }

    public void FinishTransfer()
    {
        incoming.Place();
        items.Add(incoming);
        incoming = null;
    }

    public SellStackItem RemoveLastItem()
    {
        if (items.Count == 0)
            return null;

        int last = items.Count - 1;
        SellStackItem item = items[last];
        items.RemoveAt(last);
        Layout();
        return item;
    }

    private void Layout()
    {
        piles.Clear();
        foreach (var item in items)
            Measure(item);
        if (incoming != null)
            Measure(incoming);
        if (piles.Count == 0)
            return;

        foreach (var item in items)
        {
            SetTarget(item);
            item.Place();
        }
        if (incoming != null)
            SetTarget(incoming);
    }

    private void Measure(SellStackItem item)
    {
        if (!piles.TryGetValue(item.Resource, out Pile pile))
            pile.index = piles.Count;

        item.Slot = pile.count++;
        pile.size = Vector3.Max(pile.size, item.Bounds.size);
        piles[item.Resource] = pile;
    }

    private void SetTarget(SellStackItem item)
    {
        Pile pile = piles[item.Resource];
        int across = piles.Count <= 3 ? piles.Count : Mathf.CeilToInt(Mathf.Sqrt(piles.Count));
        int deep = Mathf.CeilToInt((float)piles.Count / across);
        int row = pile.index / across;
        int rowLength = Mathf.Min(across, piles.Count - row * across);
        float width = 3.4f / across;
        float depth = 2.85f / deep;
        float x = (pile.index % across - (rowLength - 1) * 0.5f) * width;
        float z = (row - (deep - 1) * 0.5f) * depth;

        // Shrink oversized pieces only when a crowded cell cannot hold one full-size item.
        float scale = Mathf.Min(1f, Mathf.Min((width - .10f) / pile.size.x, (depth - .10f) / pile.size.z));
        Vector3 size = pile.size * scale;
        float dx = Mathf.Max(size.x + .02f, Mathf.Min(horizontalSpacing, size.x * 1.12f));
        float dz = Mathf.Max(size.z + .02f, Mathf.Min(depthSpacing, size.z * 1.12f));
        int columns = Mathf.Clamp(Mathf.FloorToInt((width - .06f) / dx), 1, maxColumns);
        int rows = Mathf.Clamp(Mathf.FloorToInt((depth - .06f) / dz), 1, maxRows);
        // Build a visible pile first, then add depth for larger deliveries.
        rows = Mathf.Min(rows, Mathf.CeilToInt((float)pile.count / (columns * 3)));
        int layer = item.Slot / (columns * rows);
        int slot = item.Slot % (columns * rows);
        int used = Mathf.Min(pile.count, columns * rows);
        columns = Mathf.Min(columns, used);
        rows = Mathf.CeilToInt((float)used / columns);
        x += (CenterOutIndex(slot % columns, columns) - (columns - 1) * .5f) * dx;
        z += (CenterOutIndex(slot / columns, rows) - (rows - 1) * .5f) * dz;
        float y = layer * Mathf.Max(size.y, Mathf.Min(verticalSpacing * scale, size.y * 1.04f)) - item.Bounds.min.y * scale;
        item.Target = new Vector3(x - item.Bounds.center.x * scale, y, z - item.Bounds.center.z * scale);
        item.Scale = item.OriginalScale * scale;
    }

    private static int CenterOutIndex(int index, int count)
    {
        int middle = count / 2;
        int step = (index + 1) / 2;
        return middle + (index % 2 == 0 ? step : -step);
    }
}
