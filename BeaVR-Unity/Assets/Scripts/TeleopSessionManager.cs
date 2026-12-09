using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class TeleopSessionManager : MonoBehaviour
{
    [Header("UI")]
    public GameObject mainMenuCanvas;
    public GameObject streamDisplayCanvas;
    public RawImage streamBorder;
    [Tooltip("Shown while paused in hand tracking mode (Resume / Return to menu).")]
    public GameObject pauseCanvas;

    [Header("Scripts")]
    public NetworkManager netManager;
    public ControllerSender leftSender;
    public ControllerSender rightSender;
    public HeadTrackingSender headSender;
    public GestureDetectorXR gestureDetector;
    public SimpleLaser pointerLaser;

    [Header("Controller input (X button)")]
    public float holdTimeForExit = 1.5f;

    [Header("Network")]
    [Tooltip("Seconds after startup before the sockets are created, so the server receives the paused state from the menu.")]
    public float initialConnectDelay = 2f;

    private bool isInTeleop = false;
    private bool isPaused = false;
    private float xButtonTimer = 0.0f;
    private bool xButtonActionHandled = false;
    private bool menuGestureWasPressed = false;

    private ActiveInput activeInput = ActiveInput.Controllers;
    private NetworkConfiguration profile;

    public bool IsInTeleop => isInTeleop;
    public bool IsPaused => isPaused;
    public ActiveInput CurrentInput => activeInput;

    void Start()
    {
        if (netManager == null) netManager = FindObjectOfType<NetworkManager>();
        if (gestureDetector == null) gestureDetector = FindObjectOfType<GestureDetectorXR>();
        if (headSender == null) headSender = FindObjectOfType<HeadTrackingSender>();

        if (leftSender == null || rightSender == null)
        {
            foreach (var sender in FindObjectsOfType<ControllerSender>())
            {
                if (sender.isLeftHand && leftSender == null) leftSender = sender;
                if (!sender.isLeftHand && rightSender == null) rightSender = sender;
            }
        }

        if (streamBorder == null && streamDisplayCanvas != null)
            streamBorder = streamDisplayCanvas.GetComponentInChildren<RawImage>();

        if (gestureDetector != null) gestureDetector.enabled = false;

        ShowMainMenu();
        StartCoroutine(InitialConnect());
    }

    IEnumerator InitialConnect()
    {
        yield return new WaitForSeconds(initialConnectDelay);
        if (!isInTeleop && HasIP())
            NetMQController.Instance.CreateStandardSockets();
    }

    void Update()
    {
        if (!isInTeleop) return;

        if (activeInput == ActiveInput.Hands)
            HandleHandInput();
        else
            HandleXButtonInput();
    }

    void HandleXButtonInput()
    {
        bool isPressingX = OVRInput.Get(OVRInput.RawButton.X) || OVRInput.Get(OVRInput.Button.Three, OVRInput.Controller.LTouch);

        if (isPressingX)
        {
            xButtonTimer += Time.deltaTime;

            if (xButtonTimer >= holdTimeForExit && !xButtonActionHandled)
            {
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
                    TogglePause();

                xButtonTimer = 0f;
                xButtonActionHandled = false;
            }
        }
    }

    void HandleHandInput()
    {
        bool menuPressed = HandInput.IsMenuPressed();
        if (menuPressed && !menuGestureWasPressed)
            TogglePause();
        menuGestureWasPressed = menuPressed;

        if (!isPaused && IsTrackingLost())
        {
            Debug.LogWarning("TeleopSessionManager: hand tracking lost, pausing");
            SetPaused(true);
        }
    }

    bool IsTrackingLost()
    {
        bool usesRight = profile == null || profile.UsesRightArm;
        bool usesLeft = profile == null || profile.UsesLeftArm;
        return (usesRight && rightSender != null && rightSender.TrackingLost)
            || (usesLeft && leftSender != null && leftSender.TrackingLost);
    }

    IEnumerator StopVibration(float delay)
    {
        yield return new WaitForSeconds(delay);
        OVRInput.SetControllerVibration(0, 0, OVRInput.Controller.LTouch);
    }

    public void StartTeleopSession()
    {
        profile = RobotProfiles.GetActiveConfiguration();
        activeInput = InputMode.Resolve();
        Debug.Log($"TeleopSessionManager: starting session with {activeInput} (preference {InputMode.Preference}, profile '{RobotProfiles.ActiveName}', arms {profile.arms})");

        if (leftSender) leftSender.Configure(activeInput, profile);
        if (rightSender) rightSender.Configure(activeInput, profile);

        isInTeleop = true;
        isPaused = false;
        menuGestureWasPressed = HandInput.IsMenuPressed();

        if (mainMenuCanvas) mainMenuCanvas.SetActive(false);
        if (streamDisplayCanvas) streamDisplayCanvas.SetActive(true);

        ControlLaser(false);

        ConnectSockets();
        if (netManager) netManager.ConnectAllNetworkComponents();

        UpdateTeleopState();
    }

    public void ExitTeleopSession()
    {
        isInTeleop = false;
        isPaused = true;

        if (leftSender) leftSender.IsPaused = true;
        if (rightSender) rightSender.IsPaused = true;
        if (headSender) headSender.IsPaused = true;

        if (netManager) netManager.DisconnectAllNetworkComponents();

        if (pauseCanvas) pauseCanvas.SetActive(false);
        ShowMainMenu();
    }

    public void ResumeSession()
    {
        if (isInTeleop) SetPaused(false);
    }

    private void TogglePause()
    {
        SetPaused(!isPaused);
    }

    private void SetPaused(bool paused)
    {
        isPaused = paused;
        UpdateTeleopState();
    }

    private void UpdateTeleopState()
    {
        if (leftSender) leftSender.IsPaused = isPaused;
        if (rightSender) rightSender.IsPaused = isPaused;
        if (headSender) headSender.IsPaused = isPaused;

        if (streamBorder != null)
            streamBorder.color = isPaused ? Color.red : Color.green;

        if (pauseCanvas)
            pauseCanvas.SetActive(isInTeleop && isPaused && activeInput == ActiveInput.Hands);
    }

    private void ConnectSockets()
    {
        if (netManager == null || !HasIP()) return;

        NetMQController.Instance.Connect(
            netManager.netConfig.IPAddress,
            netManager.getRightKeypointAddress(),
            netManager.getLeftKeypointAddress(),
            netManager.getResolutionAddress(),
            netManager.getPauseAddress());
    }

    private bool HasIP()
    {
        string ip = PlayerPrefs.GetString(SaveAndReturnIP.PlayerPrefsKey, string.Empty);
        return !string.IsNullOrEmpty(ip) && ip != "undefined";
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
