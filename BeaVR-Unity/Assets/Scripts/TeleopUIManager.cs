using UnityEngine;
using UnityEngine.UI;

public class TeleopUIManager : MonoBehaviour
{
    [Header("Referencias UI")]
    public GameObject mainMenuCanvas;
    public GameObject streamDisplayCanvas;
    public RawImage streamBorder;

    [Header("Scripts a Controlar")]
    public NetworkManager netManager;
    public ControllerSender rightHandSender;
    public ControllerSender leftHandSender;
    public SimpleLaser laserScript;
    public GestureDetectorXR gestureScript;

    [Header("Configuración")]
    public float holdDuration = 1.0f;

    private float pressTime = 0.0f;
    private bool isInTeleopMode = false;
    private bool isGlobalPaused = false;

    void Start()
    {
        if (netManager == null) netManager = FindObjectOfType<NetworkManager>();

        if (gestureScript == null) gestureScript = FindObjectOfType<GestureDetectorXR>();

        if (streamBorder == null)
        {
            GameObject obj = GameObject.Find("ControlIndicatorRawImage");
            if (obj != null) streamBorder = obj.GetComponent<RawImage>();
        }

        var allSenders = FindObjectsOfType<ControllerSender>();
        foreach (var sender in allSenders)
        {
            if (sender.isLeftHand && leftHandSender == null) leftHandSender = sender;
            if (!sender.isLeftHand && rightHandSender == null) rightHandSender = sender;
        }

        if (laserScript == null)
        {
            var rAnchor = GameObject.Find("RightControllerAnchor");
            if (rAnchor) laserScript = rAnchor.GetComponent<SimpleLaser>();
        }
    }

    void Update()
    {
        if (isInTeleopMode)
        {
            HandleInput();
        }
    }

    void HandleInput()
    {
        if (OVRInput.GetDown(OVRInput.Button.Three, OVRInput.Controller.LTouch))
        {
            Debug.Log(">>> [MANAGER] Click X -> Alternar Pausa");
            TogglePause();
        }

        if (OVRInput.Get(OVRInput.RawButton.Start, OVRInput.Controller.LTouch))
        {
            pressTime += Time.deltaTime;

            if (pressTime >= holdDuration)
            {
                Debug.Log(">>> [MANAGER] Hold Hamburguesa -> SALIENDO");
                ReturnToMainMenu();
                pressTime = 0.0f;
            }
        }
        else
        {
            pressTime = 0.0f;
        }
    }

    public void StartTeleopSession()
    {
        Debug.Log(">>> [MANAGER] Iniciando sesión...");
        isInTeleopMode = true;

        if (mainMenuCanvas != null) mainMenuCanvas.SetActive(false);
        if (streamDisplayCanvas != null) streamDisplayCanvas.SetActive(true);

        if (laserScript != null)
        {
            laserScript.SetLaserActive(false);
            laserScript.enabled = false;
        }

        if (gestureScript != null) gestureScript.enabled = false;

        if (netManager != null) netManager.ConnectAllNetworkComponents();

        isGlobalPaused = false;
        UpdateLocalVisuals(true);
        SetHandState(true);
    }

    public void ReturnToMainMenu()
    {
        Debug.Log(">>> [MANAGER] Regresando al menú...");
        isInTeleopMode = false;

        SetHandState(false);

        if (netManager != null) netManager.DisconnectAllNetworkComponents();

        if (streamDisplayCanvas != null) streamDisplayCanvas.SetActive(false);
        if (mainMenuCanvas != null) mainMenuCanvas.SetActive(true);

        if (laserScript != null)
        {
            laserScript.enabled = true;
            laserScript.SetLaserActive(true);
        }

        if (gestureScript != null) gestureScript.enabled = true;
    }

    public void TogglePause()
    {
        isGlobalPaused = !isGlobalPaused;
        bool isActive = !isGlobalPaused;

        SetHandState(isActive);

        UpdateLocalVisuals(isActive);
    }

    void UpdateLocalVisuals(bool isActive)
    {
        if (streamBorder != null)
        {
            streamBorder.color = isActive ? Color.green : Color.red;
        }

        if (laserScript != null)
        {
            laserScript.enabled = !isActive;
            laserScript.SetLaserActive(!isActive);
        }
    }

    void SetHandState(bool isActive)
    {
        bool pausedState = !isActive;
        if (rightHandSender != null)
        {
            rightHandSender.enabled = true;
            rightHandSender.IsPaused = pausedState;
        }
        if (leftHandSender != null)
        {
            leftHandSender.enabled = true;
            leftHandSender.IsPaused = pausedState;
        }
    }
}