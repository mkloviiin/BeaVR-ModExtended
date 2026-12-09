using UnityEngine;
using System.Globalization;

public class ControllerSender : MonoBehaviour
{
    [Header("Configuraci�n")]
    public bool isLeftHand = false;

    [Header("Referencias")]
    public Transform controllerAnchor;

    private string topicPose;
    private string topicButtons = "Buttons";
    private OVRInput.Controller controllerType;

    private float lastIndexTriggerVal = -1.0f;
    private float lastHandTriggerVal = -1.0f;

    private bool _isPaused = true;
    public bool IsPaused
    {
        get { return _isPaused; }
        set { _isPaused = value; }
    }

    void Start()
    {
        if (isLeftHand)
        {
            topicPose = "LeftHandPose";
            controllerType = OVRInput.Controller.LTouch;
            if (controllerAnchor == null) controllerAnchor = GameObject.Find("LeftControllerAnchor")?.transform;
        }
        else
        {
            topicPose = "RightHandPose";
            controllerType = OVRInput.Controller.RTouch;
            if (controllerAnchor == null) controllerAnchor = GameObject.Find("RightControllerAnchor")?.transform;
        }
    }

    void Update()
    {
        if (NetMQController.Instance == null || !NetMQController.Instance.IsInitialized()) return;

        if (!isLeftHand)
        {
            string pauseState = _isPaused ? "Low" : "High";
            NetMQController.Instance.SendMessage("Pause", pauseState);
        }

        if (_isPaused) return;

        if (controllerAnchor == null) return;

        SendPose();

        CheckAnalogTriggers();

        CheckPhysicalButtons();
    }

    void SendPose()
    {
        Vector3 p = controllerAnchor.position;
        Quaternion r = controllerAnchor.rotation;

        string data = string.Format(CultureInfo.InvariantCulture,
            "{0:F4},{1:F4},{2:F4},{3:F4},{4:F4},{5:F4},{6:F4}",
            p.x, p.y, p.z, r.x, r.y, r.z, r.w);

        NetMQController.Instance.SendMessage(topicPose, data);
    }

    void CheckAnalogTriggers()
    {
        string sidePrefix = isLeftHand ? "LEFT" : "RIGHT";

        float currentIndex = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, controllerType);
        if (Mathf.Abs(currentIndex - lastIndexTriggerVal) > 0.02f)
        {
            string msg = string.Format(CultureInfo.InvariantCulture, "INDEX_{0}:{1:F2}", sidePrefix, currentIndex);
            NetMQController.Instance.SendMessage(topicButtons, msg);
            lastIndexTriggerVal = currentIndex;
        }

        float currentHand = OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, controllerType);
        if (Mathf.Abs(currentHand - lastHandTriggerVal) > 0.02f)
        {
            string msg = string.Format(CultureInfo.InvariantCulture, "HAND_{0}:{1:F2}", sidePrefix, currentHand);
            NetMQController.Instance.SendMessage(topicButtons, msg);
            lastHandTriggerVal = currentHand;
        }
    }

    void CheckPhysicalButtons()
    {
        string sidePrefix = isLeftHand ? "LEFT" : "RIGHT";

        if (!isLeftHand)
        {
            if (OVRInput.GetDown(OVRInput.Button.One, controllerType))
                SendButtonMsg("ONE", sidePrefix, "PRESS");

            if (OVRInput.GetUp(OVRInput.Button.One, controllerType))
                SendButtonMsg("ONE", sidePrefix, "RELEASE");
        }

        if (OVRInput.GetDown(OVRInput.Button.Two, controllerType))
            SendButtonMsg("TWO", sidePrefix, "PRESS");

        if (OVRInput.GetUp(OVRInput.Button.Two, controllerType))
            SendButtonMsg("TWO", sidePrefix, "RELEASE");

        if (OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, controllerType))
            SendButtonMsg("STICK", sidePrefix, "PRESS");

        if (OVRInput.GetUp(OVRInput.Button.PrimaryThumbstick, controllerType))
            SendButtonMsg("STICK", sidePrefix, "RELEASE");
    }

    void SendButtonMsg(string btnName, string side, string action)
    {
        string msg = $"BTN_{btnName}_{side}:{action}";
        NetMQController.Instance.SendMessage(topicButtons, msg);
    }
}