using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Management;

public static class HandInput
{
    private static readonly XRHandJointID[] KeypointOrder =
    {
        XRHandJointID.Wrist,
        XRHandJointID.Palm,
        XRHandJointID.ThumbMetacarpal,
        XRHandJointID.ThumbProximal,
        XRHandJointID.ThumbDistal,
        XRHandJointID.ThumbTip,
        XRHandJointID.IndexMetacarpal,
        XRHandJointID.IndexProximal,
        XRHandJointID.IndexIntermediate,
        XRHandJointID.IndexDistal,
        XRHandJointID.IndexTip,
        XRHandJointID.MiddleMetacarpal,
        XRHandJointID.MiddleProximal,
        XRHandJointID.MiddleIntermediate,
        XRHandJointID.MiddleDistal,
        XRHandJointID.MiddleTip,
        XRHandJointID.RingMetacarpal,
        XRHandJointID.RingProximal,
        XRHandJointID.RingIntermediate,
        XRHandJointID.RingDistal,
        XRHandJointID.RingTip,
        XRHandJointID.LittleMetacarpal,
        XRHandJointID.LittleProximal,
        XRHandJointID.LittleIntermediate,
        XRHandJointID.LittleDistal,
        XRHandJointID.LittleTip
    };

    private static readonly XRHandJointID[][] Fingers =
    {
        new[] { XRHandJointID.IndexMetacarpal, XRHandJointID.IndexProximal, XRHandJointID.IndexIntermediate, XRHandJointID.IndexDistal, XRHandJointID.IndexTip },
        new[] { XRHandJointID.MiddleMetacarpal, XRHandJointID.MiddleProximal, XRHandJointID.MiddleIntermediate, XRHandJointID.MiddleDistal, XRHandJointID.MiddleTip },
        new[] { XRHandJointID.RingMetacarpal, XRHandJointID.RingProximal, XRHandJointID.RingIntermediate, XRHandJointID.RingDistal, XRHandJointID.RingTip },
        new[] { XRHandJointID.LittleMetacarpal, XRHandJointID.LittleProximal, XRHandJointID.LittleIntermediate, XRHandJointID.LittleDistal, XRHandJointID.LittleTip }
    };

    private static readonly Vector3[] fingerJoints = new Vector3[5];
    private static readonly StringBuilder keypointBuilder = new StringBuilder(2048);

    private static XRHandSubsystem subsystem;

    private static XRHandSubsystem Subsystem
    {
        get
        {
            if (subsystem == null || !subsystem.running)
            {
                var loader = XRGeneralSettings.Instance != null && XRGeneralSettings.Instance.Manager != null
                    ? XRGeneralSettings.Instance.Manager.activeLoader
                    : null;
                subsystem = loader != null ? loader.GetLoadedSubsystem<XRHandSubsystem>() : null;
            }
            return subsystem;
        }
    }

    public static bool IsTracked(bool left)
    {
        var s = Subsystem;
        if (s == null) return false;
        return (left ? s.leftHand : s.rightHand).isTracked;
    }

    public static bool TryGetClosure(bool left, float openDegrees, float closedDegrees, out float closure)
    {
        closure = 0f;
        var s = Subsystem;
        if (s == null) return false;
        XRHand hand = left ? s.leftHand : s.rightHand;
        if (!hand.isTracked) return false;

        float total = 0f;
        int count = 0;
        foreach (XRHandJointID[] finger in Fingers)
        {
            if (!TryGetFingerCurl(hand, finger, out float curl)) continue;
            total += Mathf.InverseLerp(openDegrees, closedDegrees, curl);
            count++;
        }

        if (count == 0) return false;
        closure = total / count;
        return true;
    }

    public static bool TryGetAverageCurl(bool left, out float averageDegrees)
    {
        averageDegrees = 0f;
        var s = Subsystem;
        if (s == null) return false;
        XRHand hand = left ? s.leftHand : s.rightHand;
        if (!hand.isTracked) return false;

        float total = 0f;
        int count = 0;
        foreach (XRHandJointID[] finger in Fingers)
        {
            if (!TryGetFingerCurl(hand, finger, out float curl)) continue;
            total += curl;
            count++;
        }

        if (count == 0) return false;
        averageDegrees = total / count;
        return true;
    }

    private static bool TryGetFingerCurl(XRHand hand, XRHandJointID[] joints, out float curl)
    {
        curl = 0f;
        for (int i = 0; i < joints.Length; i++)
        {
            if (!hand.GetJoint(joints[i]).TryGetPose(out Pose pose)) return false;
            fingerJoints[i] = pose.position;
        }

        for (int i = 1; i < joints.Length - 1; i++)
        {
            Vector3 previous = fingerJoints[i] - fingerJoints[i - 1];
            Vector3 next = fingerJoints[i + 1] - fingerJoints[i];
            curl += Vector3.Angle(previous, next);
        }
        return true;
    }

    public static bool TryBuildKeypointMessage(bool left, string marker, out string message)
    {
        message = null;
        var s = Subsystem;
        if (s == null) return false;
        XRHand hand = left ? s.leftHand : s.rightHand;
        if (!hand.isTracked) return false;

        keypointBuilder.Clear();
        keypointBuilder.Append(marker).Append(':');
        for (int i = 0; i < KeypointOrder.Length; i++)
        {
            Vector3 p = hand.GetJoint(KeypointOrder[i]).TryGetPose(out Pose pose) ? pose.position : Vector3.zero;
            if (i > 0) keypointBuilder.Append('|');
            keypointBuilder.Append(p.x.ToString(CultureInfo.InvariantCulture)).Append(',')
                           .Append(p.y.ToString(CultureInfo.InvariantCulture)).Append(',')
                           .Append(p.z.ToString(CultureInfo.InvariantCulture));
        }
        keypointBuilder.Append(':');
        message = keypointBuilder.ToString();
        return true;
    }

    public static bool IsSystemGestureActive(bool left)
    {
        MetaAimHand aim = left ? MetaAimHand.left : MetaAimHand.right;
        if (aim == null || !aim.added) return false;
        var flags = (MetaAimFlags)aim.aimFlags.ReadValue();
        return (flags & MetaAimFlags.SystemGesture) != 0;
    }

    public static bool IsMenuGestureHeld()
    {
        // Don't rely on the MetaAimFlags.IndexPinching flag here: the runtime stops reporting it
        // once SystemGesture takes over the pinch, so it never holds true for the gesture's
        // duration. Detect the pinch directly from the hand joints instead.
        if (IsSystemGestureActive(left: true) && IsPinching(left: true)) return true;
        return IsMenuPressed();
    }

    public static bool IsPinching(bool left, float thresholdMeters = 0.02f)
    {
        var s = Subsystem;
        if (s == null) return false;
        XRHand hand = left ? s.leftHand : s.rightHand;
        if (!hand.isTracked) return false;

        if (!hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out Pose thumbPose)) return false;
        if (!hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out Pose indexPose)) return false;

        return Vector3.Distance(thumbPose.position, indexPose.position) < thresholdMeters;
    }

    public static bool IsMenuPressed()
    {
        MetaAimHand aim = MetaAimHand.left;
        if (aim != null && aim.added)
        {
            var flags = (MetaAimFlags)aim.aimFlags.ReadValue();
            if ((flags & MetaAimFlags.MenuPressed) != 0) return true;
        }
        return OVRInput.Get(OVRInput.Button.Start, OVRInput.Controller.Hands);
    }
}
