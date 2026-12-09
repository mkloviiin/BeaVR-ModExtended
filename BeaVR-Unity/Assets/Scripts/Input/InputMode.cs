using System;
using UnityEngine;

public enum InputPreference
{
    Auto,
    Controllers,
    Hands
}

public enum ActiveInput
{
    Controllers,
    Hands
}

public static class InputMode
{
    private const string PrefsKey = "InputPreference";

    public static event Action Changed;

    public static InputPreference Preference
    {
        get => (InputPreference)PlayerPrefs.GetInt(PrefsKey, (int)InputPreference.Auto);
        set
        {
            PlayerPrefs.SetInt(PrefsKey, (int)value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    public static void CyclePreference()
    {
        int count = Enum.GetValues(typeof(InputPreference)).Length;
        Preference = (InputPreference)(((int)Preference + 1) % count);
    }

    public static ActiveInput Resolve()
    {
        switch (Preference)
        {
            case InputPreference.Controllers: return ActiveInput.Controllers;
            case InputPreference.Hands: return ActiveInput.Hands;
        }

        OVRInput.Controller active = OVRInput.GetActiveController();
        bool hands = (active & OVRInput.Controller.Hands) != 0;
        bool touch = (active & OVRInput.Controller.Touch) != 0;
        if (hands && !touch) return ActiveInput.Hands;
        if (touch) return ActiveInput.Controllers;
        return HandInput.IsTracked(false) || HandInput.IsTracked(true) ? ActiveInput.Hands : ActiveInput.Controllers;
    }
}
