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
        slider.SetValueWithoutNotify(MotionScale.Value);
        slider.onValueChanged.AddListener(SaveFromSlider);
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
}
