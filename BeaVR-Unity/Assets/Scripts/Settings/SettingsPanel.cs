using System.Text;
using TMPro;
using UnityEngine;

public class SettingsPanel : MonoBehaviour
{
    public TMP_Text profileLabel;
    public TMP_Text portsText;
    public TMP_Text infoText;
    public TMP_Text inputLabel;

    private void OnEnable()
    {
        RobotProfiles.Changed += Refresh;
        InputMode.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        RobotProfiles.Changed -= Refresh;
        InputMode.Changed -= Refresh;
    }

    public void CycleInputMode()
    {
        InputMode.CyclePreference();
    }

    public void NextProfile()
    {
        RobotProfiles.SelectNext(1);
    }

    public void PreviousProfile()
    {
        RobotProfiles.SelectNext(-1);
    }

    public void ReloadProfiles()
    {
        RobotProfiles.Reload();
    }

    private void Refresh()
    {
        var names = RobotProfiles.Names;
        int index = 0;
        for (int i = 0; i < names.Count; i++)
            if (names[i] == RobotProfiles.ActiveName) index = i;

        if (profileLabel != null)
            profileLabel.text = $"{RobotProfiles.ActiveName}  ({index + 1}/{names.Count})";

        if (portsText != null)
        {
            var config = RobotProfiles.GetActiveConfiguration();
            var sb = new StringBuilder();
            sb.Append("Arms: <b>").Append(config.arms).Append("</b>   Hand keypoints: <b>")
              .Append(config.sendKeypoints ? "on" : "off").Append("</b>\n");
            foreach (var port in RobotProfiles.DescribePorts(config))
                sb.Append(port.Key).Append(": <b>").Append(port.Value).Append("</b>\n");
            portsText.text = sb.ToString().TrimEnd();
        }

        if (inputLabel != null)
            inputLabel.text = $"Input: {InputMode.Preference}";

        if (infoText != null)
            infoText.text = RobotProfiles.LastError ?? $"Profiles: {RobotProfiles.Folder}";
    }
}
