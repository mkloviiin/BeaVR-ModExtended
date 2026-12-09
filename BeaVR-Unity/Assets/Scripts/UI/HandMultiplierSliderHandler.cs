using UnityEngine;
using UnityEngine.UI;

public class HandMultiplierSliderHandler : MonoBehaviour
{
    [SerializeField] private Slider slider;

    private void Awake()
    {
        if (slider == null) slider = GetComponent<Slider>();
        slider.minValue = MotionScale.Min;
        slider.maxValue = MotionScale.Max;
        slider.wholeNumbers = false;
        slider.onValueChanged.AddListener(SaveFromSlider);
    }

    private void OnEnable()
    {
        MotionScale.Changed += Show;
        Show(MotionScale.Value);
    }

    private void OnDisable()
    {
        MotionScale.Changed -= Show;
    }

    private void OnDestroy()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(SaveFromSlider);
    }

    public void SaveFromSlider(float rawValue)
    {
        MotionScale.Value = rawValue;
        slider.SetValueWithoutNotify(MotionScale.Value);
    }

    private void Show(float value)
    {
        if (slider != null) slider.SetValueWithoutNotify(value);
    }
}
