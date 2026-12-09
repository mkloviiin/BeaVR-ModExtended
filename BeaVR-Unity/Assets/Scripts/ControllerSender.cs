using UnityEngine;
using System.Globalization;

public class ControllerSender : MonoBehaviour
{
    [Header("Settings")]
    public bool isLeftHand = false;

    [Header("References")]
    public Transform controllerAnchor;

    [Tooltip("Transform followed in hand tracking mode. Defaults to the parent hand anchor of the controller anchor.")]
    public Transform handAnchor;

    [Header("Hand tracking")]
    [Tooltip("Rotation applied to the hand pose so it matches the controller orientation the server expects.")]
    public Vector3 handRotationOffset = Vector3.zero;

    [Tooltip("Seconds without tracking before the hand is reported as lost.")]
    public float trackingLossSeconds = 0.25f;

    private const float AnalogChangeThreshold = 0.02f;
    private const string KeypointMarker = "relative";

    private string topicPose;
    private string topicKeypoints;
    private string topicButtons = "Buttons";
    private OVRInput.Controller controllerType;

    private float lastIndexTriggerVal = -1.0f;
    private float lastHandTriggerVal = -1.0f;

    private ActiveInput input = ActiveInput.Controllers;
    private bool sendKeypoints;
    private float openCurlDegrees = 30f;
    private float closedCurlDegrees = 200f;
    private Quaternion handOffset = Quaternion.identity;
    private float untrackedTime;

    private bool _isPaused = true;
    public bool IsPaused
    {
        get { return _isPaused; }
        set
        {
            if (_isPaused && !value) needsAnchor = true;
            _isPaused = value;
        }
    }

    public bool TrackingLost { get; private set; }

    private bool needsAnchor = true;
    private Vector3 inputAnchor;
    private Vector3 outputAnchor;
    private Vector3 lastSentPosition;
    private float anchorScale;

    void Start()
    {
        if (isLeftHand)
        {
            topicPose = "LeftHandPose";
            topicKeypoints = "LeftHand";
            controllerType = OVRInput.Controller.LTouch;
            if (controllerAnchor == null) controllerAnchor = GameObject.Find("LeftControllerAnchor")?.transform;
        }
        else
        {
            topicPose = "RightHandPose";
            topicKeypoints = "RightHand";
            controllerType = OVRInput.Controller.RTouch;
            if (controllerAnchor == null) controllerAnchor = GameObject.Find("RightControllerAnchor")?.transform;
        }

        if (handAnchor == null && controllerAnchor != null)
        {
            Transform parent = controllerAnchor.parent;
            handAnchor = parent != null && parent.name.EndsWith("HandAnchor") ? parent : controllerAnchor;
        }
    }

    public void Configure(ActiveInput activeInput, NetworkConfiguration profile)
    {
        input = activeInput;
        sendKeypoints = profile != null && profile.SendsKeypoints;
        if (profile != null && profile.handClosedCurl > profile.handOpenCurl)
        {
            openCurlDegrees = profile.handOpenCurl;
            closedCurlDegrees = profile.handClosedCurl;
        }
        float wrist = profile != null ? profile.wristRotation : 0f;
        handOffset = Quaternion.Euler(handRotationOffset) * Quaternion.Euler(0f, 0f, wrist);
        lastIndexTriggerVal = -1.0f;
        lastHandTriggerVal = -1.0f;
        untrackedTime = 0f;
        TrackingLost = false;
        needsAnchor = true;
    }

    void Update()
    {
        if (NetMQController.Instance == null || !NetMQController.Instance.IsInitialized()) return;

        if (!isLeftHand)
        {
            string pauseState = _isPaused ? "Low" : "High";
            NetMQController.Instance.SendMessage("Pause", pauseState);
        }

        if (_isPaused)
        {
            untrackedTime = 0f;
            TrackingLost = false;
            return;
        }

        if (input == ActiveInput.Hands)
        {
            UpdateHand();
            return;
        }

        if (controllerAnchor == null) return;

        SendPose(controllerAnchor, Quaternion.identity);

        CheckAnalogTriggers();

        CheckPhysicalButtons();
    }

    void UpdateHand()
    {
        if (!HandInput.IsTracked(isLeftHand))
        {
            untrackedTime += Time.unscaledDeltaTime;
            TrackingLost = untrackedTime >= trackingLossSeconds;
            return;
        }

        untrackedTime = 0f;
        TrackingLost = false;

        if (isLeftHand && HandInput.IsSystemGestureActive(true)) return;

        if (handAnchor != null)
            SendPose(handAnchor, handOffset);

        if (HandInput.TryGetClosure(isLeftHand, openCurlDegrees, closedCurlDegrees, out float closure))
            SendAnalog("INDEX", closure, ref lastIndexTriggerVal);

        if (sendKeypoints && HandInput.TryBuildKeypointMessage(isLeftHand, KeypointMarker, out string keypoints))
            NetMQController.Instance.SendMessage(topicKeypoints, keypoints);
    }

    void SendPose(Transform source, Quaternion rotationOffset)
    {
        Vector3 current = source.position;
        float scale = MotionScale.Value;

        if (needsAnchor)
        {
            inputAnchor = current;
            outputAnchor = current;
            anchorScale = scale;
            needsAnchor = false;
        }
        else if (!Mathf.Approximately(scale, anchorScale))
        {
            inputAnchor = current;
            outputAnchor = lastSentPosition;
            anchorScale = scale;
        }

        Vector3 p = outputAnchor + (current - inputAnchor) * scale;
        lastSentPosition = p;
        Quaternion r = source.rotation * rotationOffset;

        string data = string.Format(CultureInfo.InvariantCulture,
            "{0:F4},{1:F4},{2:F4},{3:F4},{4:F4},{5:F4},{6:F4}",
            p.x, p.y, p.z, r.x, r.y, r.z, r.w);

        NetMQController.Instance.SendMessage(topicPose, data);
    }

    void CheckAnalogTriggers()
    {
        SendAnalog("INDEX", OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, controllerType), ref lastIndexTriggerVal);
        SendAnalog("HAND", OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, controllerType), ref lastHandTriggerVal);
    }

    void SendAnalog(string name, float value, ref float lastValue)
    {
        if (Mathf.Abs(value - lastValue) <= AnalogChangeThreshold) return;

        string sidePrefix = isLeftHand ? "LEFT" : "RIGHT";
        string msg = string.Format(CultureInfo.InvariantCulture, "{0}_{1}:{2:F2}", name, sidePrefix, value);
        NetMQController.Instance.SendMessage(topicButtons, msg);
        lastValue = value;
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
