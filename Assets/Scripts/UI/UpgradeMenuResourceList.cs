using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(VerticalLayoutGroup))]
public sealed class UpgradeMenuResourceList : MonoBehaviour
{
    [Serializable]
    private struct Offer
    {
        public ResourceDefinition resource;
        [Min(0), Tooltip("Legacy runs (v1-9)")] public int price;
    }

    [SerializeField] private TMP_Text title;
    [SerializeField] private ResourceUnlockUpgradeUI stoneCard;
    [SerializeField] private ResourceUnlockUpgrade stoneUpgrade;
    [SerializeField] private Offer[] offers;

    private void Awake()
    {
        VerticalLayoutGroup originalLayout = GetComponent<VerticalLayoutGroup>();
        originalLayout.enabled = false;

        RectTransform viewport = AddRect("Upgrade List", transform);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(originalLayout.padding.left, originalLayout.padding.bottom);
        viewport.offsetMax = new Vector2(-originalLayout.padding.right, -110f);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform content = AddRect("Content", viewport);
        content.anchorMin = Vector2.up;
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = originalLayout.spacing;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child == title.transform || child == viewport)
                continue;

            child.SetParent(content, false);
            child.SetAsFirstSibling();
        }

        TMP_Text heading = Instantiate(title, content);
        heading.gameObject.name = "Resource Unlocks Heading";
        heading.text = "Resource unlocks";
        heading.fontSize = 34f;
        heading.transform.SetSiblingIndex(stoneCard.transform.GetSiblingIndex());

        foreach (Offer offer in offers)
        {
            if (offer.resource == null)
                continue;

            ResourceUnlockUpgradeUI card = Instantiate(stoneCard, content);
            card.gameObject.name = $"Unlock {offer.resource.DisplayName}";
            ResourceUnlockUpgrade upgrade = card.gameObject.AddComponent<ResourceUnlockUpgrade>();
            upgrade.InitializeFrom(stoneUpgrade, offer.resource, offer.price);
            card.Bind(upgrade);
        }

        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 42f;
    }

    private static RectTransform AddRect(string objectName, Transform parent)
    {
        GameObject child = new GameObject(objectName, typeof(RectTransform));
        child.layer = parent.gameObject.layer;
        RectTransform rect = (RectTransform)child.transform;
        rect.SetParent(parent, false);
        return rect;
    }
}
