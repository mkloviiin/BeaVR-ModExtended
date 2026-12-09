using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsPanel : MonoBehaviour
{
    private static readonly string[] ArmValues = { "left", "right", "both" };
    private static readonly string[] EffectorValues = { "gripper", "hand" };
    private static readonly float[] WristValues = { 0f, 90f, 180f, 270f };
    private static readonly string[] VideoValues = { "auto", "mono", "stereo" };

    [Header("Tabs")]
    public SegmentedControl tabs;
    public GameObject[] pages = new GameObject[0];

    [Header("Robot")]
    public TMP_InputField profileName;
    public TMP_Text profileCount;
    public SegmentedControl arms;
    public SegmentedControl effector;

    [Header("Input")]
    public SegmentedControl inputMode;
    public SegmentedControl wristRotation;
    public Button calibrateButton;
    public TMP_Text calibrationValue;
    public TMP_Text calibrationPrompt;

    [Header("Video")]
    public SegmentedControl videoMode;
    public Slider convergence;
    public TMP_Text convergenceValue;
    public Slider panelSize;
    public TMP_Text panelSizeValue;
    public SegmentedControl showStats;

    [Header("Network")]
    public TMP_InputField[] portFields = new TMP_InputField[0];

    [Header("Common")]
    public TMP_Text statusText;

    [Header("Calibration")]
    public float calibrationPhaseSeconds = 2.5f;
    public float calibrationSampleSeconds = 1.2f;
    public float minimumCurlRange = 40f;

    private const float DeleteConfirmSeconds = 3f;

    private bool wired;
    private int currentTab;
    private float deleteRequestedAt = -10f;
    private Coroutine calibration;

    private void Awake()
    {
        Wire();
    }

    private void OnEnable()
    {
        RobotProfiles.Changed += Refresh;
        InputMode.Changed += Refresh;
        ShowTab(currentTab);
        Refresh();
    }

    private void OnDisable()
    {
        RobotProfiles.Changed -= Refresh;
        InputMode.Changed -= Refresh;
        StopCalibration(null);
        deleteRequestedAt = -10f;
    }

    public void PreviousProfile() => RobotProfiles.SelectNext(-1);

    public void NextProfile() => RobotProfiles.SelectNext(1);

    public void NewProfile() => RobotProfiles.CreateNew();

    public void DuplicateProfile() => RobotProfiles.Duplicate();

    public void DeleteProfile()
    {
        if (Time.unscaledTime - deleteRequestedAt > DeleteConfirmSeconds)
        {
            deleteRequestedAt = Time.unscaledTime;
            SetStatus($"Press Delete again to remove '{RobotProfiles.ActiveName}'");
            return;
        }
        deleteRequestedAt = -10f;
        RobotProfiles.Delete();
    }

    public void ResetPorts() => RobotProfiles.ResetPorts();

    public void StartCalibration()
    {
        StopCalibration(null);
        calibration = StartCoroutine(Calibrate());
    }

    private void Wire()
    {
        if (wired) return;
        wired = true;

        if (tabs != null) tabs.Changed += ShowTab;

        if (profileName != null)
        {
            profileName.onEndEdit.AddListener(name =>
            {
                if (!RobotProfiles.Rename(name)) Refresh();
            });
        }

        Bind(arms, i => RobotProfiles.Active.arms = ArmValues[i]);
        Bind(effector, i => RobotProfiles.Active.effector = EffectorValues[i]);
        Bind(wristRotation, i => RobotProfiles.Active.wristRotation = WristValues[i]);
        Bind(videoMode, i => RobotProfiles.Active.videoMode = VideoValues[i]);
        Bind(showStats, i => RobotProfiles.Active.showStats = i == 1);

        if (inputMode != null)
            inputMode.Changed += i => InputMode.Preference = (InputPreference)i;

        if (convergence != null)
        {
            convergence.minValue = -1f;
            convergence.maxValue = 1f;
            convergence.wholeNumbers = false;
            convergence.onValueChanged.AddListener(v =>
            {
                RobotProfiles.Active.stereoConvergence = Mathf.Round(v * 20f) / 20f;
                RobotProfiles.Save();
            });
        }

        if (panelSize != null)
        {
            panelSize.minValue = 0.5f;
            panelSize.maxValue = 2f;
            panelSize.wholeNumbers = false;
            panelSize.onValueChanged.AddListener(v =>
            {
                RobotProfiles.Active.panelScale = Mathf.Round(v * 10f) / 10f;
                RobotProfiles.Save();
            });
        }

        for (int i = 0; i < portFields.Length && i < RobotProfiles.Ports.Length; i++)
        {
            if (portFields[i] == null) continue;
            RobotProfiles.PortField port = RobotProfiles.Ports[i];
            portFields[i].contentType = TMP_InputField.ContentType.IntegerNumber;
            portFields[i].characterLimit = 5;
            portFields[i].onEndEdit.AddListener(text => SetPort(port, text));
        }
    }

    private static void Bind(SegmentedControl control, Action<int> apply)
    {
        if (control == null) return;
        control.Changed += i =>
        {
            apply(i);
            RobotProfiles.Save();
        };
    }

    private void SetPort(RobotProfiles.PortField port, string text)
    {
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) || value < 1 || value > 65535)
        {
            SetStatus($"{port.Label}: enter a port between 1 and 65535");
            Refresh();
            return;
        }

        string normalized = value.ToString(CultureInfo.InvariantCulture);
        if (port.Get(RobotProfiles.Active) == normalized) return;
        port.Set(RobotProfiles.Active, normalized);
        RobotProfiles.Save();
        SetStatus($"{port.Label} set to {normalized}. Applies on the next session.");
    }

    private void ShowTab(int index)
    {
        currentTab = Mathf.Clamp(index, 0, Mathf.Max(0, pages.Length - 1));
        for (int i = 0; i < pages.Length; i++)
            if (pages[i] != null) pages[i].SetActive(i == currentTab);
        if (tabs != null) tabs.SetSelected(currentTab);
    }

    private void Refresh()
    {
        NetworkConfiguration config = RobotProfiles.Active;

        if (profileName != null && !profileName.isFocused)
            profileName.SetTextWithoutNotify(RobotProfiles.ActiveName);
        if (profileCount != null)
            profileCount.text = $"{RobotProfiles.ActiveIndex + 1} of {RobotProfiles.Names.Count}. Each robot keeps its settings.";

        Select(arms, Array.IndexOf(ArmValues, config.arms), 2);
        Select(effector, Array.IndexOf(EffectorValues, config.effector), 0);
        Select(wristRotation, Array.IndexOf(WristValues, Mathf.Repeat(Mathf.Round(config.wristRotation / 90f) * 90f, 360f)), 0);
        Select(videoMode, Array.IndexOf(VideoValues, config.videoMode), 0);
        Select(showStats, config.showStats ? 1 : 0, 0);
        Select(inputMode, (int)InputMode.Preference, 0);

        if (calibrationValue != null)
            calibrationValue.text = $"{config.handOpenCurl:0}° to {config.handClosedCurl:0}°";

        if (convergence != null)
            convergence.SetValueWithoutNotify(config.stereoConvergence);
        if (convergenceValue != null)
            convergenceValue.text = config.stereoConvergence.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture);

        if (panelSize != null)
            panelSize.SetValueWithoutNotify(config.panelScale);
        if (panelSizeValue != null)
            panelSizeValue.text = config.panelScale.ToString("0.0", CultureInfo.InvariantCulture) + "x";

        for (int i = 0; i < portFields.Length && i < RobotProfiles.Ports.Length; i++)
            if (portFields[i] != null && !portFields[i].isFocused)
                portFields[i].SetTextWithoutNotify(RobotProfiles.Ports[i].Get(config));

        string message = RobotProfiles.TakeMessage();
        if (message != null) SetStatus(message);
    }

    private static void Select(SegmentedControl control, int index, int fallback)
    {
        if (control != null) control.SetSelected(index >= 0 ? index : fallback);
    }

    private void SetStatus(string message)
    {
        if (statusText != null) statusText.text = message;
    }

    private IEnumerator Calibrate()
    {
        if (calibrateButton != null) calibrateButton.interactable = false;

        bool left = !HandInput.IsTracked(false) && HandInput.IsTracked(true);
        if (!HandInput.IsTracked(left))
        {
            StopCalibration("No hand detected. Put the controllers down and try again.");
            yield break;
        }

        float open = 0f;
        float closed = 0f;
        yield return Sample(left, "Open your hand, fingers straight", v => open = v);
        yield return Sample(left, "Now make a fist", v => closed = v);

        if (float.IsNaN(open) || float.IsNaN(closed))
        {
            StopCalibration("Hand tracking was lost. Try again.");
            yield break;
        }

        float range = closed - open;
        if (range < minimumCurlRange)
        {
            StopCalibration("Open and closed looked too similar. Try again.");
            yield break;
        }

        NetworkConfiguration config = RobotProfiles.Active;
        config.handOpenCurl = Mathf.Round(open + range * 0.1f);
        config.handClosedCurl = Mathf.Round(closed - range * 0.1f);
        RobotProfiles.Save();
        StopCalibration($"Hand calibrated for '{RobotProfiles.ActiveName}'");
    }

    private IEnumerator Sample(bool left, string prompt, Action<float> result)
    {
        float total = 0f;
        int count = 0;
        for (float t = 0f; t < calibrationPhaseSeconds; t += Time.unscaledDeltaTime)
        {
            if (calibrationPrompt != null)
                calibrationPrompt.text = $"{prompt}  {Mathf.CeilToInt(calibrationPhaseSeconds - t)}";

            if (t >= calibrationPhaseSeconds - calibrationSampleSeconds && HandInput.TryGetAverageCurl(left, out float curl))
            {
                total += curl;
                count++;
            }
            yield return null;
        }
        result(count > 0 ? total / count : float.NaN);
    }

    private void StopCalibration(string message)
    {
        if (calibration != null)
        {
            StopCoroutine(calibration);
            calibration = null;
        }
        if (calibrateButton != null) calibrateButton.interactable = true;
        if (calibrationPrompt != null) calibrationPrompt.text = string.Empty;
        if (message != null) SetStatus(message);
    }
}
