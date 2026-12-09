using UnityEngine;
using System.Globalization;

public class HeadTrackingSender : MonoBehaviour
{
    [Header("Configuraci�n")]
    public Transform headCamera; 

    private bool _isPaused = true;
    public bool IsPaused
    {
        get { return _isPaused; }
        set { _isPaused = value; }
    }

    void Update()
    {
        if (NetMQController.Instance == null || !NetMQController.Instance.IsInitialized() || headCamera == null)
            return;

        if (_isPaused) return;

        Quaternion rot = headCamera.rotation;

        string data = string.Format(CultureInfo.InvariantCulture, "{0:F4},{1:F4},{2:F4},{3:F4}", rot.x, rot.y, rot.z, rot.w);

        NetMQController.Instance.SendMessage("Head", data);
    }
}