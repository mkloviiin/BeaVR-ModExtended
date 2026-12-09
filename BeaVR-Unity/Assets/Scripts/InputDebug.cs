using UnityEngine;

public class InputDebug : MonoBehaviour
{
    void Update()
    {
        if (OVRInput.GetDown(OVRInput.Button.Three))
            Debug.LogError(">>> [TEST] ¡Botón X detectado!");

        if (OVRInput.GetDown(OVRInput.Button.Start))
            Debug.LogError(">>> [TEST] ¡Botón MENÚ detectado!");

        if (OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger) > 0.5f)
            Debug.Log(">>> [TEST] Gatillo presionado");
    }
}