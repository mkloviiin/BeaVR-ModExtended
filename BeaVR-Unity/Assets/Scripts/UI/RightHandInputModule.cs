using UnityEngine.EventSystems;

public class RightHandInputModule : OVRInputModule
{
    protected override PointerEventData.FramePressState GetGazeButtonState()
    {
        bool pressed = OVRInput.GetDown(OVRInput.RawButton.A)
                       || OVRInput.GetDown(OVRInput.RawButton.RIndexTrigger)
                       || OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RHand);
        bool released = OVRInput.GetUp(OVRInput.RawButton.A)
                        || OVRInput.GetUp(OVRInput.RawButton.RIndexTrigger)
                        || OVRInput.GetUp(OVRInput.Button.One, OVRInput.Controller.RHand);

        if (pressed && released) return PointerEventData.FramePressState.PressedAndReleased;
        if (pressed) return PointerEventData.FramePressState.Pressed;
        if (released) return PointerEventData.FramePressState.Released;
        return PointerEventData.FramePressState.NotChanged;
    }
}
