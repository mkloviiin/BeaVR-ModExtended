using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public enum ToastStatus
{
    Success,
    Error
}

public class ToastManager : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Root panel of the toast. Enable/disable happens here.")]
    public GameObject toastPanel;

    [Tooltip("Outline component used to render the border color around the toast panel.")]
    public Outline panelOutline;

    [Tooltip("Text component for the toast message.")]
    public TextMeshProUGUI messageText;

    [Tooltip("Icon image that changes by status.")]
    public Image iconImage;

    [Header("Icons")]
    public Sprite successIcon;
    public Sprite errorIcon;

    [Header("Colors")]
    public Color successColor = Color.green;
    public Color errorColor = Color.red;

    [Header("Behavior")]
    [Tooltip("How long the toast stays visible, in seconds.")]
    public float defaultDuration = 2f;

    Coroutine _hideRoutine;

    private void Awake()
    {
        if (toastPanel != null)
            toastPanel.SetActive(false);
    }

    public void ShowToast(string message, ToastStatus status, float? duration = null)
    {
        if (toastPanel == null || messageText == null || iconImage == null || panelOutline == null)
        {
            Debug.LogWarning("[ToastManager] Missing references. Please wire all UI fields.");
            return;
        }

        toastPanel.SetActive(true);
        messageText.text = message;

        switch (status)
        {
            case ToastStatus.Success:
                iconImage.sprite = successIcon;
                panelOutline.effectColor = successColor;
                break;
            case ToastStatus.Error:
                iconImage.sprite = errorIcon;
                panelOutline.effectColor = errorColor;
                break;
        }

        if (_hideRoutine != null)
            StopCoroutine(_hideRoutine);

        _hideRoutine = StartCoroutine(HideAfterDelay(duration ?? defaultDuration));
    }

    public void Success(string message, float? duration = null)
    {
        ShowToast(message, ToastStatus.Success, duration);
    }

    public void Error(string message, float? duration = null)
    {
        ShowToast(message, ToastStatus.Error, duration);
    }

    private IEnumerator HideAfterDelay(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (toastPanel != null)
            toastPanel.SetActive(false);
        _hideRoutine = null;
    }
}
