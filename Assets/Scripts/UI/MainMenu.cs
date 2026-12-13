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
    private bool confirmReplacement;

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
            Skin(continueButton, 162, 790, 207, MainMenuBackdrop.Slice(75, 1117, 790, 207));

            // Use a blank gold strip in place of the example statistics in the artwork.
            var strip = Picture(continueButton.transform, "Progress", 95, -38, 480, 48,
                MainMenuBackdrop.Slice(325, 1237, 14, 48));
            var stats = Label(strip.transform, "Saved progress", 0, 0, 490, 46, 35);
            stats.color = new Color32(13, 54, 32, 255);
            long seconds = (long)savedRun.elapsedSeconds;
            stats.text = $"{savedRun.expansions.Count + 1} / 10 regions    •    {seconds / 60:00}:{seconds % 60:00}";
        }

        newGameButton.transform.SetParent(controls, false);
        Skin(newGameButton, savedRun == null ? 93 : -35, 746, 146,
            MainMenuBackdrop.Slice(97, 1350, 746, 146));
        float y = savedRun == null ? -92 : -194;
        var row = Picture(controls, "Seed row", 0, y, 674, 86, MainMenuBackdrop.Slice(134, 1529, 674, 86));
        // Keep the frame, label and die from the atlas, replacing the value with editable text.
        var field = Place(row.transform, "Run Seed Input", 97, 0, 298, 68);
        var background = field.gameObject.AddComponent<Image>();
        background.color = new Color32(14, 64, 45, 255);
        var viewport = Place(field, "Text Viewport", 0, 0, 294, 66);
        viewport.gameObject.AddComponent<RectMask2D>();
        var value = Label(viewport, "Seed Value", 0, 0, 294, 66, 32);
        value.richText = false;
        value.enableAutoSizing = true;
        value.fontSizeMin = 20;
        value.fontSizeMax = 32;
        var placeholder = Label(viewport, "Random", 0, 0, 294, 66, 34);
        placeholder.text = "Random";
        seedInput = field.gameObject.AddComponent<TMP_InputField>();
        seedInput.targetGraphic = background;
        seedInput.textViewport = viewport;
        seedInput.textComponent = value;
        seedInput.placeholder = placeholder;
        seedInput.contentType = TMP_InputField.ContentType.Standard;
        seedInput.characterLimit = 14;
        seedInput.selectionColor = new Color32(255, 198, 50, 120);
        seedInput.customCaretColor = true;
        seedInput.caretColor = Color.white;
        seedLabel = Label(controls, "Seed message", 0, y + 64, 850, 40, 31);
        seedLabel.color = new Color32(255, 214, 105, 255);
        seedInput.onValueChanged.AddListener(_ =>
        {
            confirmReplacement = false;
            seedLabel.text = "";
        });
        var focus = Place(row.transform, "Edit seed", -185, 0, 270, 98);
        var focusHit = focus.gameObject.AddComponent<Image>();
        focusHit.color = Color.clear;
        var edit = focus.gameObject.AddComponent<Button>();
        edit.targetGraphic = focusHit;
        edit.onClick.AddListener(seedInput.ActivateInputField);

        var dice = Place(row.transform, "Randomize seed", 289, 0, 95, 104);
        var hit = dice.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        var roll = dice.gameObject.AddComponent<Button>();
        roll.targetGraphic = hit;
        roll.onClick.AddListener(() => seedInput.text = CreateSeed().ToString(CultureInfo.InvariantCulture));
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
        var image = Picture(rect, "Artwork", 0, 0, w, h, uv);
        image.raycastTarget = true;
        button.targetGraphic = image;
    }

    private RawImage Picture(Transform parent, string title, float x, float y, float w, float h, Rect uv)
    {
        var image = Place(parent, title, x, y, w, h).gameObject.AddComponent<RawImage>();
        image.texture = backdrop.mainTexture;
        image.uvRect = uv;
        image.raycastTarget = false;
        return image;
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
        if (!newGameButton.interactable)
            return;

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
        int seed;
        if (text.Length == 0)
            seed = CreateSeed();
        else if (!int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out seed))
        {
            seedLabel.text = "Enter a valid 32-bit seed";
            return;
        }

        if (savedRun != null && !confirmReplacement)
        {
            confirmReplacement = true;
            seedLabel.text = "Tap again to replace save";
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
