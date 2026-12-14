using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RegionSelectionUI : MonoBehaviour
{
    [Serializable]
    private class CandidateCard
    {
        public TMP_Text biomeText;
        public TMP_Text resourcesText;
        public TMP_Text actionText;
        public Button selectButton;
    }

    [Header("References")]
    [SerializeField] private GameObject selectionPanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private ExpansionSystem expansionSystem;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private RerollSystem rerollSystem;
    [SerializeField] private Button rerollButton;
    [SerializeField] private TMP_Text rerollButtonText;


    [Header("Candidate Cards")]
    [SerializeField] private CandidateCard[] cards = new CandidateCard[3];

    private IReadOnlyList<RegionData> currentCandidates;
    private ExpansionPoint currentPoint;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private List<RegionData> debugChoices;
    private int page;

    public void RefreshDebugMode()
    {
        if (currentPoint && selectionPanel.activeSelf) Open(currentPoint);
    }

    private void ShowPage()
    {
        int start = page * cards.Length;
        currentCandidates = debugChoices.GetRange(start, Math.Min(cards.Length, debugChoices.Count - start));
        RefreshCandidateCards();
        RefreshRerollButton();
    }
#endif

    private void Awake()
    {
        selectionPanel.SetActive(false);

        closeButton.onClick.AddListener(Close);

        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;

            cards[i].selectButton.onClick.AddListener(
                () => SelectCandidate(index)
            );
        }
        rerollButton.onClick.AddListener(OnRerollClicked);
        rerollSystem.RerollsChanged += OnRerollsChanged;
    }

    public void Open(ExpansionPoint point)
    {
        if (point == null || !point.IsAvailable)
            return;

        HexCoordinates target = point.GetTargetCoordinates();

        RegionOffer offer = expansionSystem.GetOrCreateOffer(target);

        if (offer == null || offer.Candidates.Count == 0)
        {
            Debug.LogWarning("No region offer available.");
            return;
        }

        currentPoint = point;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        debugChoices = DeveloperPanel.AllBiomes ? expansionSystem.DebugBiomes(offer) : null;
        if (debugChoices != null)
        {
            page = 0;
            ShowPage();
            costText.text = $"Test  |  {expansionSystem.CurrentCost} coins";
            selectionPanel.SetActive(true);
            return;
        }
#endif
        currentCandidates = offer.Candidates;
        RefreshCandidateCards();
        RefreshRerollButton();



        costText.text = $"Expansion cost  ·  {expansionSystem.CurrentCost} coins";

        selectionPanel.SetActive(true);
    }

    private void RefreshCandidateCards()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            bool hasCandidate = i < currentCandidates.Count;

            cards[i].selectButton.interactable = hasCandidate;

            if (!hasCandidate)
            {
                cards[i].biomeText.text = "";
                cards[i].resourcesText.text = "";
                cards[i].actionText.text = "";
                continue;
            }

            RegionData candidate = currentCandidates[i];

            cards[i].biomeText.text = candidate.Biome.DisplayName;

            cards[i].resourcesText.text = DescribeResources(candidate.Biome);
            cards[i].actionText.text = "Select";
        }
    }

    private static string DescribeResources(BiomeDefinition biome)
    {
        HashSet<ResourceDefinition> seen = new();
        StringBuilder names = new();
        void Add(ResourceDefinition resource)
        {
            if (resource == null || !seen.Add(resource))
                return;
            if (names.Length > 0)
                names.Append("  ·  ");
            names.Append(resource.DisplayName);
        }

        foreach (ClusterDefinition cluster in biome.ClusterDefinitions)
        {
            if (cluster?.Prefab == null || !cluster.IsAvailable || cluster.MaxCount <= 0)
                continue;

            foreach (var source in cluster.Prefab.GetComponentsInChildren<IClusterResourceSource>(true))
                source.CollectResources(Add);
        }

        return names.ToString();
    }
    private void SelectCandidate(int index)
    {
        if (currentCandidates == null ||
            index < 0 ||
            index >= currentCandidates.Count)
        {
            return;
        }

        if (currentPoint == null || !currentPoint.IsAvailable)
            return;

        RegionData selected = currentCandidates[index];

        HexCoordinates target =
            currentPoint.GetTargetCoordinates();

        bool success = expansionSystem.TryExpand(
            target,
            selected
        );

        if (!success)
        {
            Debug.LogWarning("Expansion purchase failed.");
            return;
        }

        Debug.Log(
            $"Region created: {selected.Biome.DisplayName} | " +
            $"Coordinates: ({target.Q}, {target.R})"
        );

        Close();
    }
    private void OnRerollClicked()
    {
        if (currentPoint == null || !currentPoint.IsAvailable)
            return;

        HexCoordinates target = currentPoint.GetTargetCoordinates();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (debugChoices != null)
        {
            page = (page + 1) * cards.Length >= debugChoices.Count ? 0 : page + 1;
            ShowPage();
            return;
        }
#endif
        if (!expansionSystem.TryReroll(target))
            return;

        RegionOffer offer = expansionSystem.GetOrCreateOffer(target);

        currentCandidates = offer.Candidates;

        RefreshCandidateCards();
    }

    private void OnRerollsChanged(int amount)
    {
        RefreshRerollButton();
    }

    private void RefreshRerollButton()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (debugChoices != null)
        {
            int pages = (debugChoices.Count + cards.Length - 1) / cards.Length;
            rerollButtonText.text = $"Next ({page + 1}/{pages})";
            rerollButton.interactable = pages > 1;
            return;
        }
#endif
        int remaining = rerollSystem.AvailableRerolls;

        rerollButtonText.text = $"Reroll ({remaining})";
        rerollButton.interactable = remaining > 0;
    }

    public void CloseIfPoint(ExpansionPoint point)
    {
        if (currentPoint != point)
            return;

        Close();
    }

    public void Close()
    {
        selectionPanel.SetActive(false);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        debugChoices = null;
#endif
        currentPoint = null;
        currentCandidates = null;
    }

    private void OnDestroy()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(Close);

        if (rerollButton != null)
            rerollButton.onClick.RemoveListener(OnRerollClicked);

        if (rerollSystem != null)
            rerollSystem.RerollsChanged -= OnRerollsChanged;
    }
}
