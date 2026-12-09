using UnityEngine;
using TMPro;
using System.Net;
using System.Net.Sockets;
using UnityEngine.EventSystems;


public class IPFieldManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("TMP Input Field for entering the IP address.")]
    public TMP_InputField ipInput;

    [Tooltip("Required: ToastManager reference for this canvas/menu.")]
    public ToastManager toastManager;

    [Header("Debug")]
    [Tooltip("When enabled, logs raw and normalized IP input for troubleshooting.")]
    public bool enableDebugLogging = false;

    [Header("Input Options")]
    [Tooltip("When true, blocks non-digit and non-dot characters at entry time.")]
    public bool restrictToDigitsAndDot = false;

    static string _lastValidatedIPv4 = string.Empty;
    public static string GetLastValidatedIPv4() => _lastValidatedIPv4;
    public static void ClearLastValidatedIPv4() => _lastValidatedIPv4 = string.Empty;

    private void Awake()
    {
        if (ipInput == null)
            Debug.LogWarning("[IPFieldManager] ipInput is not assigned.");

        if (toastManager == null)
            Debug.LogWarning("[IPFieldManager] toastManager is not assigned. Please assign it in the inspector.");

    }


    private void OnEnable()
    {
        if (ipInput != null)
        {
            ipInput.lineType = TMP_InputField.LineType.SingleLine;
            if (restrictToDigitsAndDot)
                ipInput.onValidateInput += ValidateChar;
        }
    }

    private void OnDisable()
    {
        if (ipInput != null)
        {
            if (restrictToDigitsAndDot)
                ipInput.onValidateInput -= ValidateChar;
        }
        ClearLastValidatedIPv4();
    }

    

    public void OnEndEdit_FromInspector(string text)
    {
        if (enableDebugLogging)
            Debug.Log("[IPFieldManager] OnEndEdit param='" + (text ?? "<null>") + "' field='" + (ipInput != null ? ipInput.text : "<no field>") + "'");
        string submitted = !string.IsNullOrEmpty(text) ? text : (ipInput != null ? ipInput.text : string.Empty);
        TryProcessIP(submitted);
    }

    public void OnSubmit_FromInspector(string text)
    {
        if (enableDebugLogging)
            Debug.Log("[IPFieldManager] OnSubmit param='" + (text ?? "<null>") + "' field='" + (ipInput != null ? ipInput.text : "<no field>") + "'");
        string submitted = !string.IsNullOrEmpty(text) ? text : (ipInput != null ? ipInput.text : string.Empty);
        TryProcessIP(submitted);
    }

    public void OnClick_SubmitIP()
    {
        if (ipInput == null) return;
        TryProcessIP(ipInput.text);
    }

    private void TryProcessIP(string raw)
    {
        if (ipInput == null)
        {
            Debug.LogWarning("[IPFieldManager] No input field set.");
            return;
        }

        string original = raw ?? string.Empty;
        string ip = NormalizeIPv4Input(original);

        if (enableDebugLogging)
        {
            Debug.Log($"[IPFieldManager] Raw='{original}' => Normalized='{ip}'");
        }

        if (string.IsNullOrWhiteSpace(ip))
        {
            if (enableDebugLogging)
                Debug.Log("[IPFieldManager] Empty submit; not showing error or refocusing.");
            ClearLastValidatedIPv4();
            ipInput?.DeactivateInputField();
            EventSystem.current?.SetSelectedGameObject(null);
            return;
        }

        if (IsValidIPv4(ip))
        {
            if (toastManager != null) toastManager.Success($"IP set to {ip}");
            else Debug.Log($"[Toast] Success: IP set to {ip}");

            _lastValidatedIPv4 = ip;

            ipInput.DeactivateInputField();
            EventSystem.current?.SetSelectedGameObject(null);

            ipInput.caretPosition = ipInput.text.Length;
            ipInput.selectionStringAnchorPosition = ipInput.caretPosition;
            ipInput.selectionStringFocusPosition = ipInput.caretPosition;
        }
        else
        {
            string shown = (original ?? string.Empty).Trim();
            if (toastManager != null) toastManager.Error($"Invalid IP: {shown}");
            else Debug.Log($"[Toast] Error: Invalid IP: {shown}");
            ClearLastValidatedIPv4();
            ipInput?.SetTextWithoutNotify(string.Empty);
            ipInput.caretPosition = 0;
            ipInput.selectionStringAnchorPosition = 0;
            ipInput.selectionStringFocusPosition = 0;
        }
    }

    public static bool IsValidIPv4(string candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate)) return false;

        candidate = candidate.Trim();

        var parts = candidate.Split('.');
        if (parts.Length != 4) return false;

        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            if (part.Length == 0 || part.Length > 3) return false;
            if (!int.TryParse(part, out var value)) return false;
            if (value < 0 || value > 255) return false;
            if (part.Length > 1 && part[0] == '0') return false;
        }

        return true;
    }

    public static string NormalizeIPv4Input(string raw)
    {
        if (raw == null) return string.Empty;
        string s = raw.Trim();

        int schemeIdx = s.IndexOf("://");
        if (schemeIdx >= 0)
        {
            s = s.Substring(schemeIdx + 3);
        }

        int slashIdx = s.IndexOf('/');
        if (slashIdx >= 0)
        {
            s = s.Substring(0, slashIdx);
        }

        int colon = s.IndexOf(':');
        if (colon >= 0)
        {
            s = s.Substring(0, colon);
        }

        char[] dotLikes = new char[] { '。', '．', '・', '·', '∙', '․', '‧', '⋅', '•', '●', '｡', ',', ' ' };
        for (int i = 0; i < dotLikes.Length; i++)
        {
            s = s.Replace(dotLikes[i], '.');
        }

        System.Text.StringBuilder sb = new System.Text.StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (char.IsDigit(c) || c == '.') sb.Append(c);
        }
        s = sb.ToString();

        while (s.Contains("..")) s = s.Replace("..", ".");
        s = s.Trim('.');

        return s;
    }

    private char ValidateChar(string text, int charIndex, char addedChar)
    {
        if (char.IsDigit(addedChar) || addedChar == '.') return addedChar;
        return '\0';
    }
}
