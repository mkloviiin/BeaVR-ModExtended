using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ThemeBuilder
{
    private static readonly Color PanelBackground = Hex(0x111C30, 0.96f);
    private static readonly Color Surface = Hex(0x1E293B);
    private static readonly Color SurfaceHover = Hex(0x2B3A52);
    private static readonly Color SurfacePressed = Hex(0x334766);
    private static readonly Color Accent = Hex(0x3A86FF);
    private static readonly Color AccentHover = Hex(0x5B9BFF);
    private static readonly Color AccentPressed = Hex(0x2A6FD6);
    private static readonly Color TextPrimary = Hex(0xE6EDF7);
    private static readonly Color TextMuted = Hex(0x93A4BD);
    private static readonly Color Disabled = Hex(0x1E293B, 0.5f);

    private const string FontPath = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset";
    private const string LogoPath = "Assets/Icons/beaver.png";

    private static readonly string[] Canvases = { "MainMenu", "IPChangeCanvas", "SettingsCanvas", "MenuButtonCanvas" };
    private static readonly string[] PrimaryButtons = { "StartButton", "Resume", "SaveAndReturn" };
    private static readonly string[] MutedTexts = { "IP Text (TMP)", "Profile Text", "Hint", "Subtitle", "Status Text", "Profile Count" };

    [MenuItem("BeaVR/Apply Theme")]
    public static void ApplyFromMenu()
    {
        Undo.SetCurrentGroupName("Apply BeaVR Theme");
        int group = Undo.GetCurrentGroup();
        Apply();
        Undo.CollapseUndoOperations(group);
    }

    public static void Apply()
    {
        Scene scene = SceneManager.GetActiveScene();
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) Debug.LogWarning($"ThemeBuilder: font not found at {FontPath}, keeping current fonts");

        Sprite rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        foreach (string canvasName in Canvases)
        {
            GameObject canvas = FindRoot(scene, canvasName);
            if (canvas == null) continue;

            StylePanel(canvas.transform.Find("Panel"), rounded);
            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
                StyleButton(button, rounded, font, Contains(PrimaryButtons, button.name));
            foreach (Slider slider in canvas.GetComponentsInChildren<Slider>(true))
                StyleSlider(slider, rounded, knob);
            foreach (TMP_InputField field in canvas.GetComponentsInChildren<TMP_InputField>(true))
                StyleInputField(field, rounded);
            foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
                if (text.GetComponentInParent<Button>(true) == null && text.GetComponentInParent<TMP_InputField>(true) == null)
                    StyleText(text, font, Contains(MutedTexts, text.name) || text.name.StartsWith("Description") ? TextMuted : TextPrimary);
        }

        GameObject mainMenu = FindRoot(scene, "MainMenu");
        if (mainMenu != null) LayoutMainMenu(mainMenu.transform, font);

        GameObject settings = FindRoot(scene, "SettingsCanvas");
        if (settings != null)
        {
            Accentuate(settings.transform.Find("Title"));
            Accentuate(settings.transform.Find("Input Page/Calibration Prompt"));
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("ThemeBuilder: theme applied. Save the scene to keep it.");
    }

    private static void LayoutMainMenu(Transform menu, TMP_FontAsset font)
    {
        TMP_Text template = menu.Find("IP Text (TMP)")?.GetComponent<TMP_Text>();
        if (template == null) return;

        RawImage logo = GetOrCreate<RawImage>(menu, "Logo");
        logo.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(LogoPath);
        logo.raycastTarget = false;
        Place(logo.transform, new Vector2(-80, 62), new Vector2(22, 22));

        TMP_Text title = GetOrCreateText(menu, "Title", template, font);
        title.text = "BeaVR-ModExtended";
        title.fontSize = 11;
        title.color = TextPrimary;
        title.alignment = TextAlignmentOptions.Left;
        Place(title.transform, new Vector2(10, 66), new Vector2(150, 14));

        TMP_Text subtitle = GetOrCreateText(menu, "Subtitle", template, font);
        subtitle.text = "VR robot teleoperation";
        subtitle.fontSize = 5.5f;
        subtitle.color = TextMuted;
        subtitle.alignment = TextAlignmentOptions.Left;
        Place(subtitle.transform, new Vector2(10, 56), new Vector2(150, 8));

        Image divider = GetOrCreate<Image>(menu, "Divider");
        divider.sprite = null;
        divider.color = new Color(Accent.r, Accent.g, Accent.b, 0.6f);
        divider.raycastTarget = false;
        Place(divider.transform, new Vector2(0, 46), new Vector2(184, 0.6f));

        PlaceButton(menu, "StartButton", new Vector2(0, 28), new Vector2(160, 22), 9);
        PlaceButton(menu, "IPButton", new Vector2(-41, 2), new Vector2(78, 16), 7, "Change IP");
        PlaceButton(menu, "SettingsButton", new Vector2(41, 2), new Vector2(78, 16), 7, "Settings");

        Transform scale = menu.Find("HandMultiplierSetting");
        if (scale != null) LayoutScaleRow(scale);

        Transform ip = menu.Find("IP Text (TMP)");
        if (ip != null)
        {
            Place(ip, new Vector2(0, -38), new Vector2(180, 8));
            Undo.RecordObject(template, "Style IP text");
            template.fontSize = 6;
            template.alignment = TextAlignmentOptions.Center;
        }

        Transform portDisplay = menu.Find("Port Display");
        if (portDisplay != null)
        {
            Place(portDisplay, new Vector2(0, -48), new Vector2(180, 8));
            foreach (LayoutGroup layout in portDisplay.GetComponents<LayoutGroup>())
            {
                Undo.RecordObject(layout, "Disable layout");
                layout.enabled = false;
            }
            Transform profile = portDisplay.Find("Profile Text");
            TMP_Text profileText = profile != null ? profile.GetComponent<TMP_Text>() : null;
            if (profileText != null)
            {
                Stretch(profile);
                Undo.RecordObject(profileText, "Style profile text");
                profileText.fontSize = 6;
                profileText.alignment = TextAlignmentOptions.Center;
            }
        }
    }

    private static void PlaceButton(Transform menu, string name, Vector2 position, Vector2 size, float fontSize, string text = null)
    {
        Transform button = menu.Find(name);
        if (button == null) return;
        Place(button, position, size);
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            Undo.RecordObject(label, "Button label size");
            label.enableAutoSizing = false;
            label.fontSize = fontSize;
            if (text != null) label.text = text;
        }
    }

    private static void LayoutScaleRow(Transform row)
    {
        Place(row, new Vector2(0, -16), new Vector2(160, 10));
        foreach (LayoutGroup layout in row.GetComponents<LayoutGroup>())
        {
            Undo.RecordObject(layout, "Disable layout");
            layout.enabled = false;
        }

        CurrentHandMultiplier display = row.GetComponent<CurrentHandMultiplier>();
        if (display != null)
        {
            var serialized = new SerializedObject(display);
            SerializedProperty labelProperty = serialized.FindProperty("label");
            if (labelProperty != null)
            {
                labelProperty.stringValue = "Scale:";
                serialized.ApplyModifiedProperties();
            }
        }

        Transform labelTransform = row.Find("Text (TMP)");
        TMP_Text label = labelTransform != null ? labelTransform.GetComponent<TMP_Text>() : null;
        if (label != null)
        {
            Place(labelTransform, new Vector2(-64, 0), new Vector2(48, 10));
            Undo.RecordObject(label, "Scale label");
            label.text = $"Scale: {MotionScale.Format(MotionScale.Default)}";
            label.fontSize = 7;
            label.alignment = TextAlignmentOptions.Right;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        Transform slider = row.Find("Slider");
        if (slider != null) Place(slider, new Vector2(26, 0), new Vector2(96, 8));
    }

    private static void StylePanel(Transform panel, Sprite rounded)
    {
        Image image = panel != null ? panel.GetComponent<Image>() : null;
        if (image == null) return;
        Undo.RecordObject(image, "Style panel");
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1.5f;
        image.color = PanelBackground;
    }

    private static void StyleButton(Button button, Sprite rounded, TMP_FontAsset font, bool primary)
    {
        if (button.image != null)
        {
            Undo.RecordObject(button.image, "Style button");
            button.image.sprite = rounded;
            button.image.type = Image.Type.Sliced;
            button.image.pixelsPerUnitMultiplier = 2.5f;
            button.image.color = Color.white;
        }

        Undo.RecordObject(button, "Style button colors");
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = primary ? Accent : Surface;
        colors.highlightedColor = primary ? AccentHover : SurfaceHover;
        colors.pressedColor = primary ? AccentPressed : SurfacePressed;
        colors.selectedColor = colors.normalColor;
        colors.disabledColor = Disabled;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
            StyleText(label, font, Color.white);
    }

    private static void StyleSlider(Slider slider, Sprite rounded, Sprite knob)
    {
        Image background = slider.transform.Find("Background")?.GetComponent<Image>();
        if (background != null)
        {
            Undo.RecordObject(background, "Style slider");
            background.sprite = rounded;
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier = 4f;
            background.color = Surface;
        }

        Image fill = slider.fillRect != null ? slider.fillRect.GetComponent<Image>() : null;
        if (fill != null)
        {
            Undo.RecordObject(fill, "Style slider fill");
            fill.sprite = rounded;
            fill.type = Image.Type.Sliced;
            fill.pixelsPerUnitMultiplier = 4f;
            fill.color = Accent;
        }

        Image handle = slider.handleRect != null ? slider.handleRect.GetComponent<Image>() : null;
        if (handle != null)
        {
            Undo.RecordObject(handle, "Style slider handle");
            handle.sprite = knob;
            handle.type = Image.Type.Simple;
            handle.color = Color.white;
        }

        Undo.RecordObject(slider, "Style slider colors");
        ColorBlock colors = slider.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 0.9f, 1f);
        colors.pressedColor = new Color(0.7f, 0.8f, 1f);
        colors.selectedColor = Color.white;
        slider.colors = colors;
    }

    private static void StyleInputField(TMP_InputField field, Sprite rounded)
    {
        Image image = field.GetComponent<Image>();
        if (image != null)
        {
            Undo.RecordObject(image, "Style input field");
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2.5f;
            image.color = Surface;
        }
        if (field.textComponent != null)
        {
            Undo.RecordObject(field.textComponent, "Style input text");
            field.textComponent.color = TextPrimary;
        }
        if (field.placeholder is TMP_Text placeholder)
        {
            Undo.RecordObject(placeholder, "Style placeholder");
            placeholder.color = TextMuted;
        }
    }

    private static void StyleText(TMP_Text text, TMP_FontAsset font, Color color)
    {
        Undo.RecordObject(text, "Style text");
        if (font != null)
        {
            text.font = font;
            text.fontSharedMaterial = font.material;
        }
        text.fontStyle = FontStyles.Normal;
        text.color = color;
    }

    private static void Accentuate(Transform title)
    {
        TMP_Text text = title != null ? title.GetComponent<TMP_Text>() : null;
        if (text == null) return;
        Undo.RecordObject(text, "Accent title");
        text.color = Accent;
    }

    private static T GetOrCreate<T>(Transform parent, string name) where T : Component
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            T component = existing.GetComponent<T>();
            if (component != null) return component;
        }

        var go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        go.layer = parent.gameObject.layer;
        return go.AddComponent<T>();
    }

    private static TMP_Text GetOrCreateText(Transform parent, string name, TMP_Text template, TMP_FontAsset font)
    {
        Transform existing = parent.Find(name);
        if (existing != null && existing.GetComponent<TMP_Text>() != null)
        {
            TMP_Text text = existing.GetComponent<TMP_Text>();
            Undo.RecordObject(text, "Update " + name);
            return text;
        }

        TextMeshProUGUI created = GetOrCreate<TextMeshProUGUI>(parent, name);
        created.font = font != null ? font : template.font;
        created.fontSharedMaterial = created.font.material;
        created.raycastTarget = false;
        created.textWrappingMode = TextWrappingModes.NoWrap;
        return created;
    }

    private static void Place(Transform transform, Vector2 position, Vector2 size, bool keepSize = false)
    {
        var rect = (RectTransform)transform;
        Undo.RecordObject(rect, "Place " + transform.name);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        if (!keepSize) rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        Vector3 local = rect.localPosition;
        rect.localPosition = new Vector3(local.x, local.y, 0f);
    }

    private static void Stretch(Transform transform)
    {
        var rect = (RectTransform)transform;
        Undo.RecordObject(rect, "Stretch " + transform.name);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
    }

    private static bool Contains(string[] names, string name)
    {
        foreach (string n in names)
            if (n == name) return true;
        return false;
    }

    private static Color Hex(int rgb, float alpha = 1f)
    {
        return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == name) return go;
        return null;
    }
}
