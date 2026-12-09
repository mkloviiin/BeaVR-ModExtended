using System;
using UnityEngine;
using UnityEngine.UI;

public class SegmentedControl : MonoBehaviour
{
    public Button[] options = new Button[0];

    public Color selectedColor = new Color(0.227f, 0.525f, 1f);
    public Color selectedHoverColor = new Color(0.357f, 0.608f, 1f);
    public Color normalColor = new Color(0.118f, 0.161f, 0.231f);
    public Color hoverColor = new Color(0.169f, 0.227f, 0.322f);

    public event Action<int> Changed;

    public int Selected { get; private set; } = -1;

    private bool wired;

    private void Awake()
    {
        Wire();
    }

    public void SetSelected(int index)
    {
        Wire();
        Selected = index;
        for (int i = 0; i < options.Length; i++)
        {
            if (options[i] == null) continue;
            bool on = i == index;
            ColorBlock colors = options[i].colors;
            colors.normalColor = on ? selectedColor : normalColor;
            colors.selectedColor = colors.normalColor;
            colors.highlightedColor = on ? selectedHoverColor : hoverColor;
            options[i].colors = colors;
        }
    }

    private void Wire()
    {
        if (wired) return;
        wired = true;
        for (int i = 0; i < options.Length; i++)
        {
            if (options[i] == null) continue;
            int index = i;
            options[i].onClick.AddListener(() => Choose(index));
        }
    }

    private void Choose(int index)
    {
        if (index == Selected) return;
        SetSelected(index);
        Changed?.Invoke(index);
    }
}
