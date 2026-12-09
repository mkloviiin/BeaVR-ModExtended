using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class TeleopSessionManager : MonoBehaviour
{
    [Header("Referencias de UI")]
    public GameObject mainMenuCanvas;
    public GameObject streamDisplayCanvas;
    public RawImage streamBorder;

    [Header("Referencias de Scripts")]
    public NetworkManager netManager;
    public ControllerSender leftSender;
    public ControllerSender rightSender;
    public HeadTrackingSender headSender;
    public GestureDetectorXR gestureDetector;
    public SimpleLaser pointerLaser;

    [Header("Configuraci�n de Input (Bot�n X)")]
    public float holdTimeForExit = 1.5f;

    private bool isInTeleop = false;
    private bool isPaused = false;
    private float xButtonTimer = 0.0f;
    private bool xButtonActionHandled = false;

    void Start()
    {
        if (netManager == null) netManager = FindObjectOfType<NetworkManager>();
        if (gestureDetector == null) gestureDetector = FindObjectOfType<GestureDetectorXR>();
        if (headSender == null) headSender = FindObjectOfType<HeadTrackingSender>();

        if (streamBorder == null && streamDisplayCanvas != null)
            streamBorder = streamDisplayCanvas.GetComponentInChildren<RawImage>();

        ShowMainMenu();
    }

    void Update()
    {
        if (!isInTeleop) return;

        HandleXButtonInput();
    }

    void HandleXButtonInput()
    {
        bool isPressingX = OVRInput.Get(OVRInput.RawButton.X) || OVRInput.Get(OVRInput.Button.Three, OVRInput.Controller.LTouch);

        if (isPressingX) Debug.Log(">>> [Input Detectado] Bot�n X presionado...");

        if (isPressingX)
        {
            xButtonTimer += Time.deltaTime;

            if (xButtonTimer >= holdTimeForExit && !xButtonActionHandled)
            {
                Debug.Log(">>> [ACCI�N] Hold Largo -> SALIENDO AL MEN�");
                ExitTeleopSession();
                xButtonActionHandled = true;

                OVRInput.SetControllerVibration(1, 1, OVRInput.Controller.LTouch);
                StartCoroutine(StopVibration(0.5f));
            }
        }
        else
        {
            if (xButtonTimer > 0)
            {
                if (xButtonTimer < holdTimeForExit && !xButtonActionHandled)
                {
                    Debug.Log(">>> [ACCI�N] Toque Corto -> PAUSAR/REANUDAR");
                    TogglePause();
                }

                xButtonTimer = 0f;
                xButtonActionHandled = false;
            }
        }
    }

    IEnumerator StopVibration(float delay)
    {
        yield return new WaitForSeconds(delay);
        OVRInput.SetControllerVibration(0, 0, OVRInput.Controller.LTouch);
    }

    public void StartTeleopSession()
    {
        Debug.Log(">>> Iniciando Sesi�n de Teleoperaci�n");
        isInTeleop = true;
        isPaused = false;

        if (mainMenuCanvas) mainMenuCanvas.SetActive(false);
        if (streamDisplayCanvas) streamDisplayCanvas.SetActive(true);

        if (gestureDetector) gestureDetector.enabled = false;

        ControlLaser(false);

        if (netManager) netManager.ConnectAllNetworkComponents();

        UpdateTeleopState();
    }

    public void ExitTeleopSession()
    {
        Debug.Log(">>> Regresando al Men� Principal");
        isInTeleop = false;

        if (leftSender) leftSender.IsPaused = true;
        if (rightSender) rightSender.IsPaused = true;
        if (headSender) headSender.IsPaused = true;

        if (netManager) netManager.DisconnectAllNetworkComponents();

        if (gestureDetector) gestureDetector.enabled = true;

        ShowMainMenu();
    }

    private void TogglePause()
    {
        isPaused = !isPaused;
        UpdateTeleopState();
    }

    private void UpdateTeleopState()
    {
        if (leftSender) leftSender.IsPaused = isPaused;
        if (rightSender) rightSender.IsPaused = isPaused;
        if (headSender) headSender.IsPaused = isPaused;

        if (streamBorder != null)
        {
            streamBorder.color = isPaused ? Color.red : Color.green;
        }

    }
    private void ControlLaser(bool state)
    {
        if (pointerLaser != null)
        {
            pointerLaser.enabled = state;

            pointerLaser.SetLaserActive(state);
        }
    }

    private void ShowMainMenu()
    {
        if (streamDisplayCanvas) streamDisplayCanvas.SetActive(false);
        if (mainMenuCanvas) mainMenuCanvas.SetActive(true);

        ControlLaser(true);
    }
}