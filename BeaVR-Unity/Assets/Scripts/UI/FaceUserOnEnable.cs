using UnityEngine;

public class FaceUserOnEnable : MonoBehaviour
{
    public float distance = 18f;
    public float heightOffset = -3f;

    private void OnEnable()
    {
        Transform head = FindHead();
        if (head == null) return;

        Vector3 forward = head.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        forward.Normalize();

        transform.position = head.position + forward * distance + Vector3.up * heightOffset;
        transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }

    private static Transform FindHead()
    {
        GameObject centerEye = GameObject.Find("CenterEyeAnchor");
        if (centerEye != null) return centerEye.transform;
        return Camera.main != null ? Camera.main.transform : null;
    }
}
