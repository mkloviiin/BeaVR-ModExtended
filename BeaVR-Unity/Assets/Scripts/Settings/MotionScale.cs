using System;
using UnityEngine;

public static class MotionScale
{
    public const float Min = 0.5f;
    public const float Max = 3.0f;
    public const float Step = 0.1f;
    public const float Default = 1.0f;

    private static event Action<float> changed;
    private static bool hooked;
    private static float lastNotified = float.NaN;

    public static event Action<float> Changed
    {
        add { Hook(); changed += value; }
        remove { changed -= value; }
    }

    public static float Value
    {
        get { return Snap(RobotProfiles.Active.motionScale); }
        set
        {
            float snapped = Snap(value);
            if (Mathf.Approximately(Value, snapped)) return;
            RobotProfiles.Active.motionScale = snapped;
            RobotProfiles.Save();
        }
    }

    public static float Snap(float value)
    {
        if (value <= 0f || float.IsNaN(value)) value = Default;
        return Mathf.Clamp(Mathf.Round(value / Step) * Step, Min, Max);
    }

    public static string Format(float value)
    {
        return value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "x";
    }

    private static void Hook()
    {
        if (hooked) return;
        hooked = true;
        lastNotified = Value;
        RobotProfiles.Changed += Notify;
    }

    private static void Notify()
    {
        float current = Value;
        if (Mathf.Approximately(current, lastNotified)) return;
        lastNotified = current;
        changed?.Invoke(current);
    }
}
