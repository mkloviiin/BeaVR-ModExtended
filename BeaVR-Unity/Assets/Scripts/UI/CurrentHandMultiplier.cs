using UnityEngine;
using TMPro;

public class CurrentHandMultiplier : MonoBehaviour
{
    [SerializeField] private TMP_Text valueText;
    [SerializeField] private string label = "Scale:";

    private void OnEnable()
    {
        MotionScale.Changed += Show;
        Show(MotionScale.Value);
    }

    private void OnDisable()
    {
        MotionScale.Changed -= Show;
    }

    private void Show(float value)
    {
        if (valueText != null)
            valueText.text = $"{label} {MotionScale.Format(value)}";
    }
}
