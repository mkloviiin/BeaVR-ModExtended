using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MenuBuilder
{
    private const string SettingsCanvasName = "SettingsCanvas";
    private const string SettingsButtonName = "SettingsButton";
    private const string PauseCanvasName = "PauseCanvas";

    [MenuItem("BeaVR/Build Menus (Settings + Pause)")]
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
        BuildPause(scene, ipCanvas, textTemplate);

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = settings;
        Debug.Log("MenuBuilder: settings and pause panels created. Save the scene to keep them.");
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

    private static GameObject BuildSettings(Scene scene, GameObject mainMenu, GameObject ipCanvas, TMP_Text textTemplate)
    {
        Transform previousButton = mainMenu.transform.Find(SettingsButtonName);
        if (previousButton != null) Undo.DestroyObjectImmediate(previousButton.gameObject);

        GameObject settings = CloneMenuCanvas(scene, ipCanvas, SettingsCanvasName);
        SettingsPanel panel = settings.AddComponent<SettingsPanel>();
        Transform root = settings.transform;

        MakeText(textTemplate, root, "Title", "Settings", new Vector2(0, 76), new Vector2(180, 16), 10, TextAlignmentOptions.Center, FontStyles.Bold);
        panel.profileLabel = MakeText(textTemplate, root, "Profile Label", "Default", new Vector2(0, 58), new Vector2(130, 14), 8, TextAlignmentOptions.Center, FontStyles.Normal);
        panel.portsText = MakeText(textTemplate, root, "Ports Text", "", new Vector2(0, -4), new Vector2(180, 80), 5, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        panel.infoText = MakeText(textTemplate, root, "Info Text", "", new Vector2(0, -52), new Vector2(180, 10), 4.5f, TextAlignmentOptions.Center, FontStyles.Italic);

        Button back = root.Find("Return").GetComponent<Button>();
        back.name = "Back";
        CanvasSwitch backSwitch = back.GetComponent<CanvasSwitch>();
        if (backSwitch == null) backSwitch = back.gameObject.AddComponent<CanvasSwitch>();
        backSwitch.nextCanvas = mainMenu;
        backSwitch.alsoDisableCanvas = null;
        SetButton(back, "Back", backSwitch.Switch);
        Place(back.transform, new Vector2(45, -72), new Vector2(50, 16));

        MakeButton(back, "Previous Profile", "<", new Vector2(-80, 58), new Vector2(20, 14), panel.PreviousProfile);
        MakeButton(back, "Next Profile", ">", new Vector2(80, 58), new Vector2(20, 14), panel.NextProfile);
        MakeButton(back, "Reload", "Reload", new Vector2(-45, -72), new Vector2(50, 16), panel.ReloadProfiles);
        Button input = MakeButton(back, "Input Mode", "Input: Auto", new Vector2(0, 43), new Vector2(70, 12), panel.CycleInputMode);
        panel.inputLabel = input.GetComponentInChildren<TMP_Text>(true);

        AddSettingsButton(mainMenu, settings);
        ConvertPortDisplay(mainMenu);
        return settings;
    }

    private static void BuildPause(Scene scene, GameObject ipCanvas, TMP_Text textTemplate)
    {
        TeleopSessionManager session = Object.FindObjectOfType<TeleopSessionManager>(true);
        if (session == null)
        {
            Debug.LogWarning("MenuBuilder: TeleopSessionManager not found, pause panel not created.");
            return;
        }

        GameObject pause = CloneMenuCanvas(scene, ipCanvas, PauseCanvasName);
        pause.AddComponent<FaceUserOnEnable>();
        Transform root = pause.transform;

        MakeText(textTemplate, root, "Title", "Paused", new Vector2(0, 40), new Vector2(180, 24), 16, TextAlignmentOptions.Center, FontStyles.Bold);
        MakeText(textTemplate, root, "Hint", "Menu gesture (left palm facing you + pinch) to resume", new Vector2(0, 12), new Vector2(180, 16), 6, TextAlignmentOptions.Center, FontStyles.Italic);

        Button returnButton = root.Find("Return").GetComponent<Button>();
        CanvasSwitch canvasSwitch = returnButton.GetComponent<CanvasSwitch>();
        if (canvasSwitch != null) Object.DestroyImmediate(canvasSwitch);
        returnButton.name = "Return To Menu";
        SetButton(returnButton, "Return to menu", session.ExitTeleopSession);
        Place(returnButton.transform, new Vector2(45, -30), new Vector2(70, 24));

        MakeButton(returnButton, "Resume", "Resume", new Vector2(-45, -30), new Vector2(70, 24), session.ResumeSession);

        Undo.RecordObject(session, "Assign pause canvas");
        session.pauseCanvas = pause;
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

    private static Button MakeButton(Button template, string name, string label, Vector2 position, Vector2 size, UnityAction action)
    {
        GameObject go = Object.Instantiate(template.gameObject, template.transform.parent);
        go.name = name;
        CanvasSwitch canvasSwitch = go.GetComponent<CanvasSwitch>();
        if (canvasSwitch != null) Object.DestroyImmediate(canvasSwitch);

        Button button = go.GetComponent<Button>();
        SetButton(button, label, action);
        Place(go.transform, position, size);
        return button;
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
