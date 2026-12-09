using UnityEngine;

public class SimpleLaser : MonoBehaviour
{
    public LineRenderer lineRenderer;
    public Transform pointerOrigin;
    public float rayLength = 5.0f;

    void Update()
    {
        if (lineRenderer == null || !lineRenderer.enabled) return;

        Vector3 startPos = pointerOrigin != null ? pointerOrigin.position : transform.position;
        Vector3 direction = pointerOrigin != null ? pointerOrigin.forward : transform.forward;

        lineRenderer.SetPosition(0, startPos);

        RaycastHit hit;
        if (Physics.Raycast(startPos, direction, out hit, rayLength))
        {
            lineRenderer.SetPosition(1, hit.point);
        }
        else
        {
            lineRenderer.SetPosition(1, startPos + direction * rayLength);
        }
    }

    public void SetLaserActive(bool isActive)
    {
        if (lineRenderer != null)
        {
            lineRenderer.enabled = isActive;
        }
        this.enabled = isActive;
    }
}