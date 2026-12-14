
using System.Collections.Generic;
using UnityEngine;

public class CarryStackVisual : MonoBehaviour
{
    [SerializeField]
    private float verticalSpacing = 0.25f;

    private const int ItemsPerRow = 3;
    private const float RowSpacing = 0.29f;
    private const float RowHeight = 0.23f;
    private const float RearDepth = 0.26f;

    private Transform shelf;
    private Vector3 shelfPosition;
    private Vector3 shelfScale;

    public void AttachShelf(Transform frameShelf)
    {
        shelf = frameShelf;
        if (shelf == null)
            return;

        shelfPosition = shelf.localPosition;
        shelfScale = shelf.localScale;
        LayoutItems();
    }

    private readonly List<CarryStackItem> items =
        new List<CarryStackItem>();

    public int Count => items.Count;

    public void AddResource(ResourceDefinition resource)
    {
        if (resource == null || resource.StackVisualPrefab == null)
            return;

        GameObject visual = Instantiate(
            resource.StackVisualPrefab,
            transform
        );

        visual.transform.localScale *= resource.CarryScale;
        items.Add(
            new CarryStackItem(resource, visual)
        );
        LayoutItems();
    }

    public CarryStackItem TakeLastItem()
    {
        if (items.Count == 0)
            return null;

        int lastIndex = items.Count - 1;

        CarryStackItem item = items[lastIndex];
        items.RemoveAt(lastIndex);
        LayoutItems();

        return item;
    }

    private void LayoutItems()
    {
        int compactCount = 0;
        int woodCount = 0;
        int wheatCount = 0;
        int fishCount = 0;
        foreach (CarryStackItem item in items)
        {
            switch (item.Resource.SaveId)
            {
                case "wood": woodCount++; break;
                case "wheat": wheatCount++; break;
                case "fish": fishCount++; break;
                default:
                    if (item.Resource.CarryInRows)
                        compactCount++;
                    break;
            }
        }

        // Keep the front edge fixed and support the second pile only for mixed loads.
        int rearCount = items.Count - woodCount - wheatCount - fishCount;
        float extension = woodCount > 0 && rearCount > 0 ? RearDepth : 0f;
        if (shelf != null)
        {
            shelf.localPosition = shelfPosition + Vector3.back * (extension * 0.5f);
            shelf.localScale = shelfScale + Vector3.forward * extension;
        }

        float compactHeight = ((compactCount + ItemsPerRow - 1) / ItemsPerRow) * RowHeight;
        int woodIndex = 0;
        int wheatIndex = 0;
        int fishIndex = 0;
        int compactIndex = 0;
        int stackIndex = 0;
        float stackHeight = compactHeight;
        foreach (CarryStackItem item in items)
        {
            Vector3 position;
            Vector3 rotation = item.Resource.CarryRotation;
            if (item.Resource.SaveId == "wheat")
            {
                position = HipPosition(wheatIndex, wheatCount, -1f, .145f);
                rotation.y += Variation(wheatIndex++) * 9f;
            }
            else if (item.Resource.SaveId == "fish")
            {
                position = HipPosition(fishIndex, fishCount, 1f, .095f);
                rotation.y += 90f + Variation(fishIndex++) * 10f;
            }
            else if (item.Resource.SaveId == "wood")
            {
                float shift = Variation(woodIndex);
                position = new Vector3(shift * .055f, woodIndex * verticalSpacing,
                    Variation(woodIndex * 3) * .022f);
                rotation.y += shift * 4f;
                woodIndex++;
            }
            else if (item.Resource.CarryInRows)
            {
                int row = compactIndex / ItemsPerRow;
                int column = compactIndex % ItemsPerRow;
                int rowCount = Mathf.Min(ItemsPerRow, compactCount - row * ItemsPerRow);
                float x = (column - (rowCount - 1) * 0.5f) * RowSpacing;
                position = new Vector3(x + Variation(compactIndex) * .022f,
                    row * RowHeight, -.10f - extension + Variation(compactIndex + 4) * .028f);
                // Keep long crystal tips facing away from the backpack.
                rotation.y += item.Resource.SaveId == "crystal"
                    ? Variation(compactIndex + 1) * 5f
                    : compactIndex * 47f;
                compactIndex++;
            }
            else
            {
                position = new Vector3(Variation(stackIndex) * .025f,
                    stackHeight, -extension + Variation(stackIndex) * .018f);
                float height = item.Resource.CarryLayerHeight;
                stackHeight += (height > 0f ? height : verticalSpacing) * item.Resource.CarryScale;
                stackIndex++;
            }

            item.Visual.transform.SetLocalPositionAndRotation(
                position + item.Resource.CarryPositionOffset * item.Resource.CarryScale,
                Quaternion.Euler(rotation));
        }
    }

    // Slot-based offsets stay stable during relayout and never consume game randomness.
    private static float Variation(int index) => Mathf.Sin(index * 2.39f);

    private static Vector3 HipPosition(int index, int count, float side, float spacing)
    {
        // Keep the load at belt height even with a fully upgraded inventory.
        int columns = Mathf.Min(3, Mathf.CeilToInt(count / 5f));
        int rows = (count + columns - 1) / columns;
        float step = Mathf.Min(spacing, .36f / Mathf.Max(1, rows - 1));
        return new Vector3(side * (.405f + index % columns * .155f),
            -.53f + index / columns * step, .245f + Variation(index) * .04f);
    }
}
