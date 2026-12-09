using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MenuBuilder
{
    private const string SettingsCanvasName = "SettingsCanvas";
    private const string SettingsButtonName = "SettingsButton";
    private const string PauseCanvasName = "PauseCanvas";

    [MenuItem("BeaVR/Build Menus")]
    public static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject mainMenu = FindRoot(scene, "MainMenu");
        GameObject ipCanvas = FindRoot(scene, "IPChangeCanvas");
        if (mainMenu == null || ipCanvas == null)
        {
            EditorUtility.DisplayDialog("BeaVR", "Open MainScene first (MainMenu or IPChangeCanvas not found).", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Build BeaVR Menus");
        int undoGroup = Undo.GetCurrentGroup();

        TMP_Text textTemplate = mainMenu.transform.Find("IP Text (TMP)").GetComponent<TMP_Text>();

        GameObject settings = BuildSettings(scene, mainMenu, ipCanvas, textTemplate);
        RemovePause(scene);
        UseRightHandInputModule(scene);
        ThemeBuilder.Apply();

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = settings;
        Debug.Log("MenuBuilder: settings panel created. Save the scene to keep it.");
    }

    private static GameObject CloneMenuCanvas(Scene scene, GameObject ipCanvas, string name)
    {
        GameObject previous = FindRoot(scene, name);
        if (previous != null) Undo.DestroyObjectImmediate(previous);

        GameObject canvas = Object.Instantiate(ipCanvas, ipCanvas.transform.parent);
        canvas.name = name;
        canvas.SetActive(false);
        Undo.RegisterCreatedObjectUndo(canvas, "Create " + name);

        foreach (string child in new[] { "IP Input Field (TMP)", "SaveAndReturn", "ToastPanel" })
        {
            Transform t = canvas.transform.Find(child);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }
        return canvas;
    }

    private const float LabelX = -65f;
    private const float LabelWidth = 110f;
    private const float ControlX = 60f;
    private const float ControlWidth = 120f;
    private const float RayLength = 40f;
    private const float DefaultRayLength = 5f;
    private const float SettingsScale = 0.65f;
    private const string HandRayPrefab = "Template_HandRayInteractor.prefab";
    private static readonly Vector2 SettingsSize = new Vector2(260, 230);
    private static readonly float[] Rows = { 54f, 28f, 2f, -24f, -50f };

    private static GameObject BuildSettings(Scene scene, GameObject mainMenu, GameObject ipCanvas, TMP_Text textTemplate)
    {
        Transform previousButton = mainMenu.transform.Find(SettingsButtonName);
        if (previousButton != null) Undo.DestroyObjectImmediate(previousButton.gameObject);

        TMP_InputField fieldTemplate = ipCanvas.transform.Find("IP Input Field (TMP)").GetComponent<TMP_InputField>();
        Slider sliderTemplate = mainMenu.transform.Find("HandMultiplierSetting/Slider").GetComponent<Slider>();

        GameObject settings = CloneMenuCanvas(scene, ipCanvas, SettingsCanvasName);
        ((RectTransform)settings.transform).sizeDelta = SettingsSize;
        settings.transform.localScale = ipCanvas.transform.localScale * SettingsScale;
        SettingsPanel panel = settings.AddComponent<SettingsPanel>();
        Transform root = settings.transform;

        Button buttonTemplate = root.Find("Return").GetComponent<Button>();
        var ui = new Ui(textTemplate, buttonTemplate, fieldTemplate, sliderTemplate);

        ui.Text(root, "Title", "Settings", new Vector2(-65, 100), new Vector2(110, 14), 10, TextAlignmentOptions.Left);
        panel.statusText = ui.Text(root, "Status Text", "", new Vector2(-25, -100), new Vector2(190, 10), 5, TextAlignmentOptions.Left);

        panel.tabs = ui.Segmented(root, "Tabs", new[] { "Robot", "Input", "Video", "Network" }, new Vector2(0, 80), 240, 14);

        Transform robot = ui.Page(root, "Robot Page");
        Transform input = ui.Page(root, "Input Page");
        Transform video = ui.Page(root, "Video Page");
        Transform network = ui.Page(root, "Network Page");
        panel.pages = new[] { robot.gameObject, input.gameObject, video.gameObject, network.gameObject };

        panel.profileCount = ui.Row(robot, "Profile", "1 of 1. Each robot keeps its settings.", Rows[0]);
        var icon = new Vector2(12, 12);
        ui.IconButton(robot, "Previous Profile", IconFactory.ChevronLeft(), new Vector2(ControlX - 54, Rows[0]), icon, panel.PreviousProfile);
        panel.profileName = ui.Field(robot, "Profile Name", RobotProfiles.DefaultName, new Vector2(ControlX - 22, Rows[0]), new Vector2(48, 12), TMP_InputField.ContentType.Standard, 24, TextAlignmentOptions.Midline);
        ui.IconButton(robot, "Next Profile", IconFactory.ChevronRight(), new Vector2(ControlX + 10, Rows[0]), icon, panel.NextProfile);
        ui.IconButton(robot, "New Profile", IconFactory.Plus(), new Vector2(ControlX + 26, Rows[0]), icon, panel.NewProfile);
        ui.IconButton(robot, "Duplicate Profile", IconFactory.Copy(), new Vector2(ControlX + 40, Rows[0]), icon, panel.DuplicateProfile);
        ui.IconButton(robot, "Delete Profile", IconFactory.Trash(), new Vector2(ControlX + 54, Rows[0]), icon, panel.DeleteProfile);

        ui.Row(robot, "Arms", "Hands that must stay tracked.", Rows[1]);
        panel.arms = ui.Segmented(robot, "Arms", new[] { "Left", "Right", "Both" }, new Vector2(ControlX, Rows[1]), ControlWidth, 12);
        ui.Row(robot, "End effector", "Hand also sends finger keypoints.", Rows[2]);
        panel.effector = ui.Segmented(robot, "Effector", new[] { "Gripper", "Hand" }, new Vector2(ControlX, Rows[2]), ControlWidth, 12);
        ui.Row(robot, "Motion scale", "Robot travel per hand travel.", Rows[3]);
        Slider scale = ui.Slider(robot, "Motion Scale", new Vector2(ControlX - 14, Rows[3]), new Vector2(90, 8), true);
        TMP_Text scaleValue = ui.Text(robot, "Motion Scale Value", MotionScale.Format(MotionScale.Default), new Vector2(ControlX + 48, Rows[3]), new Vector2(24, 10), 6, TextAlignmentOptions.Right);
        CurrentHandMultiplier scaleDisplay = scale.gameObject.AddComponent<CurrentHandMultiplier>();
        SetSerialized(scaleDisplay, "valueText", scaleValue);
        SetSerialized(scaleDisplay, "label", "");

        ui.Row(input, "Input mode", "Auto uses what you hold at start.", Rows[0]);
        panel.inputMode = ui.Segmented(input, "Input Mode", new[] { "Auto", "Controllers", "Hands" }, new Vector2(ControlX, Rows[0]), ControlWidth, 12);
        ui.Row(input, "Hand closure", "Put the controllers down first.", Rows[1]);
        panel.calibrateButton = ui.Button(input, "Calibrate", "Calibrate", new Vector2(ControlX - 32, Rows[1]), new Vector2(56, 12), panel.StartCalibration);
        panel.calibrationValue = ui.Text(input, "Calibration Value", "30\u00b0 to 200\u00b0", new Vector2(ControlX + 32, Rows[1]), new Vector2(60, 10), 5.5f, TextAlignmentOptions.Center);
        ui.Row(input, "Wrist rotation", "Rolls the hand pose sent to the robot.", Rows[2]);
        panel.wristRotation = ui.Segmented(input, "Wrist Rotation", new[] { "0\u00b0", "90\u00b0", "180\u00b0", "270\u00b0" }, new Vector2(ControlX, Rows[2]), ControlWidth, 12);
        panel.calibrationPrompt = ui.Text(input, "Calibration Prompt", "", new Vector2(0, -34), new Vector2(240, 14), 8, TextAlignmentOptions.Center);

        const float videoStep = 22f;
        float videoTop = 56f;
        ui.Row(video, "Display", "Auto uses stereo with two cameras.", videoTop);
        panel.videoMode = ui.Segmented(video, "Video Mode", new[] { "Auto", "Mono", "Stereo" }, new Vector2(ControlX, videoTop), ControlWidth, 12);
        ui.Row(video, "Stereo depth", "Shifts the images to adjust depth.", videoTop - videoStep);
        panel.convergence = ui.Slider(video, "Convergence", new Vector2(ControlX - 14, videoTop - videoStep), new Vector2(90, 8), false);
        panel.convergenceValue = ui.Text(video, "Convergence Value", "0.00", new Vector2(ControlX + 48, videoTop - videoStep), new Vector2(24, 10), 6, TextAlignmentOptions.Right);
        ui.Row(video, "Panel size", "Size of the video panel.", videoTop - videoStep * 2);
        panel.panelSize = ui.Slider(video, "Panel Size", new Vector2(ControlX - 14, videoTop - videoStep * 2), new Vector2(90, 8), false);
        panel.panelSizeValue = ui.Text(video, "Panel Size Value", "1.0x", new Vector2(ControlX + 48, videoTop - videoStep * 2), new Vector2(24, 10), 6, TextAlignmentOptions.Right);
        ui.Row(video, "Show stats", "Frame rate and decode time on screen.", videoTop - videoStep * 3);
        panel.showStats = ui.Segmented(video, "Show Stats", new[] { "Off", "On" }, new Vector2(ControlX, videoTop - videoStep * 3), ControlWidth, 12);
        BuildVideoPreview(ui, video, new Vector2(0, -58), new Vector2(240, 54));

        ui.Text(network, "Description Network", "Ports of each channel. Changes apply when the next session starts.", new Vector2(0, 60), new Vector2(240, 8), 4.5f, TextAlignmentOptions.Center);
        var ports = new TMP_InputField[RobotProfiles.Ports.Length];
        int perColumn = (ports.Length + 1) / 2;
        for (int i = 0; i < ports.Length; i++)
        {
            bool second = i >= perColumn;
            float y = 44 - (i % perColumn) * 15;
            float x = second ? 6 : -120;
            ui.Text(network, "Port Label " + i, RobotProfiles.Ports[i].Label, new Vector2(x + 36, y), new Vector2(72, 10), 5.5f, TextAlignmentOptions.Left);
            ports[i] = ui.Field(network, "Port " + i, "", new Vector2(x + 94, y), new Vector2(40, 12), TMP_InputField.ContentType.IntegerNumber, 5, TextAlignmentOptions.Center);
        }
        panel.portFields = ports;
        ui.Button(network, "Reset Ports", "Reset to defaults", new Vector2(0, -62), new Vector2(80, 12), panel.ResetPorts);

        CanvasSwitch backSwitch = buttonTemplate.GetComponent<CanvasSwitch>();
        if (backSwitch == null) backSwitch = buttonTemplate.gameObject.AddComponent<CanvasSwitch>();
        backSwitch.nextCanvas = mainMenu;
        backSwitch.alsoDisableCanvas = null;
        buttonTemplate.name = "Back";
        SetButton(buttonTemplate, "Back", backSwitch.Switch);
        Place(buttonTemplate.transform, new Vector2(102, -99), new Vector2(40, 14));
        buttonTemplate.transform.SetAsLastSibling();

        for (int i = 1; i < panel.pages.Length; i++) panel.pages[i].SetActive(false);

        AddSettingsButton(mainMenu, settings);
        ConvertPortDisplay(mainMenu);
        ExtendHandRays(scene);
        return settings;
    }

    private static void BuildVideoPreview(Ui ui, Transform page, Vector2 center, Vector2 size)
    {
        var frameObject = new GameObject("Preview Frame", typeof(RectTransform), typeof(Image));
        frameObject.layer = page.gameObject.layer;
        frameObject.transform.SetParent(page, false);
        Place(frameObject.transform, center, size);
        Image frameImage = frameObject.GetComponent<Image>();
        frameImage.color = new Color(0, 0, 0, 0.35f);
        frameImage.raycastTarget = false;

        var imageObject = new GameObject("Preview Image", typeof(RectTransform), typeof(RawImage));
        imageObject.layer = page.gameObject.layer;
        imageObject.transform.SetParent(frameObject.transform, false);
        Place(imageObject.transform, Vector2.zero, new Vector2(39, 22));
        RawImage image = imageObject.GetComponent<RawImage>();
        image.raycastTarget = false;

        VideoPreview preview = page.gameObject.AddComponent<VideoPreview>();
        preview.frame = (RectTransform)frameObject.transform;
        preview.image = image;
        preview.sourceText = ui.Text(frameObject.transform, "Description Preview", "Reference image", new Vector2(-size.x / 2 + 42, size.y / 2 - 5), new Vector2(80, 8), 4, TextAlignmentOptions.Left);
        preview.statsText = ui.Text(imageObject.transform, "Preview Stats", "", Vector2.zero, new Vector2(120, 6), 2.5f, TextAlignmentOptions.TopLeft);
        RectTransform stats = (RectTransform)preview.statsText.transform;
        stats.anchorMin = stats.anchorMax = new Vector2(0, 1);
        stats.pivot = new Vector2(0, 1);
        stats.anchoredPosition = new Vector2(1, -1);
    }

    private static void ExtendHandRays(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null || behaviour.GetType().Name != "RayInteractor") continue;
                var serialized = new SerializedObject(behaviour);
                SerializedProperty length = serialized.FindProperty("_maxRayLength");
                if (length == null) continue;

                string source = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(behaviour) ?? string.Empty;
                if (source.EndsWith(HandRayPrefab))
                {
                    if (Mathf.Approximately(length.floatValue, RayLength)) continue;
                    length.floatValue = RayLength;
                    serialized.ApplyModifiedProperties();
                    Debug.Log($"MenuBuilder: ray length of '{behaviour.name}' set to {RayLength} m");
                }
                else if (length.prefabOverride)
                {
                    PrefabUtility.RevertPropertyOverride(length, InteractionMode.UserAction);
                    Debug.Log($"MenuBuilder: ray length of '{behaviour.name}' restored");
                }
                else if (!PrefabUtility.IsPartOfPrefabInstance(behaviour) && Mathf.Approximately(length.floatValue, RayLength))
                {
                    length.floatValue = DefaultRayLength;
                    serialized.ApplyModifiedProperties();
                    Debug.Log($"MenuBuilder: ray length of '{behaviour.name}' restored");
                }
            }
        }
    }

    private static void SetSerialized(Object target, string property, Object value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(property).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetSerialized(Object target, string property, string value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(property).stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private class Ui
    {
        private readonly TMP_Text text;
        private readonly Button button;
        private readonly TMP_InputField field;
        private readonly Slider slider;

        public Ui(TMP_Text text, Button button, TMP_InputField field, Slider slider)
        {
            this.text = text;
            this.button = button;
            this.field = field;
            this.slider = slider;
        }

        public Transform Page(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            return go.transform;
        }

        public TMP_Text Text(Transform parent, string name, string value, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment, bool wrap = false)
        {
            TMP_Text created = MakeText(text, parent, name, value, position, size, fontSize, alignment, FontStyles.Normal);
            created.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            created.gameObject.layer = parent.gameObject.layer;
            return created;
        }

        public TMP_Text Row(Transform parent, string label, string description, float y)
        {
            Text(parent, "Label " + label, label, new Vector2(LabelX, y + 4), new Vector2(LabelWidth, 9), 7f, TextAlignmentOptions.Left);
            return Text(parent, "Description " + label, description, new Vector2(LabelX, y - 5), new Vector2(LabelWidth, 8), 5f, TextAlignmentOptions.Left);
        }

        public Button Button(Transform parent, string name, string label, Vector2 position, Vector2 size, UnityAction action)
        {
            Button created = Plain(parent, name, label, position, size);
            if (action != null) UnityEventTools.AddPersistentListener(created.onClick, action);
            return created;
        }

        public Button IconButton(Transform parent, string name, Texture2D texture, Vector2 position, Vector2 size, UnityAction action)
        {
            Button created = Button(parent, name, string.Empty, position, size, action);
            TMP_Text caption = created.GetComponentInChildren<TMP_Text>(true);
            if (caption != null) Object.DestroyImmediate(caption.gameObject);

            var iconObject = new GameObject("Icon", typeof(RectTransform), typeof(RawImage));
            iconObject.layer = parent.gameObject.layer;
            iconObject.transform.SetParent(created.transform, false);
            Place(iconObject.transform, Vector2.zero, size * 0.6f);
            RawImage image = iconObject.GetComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return created;
        }

        public SegmentedControl Segmented(Transform parent, string name, string[] labels, Vector2 center, float width, float height)
        {
            var group = new GameObject(name, typeof(RectTransform));
            group.layer = parent.gameObject.layer;
            group.transform.SetParent(parent, false);
            Place(group.transform, center, new Vector2(width, height));

            const float gap = 2f;
            float itemWidth = (width - gap * (labels.Length - 1)) / labels.Length;
            var options = new Button[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                float x = -width / 2 + itemWidth / 2 + i * (itemWidth + gap);
                options[i] = Plain(group.transform, labels[i], labels[i], new Vector2(x, 0), new Vector2(itemWidth, height));
            }

            SegmentedControl control = group.AddComponent<SegmentedControl>();
            control.options = options;
            return control;
        }

        public TMP_InputField Field(Transform parent, string name, string value, Vector2 position, Vector2 size, TMP_InputField.ContentType contentType, int limit, TextAlignmentOptions alignment)
        {
            GameObject go = Object.Instantiate(field.gameObject, parent);
            go.name = name;
            Transform manager = go.transform.Find("InputFieldManager");
            if (manager != null) Object.DestroyImmediate(manager.gameObject);

            TMP_InputField created = go.GetComponent<TMP_InputField>();
            created.onEndEdit = new TMP_InputField.SubmitEvent();
            created.onSubmit = new TMP_InputField.SubmitEvent();
            created.onValueChanged = new TMP_InputField.OnChangeEvent();
            created.onSelect = new TMP_InputField.SelectionEvent();
            created.onDeselect = new TMP_InputField.SelectionEvent();
            created.contentType = contentType;
            created.lineType = TMP_InputField.LineType.SingleLine;
            created.characterLimit = limit;
            created.text = value;
            created.pointSize = 6;
            foreach (Graphic graphic in new[] { (Graphic)created.textComponent, created.placeholder })
            {
                if (!(graphic is TMP_Text tmp)) continue;
                tmp.enableAutoSizing = false;
                tmp.alignment = alignment;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                RectTransform rect = tmp.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.sizeDelta = Vector2.zero;
                rect.anchoredPosition = Vector2.zero;
            }
            if (created.placeholder is TMP_Text placeholder) placeholder.text = string.Empty;

            if (created.textViewport != null)
            {
                created.textViewport.anchorMin = Vector2.zero;
                created.textViewport.anchorMax = Vector2.one;
                created.textViewport.sizeDelta = new Vector2(-4, -1);
                created.textViewport.anchoredPosition = Vector2.zero;
            }

            Place(go.transform, position, size);
            return created;
        }

        public Slider Slider(Transform parent, string name, Vector2 position, Vector2 size, bool motionScale)
        {
            GameObject go = Object.Instantiate(slider.gameObject, parent);
            go.name = name;
            Slider created = go.GetComponent<Slider>();
            created.onValueChanged = new Slider.SliderEvent();
            if (!motionScale)
            {
                HandMultiplierSliderHandler handler = go.GetComponent<HandMultiplierSliderHandler>();
                if (handler != null) Object.DestroyImmediate(handler);
            }
            Place(go.transform, position, size);
            return created;
        }

        private Button Plain(Transform parent, string name, string label, Vector2 position, Vector2 size)
        {
            GameObject go = Object.Instantiate(button.gameObject, parent);
            go.name = name;
            CanvasSwitch canvasSwitch = go.GetComponent<CanvasSwitch>();
            if (canvasSwitch != null) Object.DestroyImmediate(canvasSwitch);

            Button created = go.GetComponent<Button>();
            created.onClick = new Button.ButtonClickedEvent();
            TMP_Text caption = created.GetComponentInChildren<TMP_Text>(true);
            if (caption != null)
            {
                caption.text = label;
                caption.enableAutoSizing = false;
                caption.fontSize = 5.5f;
                caption.textWrappingMode = TextWrappingModes.NoWrap;
            }
            Place(go.transform, position, size);
            return created;
        }
    }

    private static void RemovePause(Scene scene)
    {
        GameObject pause = FindRoot(scene, PauseCanvasName);
        if (pause != null) Undo.DestroyObjectImmediate(pause);
    }

    private static void UseRightHandInputModule(Scene scene)
    {
        MonoScript script = null;
        foreach (string guid in AssetDatabase.FindAssets("RightHandInputModule t:MonoScript"))
        {
            var candidate = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
            if (candidate != null && candidate.GetClass() == typeof(RightHandInputModule)) script = candidate;
        }
        if (script == null)
        {
            Debug.LogWarning("MenuBuilder: RightHandInputModule script not found");
            return;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (OVRInputModule module in root.GetComponentsInChildren<OVRInputModule>(true))
            {
                if (module is RightHandInputModule) continue;
                var serialized = new SerializedObject(module);
                serialized.FindProperty("m_Script").objectReferenceValue = script;
                serialized.ApplyModifiedProperties();
                Debug.Log($"MenuBuilder: '{module.name}' now uses RightHandInputModule (UI clicks only from the right hand)");
            }
        }
    }

    private static void AddSettingsButton(GameObject mainMenu, GameObject settings)
    {
        Transform start = mainMenu.transform.Find("StartButton");
        Transform ip = mainMenu.transform.Find("IPButton");

        GameObject buttonObject = Object.Instantiate(ip.gameObject, ip.parent);
        buttonObject.name = SettingsButtonName;
        Undo.RegisterCreatedObjectUndo(buttonObject, "Create settings button");

        CanvasSwitch canvasSwitch = buttonObject.GetComponent<CanvasSwitch>();
        if (canvasSwitch == null) canvasSwitch = buttonObject.AddComponent<CanvasSwitch>();
        canvasSwitch.nextCanvas = settings;
        canvasSwitch.alsoDisableCanvas = null;
        SetButton(buttonObject.GetComponent<Button>(), "Settings", canvasSwitch.Switch);

        Undo.RecordObject(start, "Move start button");
        Undo.RecordObject(ip, "Move IP button");
        ((RectTransform)start).anchoredPosition = new Vector2(-65, 48);
        ((RectTransform)ip).anchoredPosition = new Vector2(0, 48);
        ((RectTransform)buttonObject.transform).anchoredPosition = new Vector2(65, 48);
    }

    private static void ConvertPortDisplay(GameObject mainMenu)
    {
        Transform portDisplay = mainMenu.transform.Find("Port Display");
        if (portDisplay == null) return;

        Transform keep = portDisplay.Find("Profile Text");
        if (keep == null)
        {
            keep = portDisplay.Find("Keypoint Port Text");
            if (keep == null) return;

            for (int i = portDisplay.childCount - 1; i >= 0; i--)
            {
                Transform child = portDisplay.GetChild(i);
                if (child != keep) Undo.DestroyObjectImmediate(child.gameObject);
            }

            Undo.RecordObject(keep.gameObject, "Rename profile text");
            keep.name = "Profile Text";
            ProfileSummaryLabel added = Undo.AddComponent<ProfileSummaryLabel>(keep.gameObject);
            added.target = keep.GetComponent<TMP_Text>();
        }

        ProfileSummaryLabel label = keep.GetComponent<ProfileSummaryLabel>();
        TMP_Text text = keep.GetComponent<TMP_Text>();
        if (label != null && text != null)
        {
            Undo.RecordObject(text, "Set profile text");
            text.text = $"{label.prefix} {RobotProfiles.DefaultName}";
        }

        Transform multiplierText = mainMenu.transform.Find("HandMultiplierSetting/Text (TMP)");
        TMP_Text multiplier = multiplierText != null ? multiplierText.GetComponent<TMP_Text>() : null;
        if (multiplier != null)
        {
            Undo.RecordObject(multiplier, "Set scale text");
            multiplier.text = $"Scale: {MotionScale.Format(MotionScale.Default)}";
        }
    }

    private static void SetButton(Button button, string label, UnityAction action)
    {
        button.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(button.onClick, action);

        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null) text.text = label;
    }

    private static TMP_Text MakeText(TMP_Text template, Transform parent, string name, string text, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = template.font;
        tmp.fontSharedMaterial = template.fontSharedMaterial;
        tmp.color = template.color;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.fontStyle = style;
        tmp.raycastTarget = false;
        tmp.text = text;

        Place(go.transform, position, size);
        return tmp;
    }

    private static void Place(Transform transform, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == name) return go;
        return null;
    }
}
