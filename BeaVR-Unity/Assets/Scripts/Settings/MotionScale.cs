using System;
using UnityEngine;

public static class MotionScale
{
    public const float Min = 0.5f;
    public const float Max = 3.0f;
    public const float Step = 0.1f;
    public const float Default = 1.0f;

    private const string PrefsKey = "MotionScale";

    public static event Action<float> Changed;

    private static float? cached;

    public static float Value
    {
        get
        {
            if (cached == null)
                cached = Snap(PlayerPrefs.GetFloat(PrefsKey, Default));
            return cached.Value;
        }
        set
        {
            float snapped = Snap(value);
            if (cached.HasValue && Mathf.Approximately(cached.Value, snapped)) return;
            cached = snapped;
            PlayerPrefs.SetFloat(PrefsKey, snapped);
            PlayerPrefs.Save();
            Changed?.Invoke(snapped);
        }
    }

    public static float Snap(float value)
    {
        return Mathf.Clamp(Mathf.Round(value / Step) * Step, Min, Max);
    }

    public static string Format(float value)
    {
        return value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "x";
    }
}
