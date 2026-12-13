using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class RunInterface : MonoBehaviour
{
    [SerializeField] private GameCompletionSystem run;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Sprite panelSprite;
    [SerializeField] private RectTransform minimap;
    [SerializeField] private RectTransform upgradePanel;

    private static readonly Color32 Panel = new Color32(28, 47, 41, 250);
    private static readonly Color32 Card = new Color32(53, 80, 69, 255);
    private static readonly Color32 Cream = new Color32(248, 242, 221, 255);
    private static readonly Color32 Sage = new Color32(202, 219, 203, 255);
    private static readonly Color32 Gold = new Color32(253, 207, 115, 255);

    private Canvas canvas;
    private RectTransform hud;
    private TMP_Text carryValue, coinValue, regionValue, timeValue;
    private RectTransform results;
    private RectTransform pauseMenu;
    private TMP_Text pauseStatus, recoveryNotice;
    private RectTransform recoveryPanel;
    private float resumeTimeScale, recoveryNoticeUntil;
    private TMP_Text finishTime, bestTime, resultSeed;
    private TMP_Text reward;
    private TMP_Text copySeedLabel;
    private Button replayButton, menuButton, copySeedButton;
    private long shownSecond = -1;
    private int shownCoins = -1, shownRegions = -1, shownCarry = -1, shownCapacity = -1;
    private float previousTopInset = -1f;
    private bool loading;

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
        BuildHud();
        BuildResults();
        BuildPauseMenu();
        run.GameCompleted += ShowResults;
        run.StarterWoodRegrew += ShowRecoveryNotice;
    }

    private void OnDestroy()
    {
        if (run != null)
        {
            run.GameCompleted -= ShowResults;
            run.StarterWoodRegrew -= ShowRecoveryNotice;
        }
        if (pauseMenu != null && pauseMenu.gameObject.activeSelf)
            Time.timeScale = resumeTimeScale;
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            TogglePause();
        if (recoveryNotice.gameObject.activeSelf && Time.unscaledTime >= recoveryNoticeUntil)
            recoveryNotice.gameObject.SetActive(false);

        float topInset = (Screen.height - Screen.safeArea.yMax) / canvas.scaleFactor;
        if (!Mathf.Approximately(previousTopInset, topInset))
        {
            previousTopInset = topInset;
            hud.anchoredPosition = new Vector2(0f, -24f - topInset);
            minimap.anchoredPosition = new Vector2(-38f, -159f - topInset);
        }

        recoveryPanel.gameObject.SetActive(run.CanReplantStarterWood && !run.IsCompleted);
        bool recoveryVisible = recoveryPanel.gameObject.activeSelf || recoveryNotice.gameObject.activeSelf;
        bool upgrading = upgradePanel != null && upgradePanel.gameObject.activeSelf;
        minimap.gameObject.SetActive(!upgrading && !recoveryVisible);
        if (upgrading)
            FitUpgradePanel(recoveryVisible ? 394f : 238f);

        if (shownCarry != inventory.TotalAmount || shownCapacity != inventory.MaxCapacity)
        {
            shownCarry = inventory.TotalAmount;
            shownCapacity = inventory.MaxCapacity;
            carryValue.text = $"{shownCarry} / {shownCapacity}";
        }

        if (shownCoins != run.CurrentCoins)
        {
            shownCoins = run.CurrentCoins;
            coinValue.text = shownCoins.ToString(CultureInfo.InvariantCulture);
        }

        if (shownRegions != run.CurrentRegions)
        {
            shownRegions = run.CurrentRegions;
            regionValue.text = $"{shownRegions} / {run.RequiredRegions}";
        }

        long second = run.ElapsedMilliseconds / 1000;
        if (shownSecond != second)
        {
            shownSecond = second;
            timeValue.text = FormatTime(run.ElapsedMilliseconds, false);
        }
    }

    private void BuildHud()
    {
        hud = AddRect("Run HUD", transform, Vector2.up, Vector2.one, new Vector2(0.5f, 1f),
            new Vector2(0f, -24f), new Vector2(-72f, 116f));
        hud.SetAsLastSibling();
        Paint(hud, Panel, false);
        carryValue = AddHudCell("Carry", 0f, Cream);
        coinValue = AddHudCell("Coins", 0.25f, Gold);
        regionValue = AddHudCell("Regions", 0.5f, Cream);
        timeValue = AddHudCell("Time", 0.75f, Cream);
        RectTransform pauseButton = AddRect("Pause", hud, Vector2.zero, Vector2.zero,
            new Vector2(0f, 1f), new Vector2(0f, -14f), new Vector2(148f, 74f));
        AddButton(pauseButton, "Pause", Card, Cream, TogglePause);
        recoveryPanel = AddRect("Wood Recovery", hud, Vector2.zero, Vector2.right,
            new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(0f, 148f));
        Paint(recoveryPanel, Panel, false);
        Label("No resources left to sell", recoveryPanel, new Vector2(0f, 42f), 42f, 30f, Cream, true);
        AddButton("Replant starter trees", recoveryPanel, -29f, Card, Cream, () => run.TryReplantStarterWood());
        recoveryPanel.gameObject.SetActive(false);
        recoveryNotice = Label("Trees replanted in the starting region", hud, new Vector2(0f, -180f),
            50f, 26f, Cream, true);
        recoveryNotice.gameObject.SetActive(false);
    }

    private void FitUpgradePanel(float topReserved)
    {
        Rect safe = Screen.safeArea;
        float scale = canvas.scaleFactor;
        float availableWidth = Mathf.Max(1f, safe.width / scale - 48f);
        float availableHeight = Mathf.Max(1f, safe.height / scale - topReserved - 24f);
        Vector2 size = upgradePanel.rect.size;
        float fit = Mathf.Min(1f, availableWidth / size.x, availableHeight / size.y);
        upgradePanel.localScale = new Vector3(fit, fit, 1f);
        upgradePanel.anchoredPosition = (safe.center - new Vector2(Screen.width, Screen.height) * 0.5f) / scale
            + Vector2.up * ((24f - topReserved) * 0.5f);
    }

    private TMP_Text AddHudCell(string title, float left, Color tint)
    {
        RectTransform cell = AddRect(title, hud, new Vector2(left, 0f),
            new Vector2(left + 0.25f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Label(title, cell, new Vector2(0f, 20f), 36f, 24f, Sage);
        return Label("", cell, new Vector2(0f, -17f), 42f, 34f, tint, true);
    }

    private void BuildResults()
    {
        results = AddRect("Run Results", transform, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Image backdrop = results.gameObject.AddComponent<Image>();
        backdrop.color = new Color32(7, 15, 12, 183);

        RectTransform panel = AddRect("Results Panel", results, new Vector2(0.1f, 0.5f),
            new Vector2(0.9f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 720f));
        Paint(panel, Panel, false);
        Label("Run complete", panel, new Vector2(0f, 288f), 72f, 53f, Cream, true);
        resultSeed = Label("", panel, new Vector2(0f, 220f), 42f, 29f, Sage);
        copySeedButton = AddButton("Copy seed", panel, 155f, Card, Cream, CopySeed);
        copySeedLabel = copySeedButton.GetComponentInChildren<TMP_Text>();
        finishTime = Label("", panel, new Vector2(0f, 54f), 92f, 74f, Gold, true);
        bestTime = Label("", panel, new Vector2(0f, -24f), 48f, 32f, Cream);
        reward = Label("", panel, new Vector2(0f, -78f), 44f, 32f, Gold, true);
        replayButton = AddButton("Replay same seed", panel, -156f, Gold, Panel, RepeatSeed);
        menuButton = AddButton("Main menu", panel, -253f, Card, Cream, ReturnToMenu);
        results.gameObject.SetActive(false);
    }

    private void BuildPauseMenu()
    {
        pauseMenu = AddRect("Pause Menu", transform, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        pauseMenu.gameObject.AddComponent<Image>().color = new Color32(7, 15, 12, 205);
        RectTransform panel = AddRect("Pause Panel", pauseMenu, new Vector2(0.1f, 0.5f),
            new Vector2(0.9f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 590f));
        Paint(panel, Panel, false);
        Label("Paused", panel, new Vector2(0f, 215f), 76f, 52f, Cream, true);
        Label($"Finish with {run.RequiredRegions} regions and {run.RequiredCoins} coins", panel,
            new Vector2(0f, 151f), 56f, 27f, Sage);
        AddButton("Resume", panel, 65f, Gold, Panel, TogglePause);
        AddButton("Save and main menu", panel, -30f, Card, Cream, () => LeavePausedRun(false));
        if (!Application.isMobilePlatform)
            AddButton("Save and quit", panel, -125f, Card, Cream, () => LeavePausedRun(true));
        pauseStatus = Label("", panel, new Vector2(0f, -220f), 60f, 27f, Cream);
        pauseMenu.gameObject.SetActive(false);
    }

    private void TogglePause()
    {
        if (loading || run.IsCompleted)
            return;

        bool pause = !pauseMenu.gameObject.activeSelf;
        if (pause)
        {
            resumeTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            pauseStatus.text = "";
            pauseMenu.SetAsLastSibling();
            EventSystem.current?.SetSelectedGameObject(null);
        }
        else
            Time.timeScale = resumeTimeScale;

        pauseMenu.gameObject.SetActive(pause);
    }

    private void LeavePausedRun(bool quit)
    {
        if (loading)
            return;
        if (run.TryGetComponent(out RunSaveSession session) && !session.TryCheckpoint())
        {
            pauseStatus.text = "Could not save. Try again.";
            return;
        }
        if (quit)
        {
            Application.Quit();
            return;
        }
        Load("MainMenu", false);
    }

    private void ShowRecoveryNotice()
    {
        recoveryNotice.gameObject.SetActive(true);
        recoveryNoticeUntil = Time.unscaledTime + 6f;
    }

    private Button AddButton(string text, Transform parent, float y, Color background, Color foreground, Action action)
    {
        RectTransform rect = AddRect(text, parent, new Vector2(0.08f, 0.5f), new Vector2(0.92f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(0f, 76f));
        return AddButton(rect, text, background, foreground, action);
    }

    private Button AddButton(RectTransform rect, string text, Color background, Color foreground, Action action)
    {
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = Paint(rect, background, true);
        button.onClick.AddListener(() => action());
        Label(text, rect, Vector2.zero, 74f, 35f, foreground, true);
        return button;
    }

    private void ShowResults()
    {
        if (run.TryGetComponent(out RunSaveSession session) && session.IsManaged)
        {
            reward.text = session.RewardSaved ? $"+{PlayerProfile.CompletionReward} Hex Shards" : "Reward not saved";
        }
        resultSeed.text = $"Seed {SeedCode()}";
        finishTime.text = FormatTime(run.ElapsedMilliseconds, true);
        string best = FormatTime(run.BestMilliseconds, true);
        bestTime.text = run.IsNewRecord ? $"New seed record  ·  {best}" : $"Best on this seed  ·  {best}";
        results.SetAsLastSibling();
        results.gameObject.SetActive(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(replayButton.gameObject);
    }

    private void CopySeed()
    {
        GUIUtility.systemCopyBuffer = SeedCode();
        copySeedLabel.text = "Seed copied";
    }

    private string SeedCode()
    {
        string number = run.Seed.ToString(CultureInfo.InvariantCulture);
        return RunSeed.GenerationVersion == RunSeed.LatestGenerationVersion
            ? number : FormattableString.Invariant($"v{RunSeed.GenerationVersion}:{number}");
    }

    private void RepeatSeed() => Load("SampleScene", true);

    private void ReturnToMenu() => Load("MainMenu", false);

    private void Load(string scene, bool sameSeed)
    {
        if (loading)
            return;

        loading = true;
        replayButton.interactable = false;
        menuButton.interactable = false;
        copySeedButton.interactable = false;
        if (sameSeed)
        {
            if (run.TryGetComponent(out RunSaveSession session) && session.IsManaged)
                RunSaveStore.PrepareLaunch(run.Seed, generation: RunSeed.GenerationVersion);
            else
                RunSeed.Begin(run.Seed, RunSeed.GenerationVersion);
        }

        SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
    }

    private static string FormatTime(long milliseconds, bool showMilliseconds)
    {
        long seconds = milliseconds / 1000;
        string time = $"{seconds / 60:00}:{seconds % 60:00}";
        return showMilliseconds ? $"{time}.{milliseconds % 1000:000}" : time;
    }

    private Image Paint(RectTransform rect, Color tint, bool raycast)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = panelSprite;
        image.type = Image.Type.Sliced;
        image.color = tint;
        image.raycastTarget = raycast;
        return image;
    }

    private TMP_Text Label(string text, Transform parent, Vector2 position, float height, float size,
        Color tint, bool bold = false)
    {
        RectTransform rect = AddRect("Label", parent, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(0.5f, 0.5f), position, new Vector2(0f, height));
        TMP_Text label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.color = tint;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform AddRect(string name, Transform parent, Vector2 min, Vector2 max,
        Vector2 pivot, Vector2 position, Vector2 size)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        child.layer = parent.gameObject.layer;
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }
}
