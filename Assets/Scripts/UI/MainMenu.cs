using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenu : MonoBehaviour
{
    [SerializeField] private Button newGameButton;

    private TMP_InputField seedInput;
    private TMP_Text seedLabel;
    private Button continueButton;
    private RunSaveData savedRun;
    public PlayerProfile Profile { get; private set; }
    [SerializeField] private RegionGenerationSettings settings;
    private RectTransform dialog;
    private static readonly Color Pine = new Color32(9, 61, 39, 255);
    private static readonly Color Mint = new Color32(39, 113, 69, 255);
    private static readonly Color Gold = new Color32(255, 204, 62, 255);

    [SerializeField] private MainMenuBackdrop backdrop;
    private RectTransform controls;
    private TMP_FontAsset font;

    private void Awake()
    {
        var template = newGameButton.GetComponentInChildren<TMP_Text>();
        font = template.font;
        template.gameObject.SetActive(false);
        Profile = PlayerProfile.LoadOrCreate(RunSaveStore.ProfileDirectory);
        savedRun = RunSaveStore.Load();
        controls = Place(transform, "Run controls", 0, 0, 941, 550);
        Layout();
        if (savedRun != null)
        {
            continueButton = Instantiate(newGameButton, controls);
            continueButton.name = "Continue Button";
            continueButton.onClick = new Button.ButtonClickedEvent();
            continueButton.onClick.AddListener(() => Launch(savedRun.seed, savedRun));
            Skin(continueButton, 166, 790, 207, MainMenuBackdrop.Slice(75, 1117, 790, 207));

            var stats = Label(continueButton.transform, "Saved progress", 95, -38, 490, 46, 35);
            stats.color = new Color32(7, 74, 24, 255);
            long seconds = (long)savedRun.elapsedSeconds;
            stats.text = $"{savedRun.expansions.Count + 1} / 10 regions    •    {seconds / 60:00}:{seconds % 60:00}";
        }

        newGameButton.transform.SetParent(controls, false);
        Skin(newGameButton, savedRun == null ? 75 : -12, 746, 146, MainMenuBackdrop.Slice(97, 1350, 746, 146));
        if (savedRun != null)
            Label(controls, "Save notice", 0, -101, 780, 38, 26).text = "Starting a new run replaces your save";
        float y = savedRun == null ? -84 : -188;
        ActionButton(controls, "Enter Seed", -192, y, 350, 106, Mint, OpenSeed);
        ActionButton(controls, "Biome Collection", 178, y, 390, 106, Mint, OpenCollection);
    }

    private Button ActionButton(Transform parent, string title, float x, float y, float w, float h,
        Color color, UnityEngine.Events.UnityAction action)
    {
        var rect = Place(parent, title, x, y, w, h);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        var caption = Label(rect, "Caption", 0, 0, w - 24, h, 34);
        caption.text = title;
        caption.enableAutoSizing = true;
        caption.fontSizeMin = 20;
        caption.fontSizeMax = 34;
        if (color == Gold) caption.color = Pine;
        return button;
    }

    private void CloseDialog()
    {
        if (!dialog) return;
        dialog.gameObject.SetActive(false);
        Destroy(dialog.gameObject);
        dialog = null;
        controls.gameObject.SetActive(true);
    }

    private void OpenDialog(string title, float height)
    {
        CloseDialog();
        controls.gameObject.SetActive(false);
        var shade = Place(transform, "Overlay", 0, 0, 0, 0);
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.gameObject.AddComponent<Image>().color = new Color32(3, 22, 14, 200);
        dialog = shade;
        var panel = Place(shade, title, 0, 0, 866, height);
        panel.gameObject.AddComponent<Image>().color = Pine;
        Layout();
        Label(panel, "Title", 0, height / 2 - 79, 800, 84, 54).text = title;
    }

    private void OpenSeed()
    {
        OpenDialog("Enter Seed", 650);
        var panel = dialog.GetChild(0);
        var field = Place(panel, "Seed input", 0, 84, 728, 120);
        var background = field.gameObject.AddComponent<Image>();
        background.color = Mint;
        var viewport = Place(field, "Viewport", 0, 0, 684, 104);
        viewport.gameObject.AddComponent<RectMask2D>();
        var value = Label(viewport, "Value", 0, 0, 680, 104, 46);
        value.richText = false;
        var placeholder = Label(viewport, "Hint", 0, 0, 680, 104, 39);
        placeholder.text = "Type or paste a seed";
        seedInput = field.gameObject.AddComponent<TMP_InputField>();
        seedInput.targetGraphic = background;
        seedInput.textViewport = viewport;
        seedInput.textComponent = value;
        seedInput.placeholder = placeholder;
        seedInput.characterLimit = 24;
        seedInput.caretColor = Color.white;
        seedInput.customCaretColor = true;
        seedLabel = Label(panel, "Message", 0, -26, 800, 70, 30);
        seedLabel.color = Gold;
        seedInput.onValueChanged.AddListener(_ => seedLabel.text = "");
        if (savedRun != null)
            Label(panel, "Notice", 0, -100, 780, 50, 28).text = "Starting a new run replaces your save";
        ActionButton(panel, "Back", -188, -211, 342, 113, Mint, CloseDialog);
        ActionButton(panel, "Start Run", 188, -211, 342, 113, Gold, StartSeed);
        seedInput.Select();
        seedInput.ActivateInputField();
    }

    private void OpenCollection()
    {
        OpenDialog("Biome Collection", 1540);
        var panel = dialog.GetChild(0);
        var biomes = settings.Biomes;
        int count = 0;
        foreach (var biome in biomes)
            if (Profile.IsUnlocked(biome)) count++;
        var status = Label(panel, "Balance", 0, 595, 830, 64, 35);
        status.color = Gold;
        status.text = $"{Profile.HexShards} Hex Shards     •     {count} / {biomes.Count} unlocked";
        var message = Label(panel, "Selection", 0, -506, 812, 77, 32);
        message.text = count == biomes.Count ? "All biomes unlocked" : $"Select a biome to unlock for {Profile.UnlockCost} shards";
        BiomeDefinition selected = null;
        var buy = ActionButton(panel, "Unlock", 190, -640, 350, 112, Gold, () =>
        {
            if (Profile.TryUnlock(RunSaveStore.ProfileDirectory, selected))
                OpenCollection();
            else
                message.text = "Could not unlock biome";
        });
        buy.interactable = false;
        ActionButton(panel, "Back", -190, -640, 350, 112, Mint, CloseDialog);
        for (int i = 0; i < biomes.Count; i++)
        {
            var biome = biomes[i];
            bool owned = Profile.IsUnlocked(biome);
            var card = ActionButton(panel, biome.DisplayName, i % 2 == 0 ? -206 : 206,
                488 - 99 * (i / 2), 390, 88, owned ? Mint : new Color32(25, 78, 54, 255), () =>
                {
                    selected = biome;
                    int missing = Profile.UnlockCost - Profile.HexShards;
                    buy.interactable = missing <= 0;
                    message.text = missing > 0 ? $"{biome.DisplayName}  •  Need {missing} more shards" :
                        $"Unlock {biome.DisplayName} for {Profile.UnlockCost} shards?";
                });
            card.enabled = !owned;
            var caption = card.GetComponentInChildren<TMP_Text>();
            caption.rectTransform.anchoredPosition = new Vector2(0, 14);
            caption.rectTransform.sizeDelta = new Vector2(350, 46);
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            Place(card.transform, "Biome color", -186, 0, 12, 80).gameObject.AddComponent<Image>().color = biome.MinimapColor;
            var state = Label(card.transform, "State", 0, -23, 350, 32, 23);
            state.color = owned ? Color.white : Gold;
            state.text = owned ? "Unlocked" : $"{Profile.UnlockCost} shards";
        }
    }

    private void OnRectTransformDimensionsChange()
    {
        if (controls != null)
            Layout();
    }

    private void Layout()
    {
        Rect canvas = ((RectTransform)transform).rect;
        Rect safe = Screen.safeArea;
        float bottom = canvas.height * safe.yMin / Screen.height;
        float height = canvas.height * safe.height / Screen.height;
        float scale = Mathf.Min(canvas.width / 941f, height / 1672f);
        if (dialog)
        {
            var panel = (RectTransform)dialog.GetChild(0);
            panel.localScale = Vector3.one * scale;
            panel.anchoredPosition = new Vector2(0, bottom + (height - canvas.height) * .5f);
        }
        controls.localScale = Vector3.one * scale;
        controls.anchoredPosition = new Vector2(0, -canvas.height * .5f + bottom + height * .165f);
    }

    private void Skin(Button button, float y, float w, float h, Rect uv)
    {
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(0, y);
        button.image.enabled = false;
        var art = Place(rect, "Artwork", 0, 0, w, h);
        RawImage image = button == continueButton
            ? art.gameObject.AddComponent<ContinueArtwork>()
            : art.gameObject.AddComponent<RawImage>();
        image.texture = backdrop.mainTexture;
        image.uvRect = uv;
        button.targetGraphic = image;
    }

    private TMP_Text Label(Transform parent, string title, float x, float y, float w, float h, float size)
    {
        var label = Place(parent, title, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = size;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(250, 241, 217, 255);
        label.raycastTarget = false;
        label.text = "";
        return label;
    }

    private RectTransform Place(Transform parent, string title, float x, float y, float width, float height)
    {
        var element = new GameObject(title, typeof(RectTransform));
        element.layer = gameObject.layer;
        var rect = (RectTransform)element.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }
    public void StartNewGame()
    {
        Launch(CreateSeed());
    }

    private void StartSeed()
    {
        string text = seedInput.text.Trim();
        int generation = RunSeed.LatestGenerationVersion;
        int separator = text.IndexOf(':');
        if (separator > 1 && text[0] == 'v' &&
            int.TryParse(text.Substring(1, separator - 1), NumberStyles.None, CultureInfo.InvariantCulture, out int version) &&
            version >= 1 && version <= RunSeed.LatestGenerationVersion)
        {
            generation = version;
            text = text.Substring(separator + 1);
        }
        if (!int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int seed))
        {
            seedLabel.text = "Enter a valid 32-bit seed";
            return;
        }

        Launch(seed, generation: generation);
    }

    private void Launch(int seed, RunSaveData snapshot = null, int generation = RunSeed.LatestGenerationVersion)
    {
        if (!newGameButton.interactable)
            return;

        RunSaveStore.PrepareLaunch(seed, snapshot, generation);
        newGameButton.interactable = false;
        if (continueButton != null)
            continueButton.interactable = false;
        SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Single);
    }

    private static int CreateSeed() => BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0);
}
