using TMPro;
using UnityEngine;

public class ProfileSummaryLabel : MonoBehaviour
{
    public TMP_Text target;
    public string prefix = "Robot profile:";

    private void OnEnable()
    {
        if (target == null) target = GetComponent<TMP_Text>();
        RobotProfiles.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        RobotProfiles.Changed -= Refresh;
    }

    private void Refresh()
    {
        if (target != null)
            target.text = $"{prefix} {RobotProfiles.ActiveName}";
    }
}
