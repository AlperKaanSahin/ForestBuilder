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
    private bool confirmReplacement;

    private void Awake()
    {
        TMP_Text template = newGameButton.GetComponentInChildren<TMP_Text>();
        seedLabel = CreateLabel(template.font, "Run Seed Label", 0.365f, 40f);
        seedLabel.text = "Run seed";

        RectTransform field = CreateRect("Run Seed Input", 0.325f, 512f, 78f);
        Image background = field.gameObject.AddComponent<Image>();
        background.color = new Color32(25, 49, 40, 255);
        seedInput = field.gameObject.AddComponent<TMP_InputField>();
        seedInput.targetGraphic = background;

        RectTransform viewport = new GameObject("Text Viewport", typeof(RectTransform))
            .GetComponent<RectTransform>();
        viewport.gameObject.layer = field.gameObject.layer;
        viewport.SetParent(field, false);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(16f, 0f);
        viewport.offsetMax = new Vector2(-16f, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();

        TMP_Text value = CreateLabel(template.font, "Seed Value", 0.325f, 78f);
        RectTransform valueRect = value.rectTransform;
        valueRect.SetParent(viewport, false);
        valueRect.anchorMin = Vector2.zero;
        valueRect.anchorMax = Vector2.one;
        valueRect.offsetMin = Vector2.zero;
        valueRect.offsetMax = Vector2.zero;
        seedInput.textViewport = viewport;
        seedInput.textComponent = value;
        seedInput.contentType = TMP_InputField.ContentType.Standard;
        seedInput.characterLimit = 14;
        seedInput.text = CreateSeed().ToString(CultureInfo.InvariantCulture);
        seedInput.onValueChanged.AddListener(_ =>
        {
            confirmReplacement = false;
            seedLabel.text = "Run seed";
        });

        savedRun = RunSaveStore.Load();
        if (savedRun != null)
        {
            continueButton = Instantiate(newGameButton, transform);
            continueButton.name = "Continue Button";
            var rect = (RectTransform)continueButton.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.14f);
            continueButton.GetComponentInChildren<TMP_Text>().text = "Continue";
            continueButton.onClick = new Button.ButtonClickedEvent();
            continueButton.onClick.AddListener(() => Launch(savedRun.seed, savedRun));
        }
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

    private TMP_Text CreateLabel(TMP_FontAsset font, string objectName, float anchorY, float height)
    {
        TMP_Text label = CreateRect(objectName, anchorY, 512f, height).gameObject
            .AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = 33f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(250, 241, 217, 255);
        label.raycastTarget = false;
        return label;
    }

    private RectTransform CreateRect(string objectName, float anchorY, float width, float height)
    {
        GameObject element = new GameObject(objectName, typeof(RectTransform));
        element.layer = gameObject.layer;
        RectTransform rect = element.GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, anchorY);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }
}
