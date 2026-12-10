using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;

public class TeleopSessionManager : MonoBehaviour
{
    [Header("UI")]
    public GameObject mainMenuCanvas;
    public GameObject streamDisplayCanvas;
    public RawImage streamBorder;

    [Header("Scripts")]
    public NetworkManager netManager;
    public ControllerSender leftSender;
    public ControllerSender rightSender;
    public HeadTrackingSender headSender;
    public GestureDetectorXR gestureDetector;
    public SimpleLaser pointerLaser;

    [Header("Pause and exit (X button or menu gesture)")]
    public float holdTimeForExit = 1.5f;

    [Tooltip("Seconds the other input type must be detected before the session pauses.")]
    public float inputSwitchSeconds = 0.3f;

    [Header("Network")]
    [Tooltip("Seconds after startup before the sockets are created, so the server receives the paused state from the menu.")]
    public float initialConnectDelay = 2f;

    private bool isInTeleop = false;
    private bool isPaused = false;
    private float holdTimer = 0.0f;
    private bool holdActionHandled = false;
    private bool waitForRelease = false;
    private float switchedTime = 0f;

    private ActiveInput activeInput = ActiveInput.Controllers;
    private NetworkConfiguration profile;
    private static readonly Color ExitNormalColor = new Color(0.75f, 0.15f, 0.15f, 0.9f);
    private static readonly Color ExitHoverColor = new Color(1f, 0.35f, 0.35f, 1f);

    private Button exitButton;
    private Image exitImage;
    private RectTransform pointerDot;
    private Transform rayOrigin;
    private bool clickWasDown;
    private RectTransform videoRect;
    private RectTransform graphRect;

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

        var inputModule = FindObjectOfType<OVRInputModule>();
        if (inputModule != null && inputModule.rayTransform != null) rayOrigin = inputModule.rayTransform;
        else if (pointerLaser != null) rayOrigin = pointerLaser.transform;

        if (streamDisplayCanvas != null)
        {
            var video = streamDisplayCanvas.GetComponent<CameraOneStreamer>();
            if (video != null && video.image != null) videoRect = video.image.rectTransform;
            var graph = streamDisplayCanvas.GetComponent<GraphStream>();
            if (graph != null && graph.image != null) graphRect = graph.image.rectTransform;
        }

        CreateExitButton();
        ShowMainMenu();
        StartCoroutine(InitialConnect());
    }

    // Fallback exit for hand tracking: the menu-gesture hold is unreliable (see issue #2),
    // so show a clickable button on the stream panel whenever the session is paused.
    private void CreateExitButton()
    {
        if (streamDisplayCanvas == null) return;

        // The UI input module (OVRInputModule) only hits canvases with an OVRRaycaster;
        // the stream canvas only had a plain GraphicRaycaster, so its buttons were unclickable.
        if (streamDisplayCanvas.GetComponent<OVRRaycaster>() == null)
            streamDisplayCanvas.AddComponent<OVRRaycaster>();

        var go = new GameObject("ExitToMenuButton", typeof(RectTransform));
        go.transform.SetParent(streamDisplayCanvas.transform, false);
        go.layer = streamDisplayCanvas.layer;

        var rect = (RectTransform)go.transform;
        // Siblings (video image/border/graph inset) are centered-anchor with their own
        // 0.1 local scale to compensate for large sizeDelta values; match that convention
        // so our raw-unit position (below the ~750x510 border) lines up with theirs.
        rect.localScale = new Vector3(0.1f, 0.1f, 1f);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        // anchoredPosition is in the parent's (unscaled) local units, same as the border's
        // sizeDelta (750x510) BEFORE its own 0.1 scale is applied -- so the border's actual
        // rendered half-extents here are 37.5 x 25.5, not 375 x 255. Keep this inside that.
        rect.anchoredPosition = new Vector2(0f, -17f);
        rect.sizeDelta = new Vector2(300f, 90f);

        exitImage = go.AddComponent<Image>();
        exitImage.color = ExitNormalColor;

        exitButton = go.AddComponent<Button>();
        exitButton.targetGraphic = exitImage;
        exitButton.onClick.AddListener(OnExitButton);

        var textGO = new GameObject("Label", typeof(RectTransform));
        textGO.transform.SetParent(go.transform, false);
        textGO.layer = go.layer;
        var textRect = (RectTransform)textGO.transform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        var text = textGO.AddComponent<TextMeshProUGUI>();
        text.text = "Exit to menu";
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 8f;
        text.fontSizeMax = 22f;
        text.margin = new Vector4(12f, 8f, 12f, 8f);
        text.color = Color.white;
        text.raycastTarget = false;

        exitButton.gameObject.SetActive(false);

        CreatePointerDot();
    }

    // White dot showing where the right-hand ray hits the stream panel while paused,
    // so it is clear when the ray is over the exit button.
    private void CreatePointerDot()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        float radius = size * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
            float alpha = Mathf.Clamp01(radius - d);  // 1px anti-aliased edge
            texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }
        texture.Apply();

        var go = new GameObject("PointerDot", typeof(RectTransform));
        go.transform.SetParent(streamDisplayCanvas.transform, false);
        go.layer = streamDisplayCanvas.layer;
        go.transform.SetAsLastSibling();  // drawn on top of the button

        pointerDot = (RectTransform)go.transform;
        pointerDot.localScale = new Vector3(0.1f, 0.1f, 1f);
        pointerDot.anchorMin = pointerDot.anchorMax = pointerDot.pivot = new Vector2(0.5f, 0.5f);
        pointerDot.sizeDelta = new Vector2(15f, 15f);

        var image = go.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;

        go.SetActive(false);
    }

    private void OnExitButton()
    {
        if (isInTeleop) ExitTeleopSession();
    }

    void LateUpdate()
    {
        if (!isInTeleop) return;
        LayoutGraphInset();
        if (isPaused) UpdateExitButtonPointer();
    }

    // Keeps the graph inset in the main video's top-left corner. Done in code because the
    // video's height follows the stream's aspect ratio (CameraOneStreamer.FitToAspect).
    // Only the position is set here: the inset's size is its Width/Height in the Inspector.
    private void LayoutGraphInset()
    {
        if (videoRect == null || graphRect == null) return;

        Vector2 videoHalf = Vector2.Scale(videoRect.sizeDelta, videoRect.localScale) * 0.5f;
        Vector2 insetHalf = Vector2.Scale(graphRect.rect.size, graphRect.localScale) * 0.5f;
        float margin = Mathf.Min(insetHalf.x, insetHalf.y) * 0.16f;

        graphRect.anchorMin = graphRect.anchorMax = graphRect.pivot = new Vector2(0.5f, 0.5f);

        Vector3 c = videoRect.anchoredPosition3D;
        graphRect.anchoredPosition3D = new Vector3(
            c.x - videoHalf.x + margin + insetHalf.x,
            c.y + videoHalf.y - margin - insetHalf.y,
            c.z);
    }

    // Clicks the exit button directly with the right-hand ray (the same transform the laser
    // is drawn from) instead of relying on the EventSystem, which did not register clicks
    // on the stream canvas.
    private void UpdateExitButtonPointer()
    {
        if (exitButton == null || !exitButton.gameObject.activeInHierarchy || rayOrigin == null) return;

        bool down = OVRInput.Get(OVRInput.RawButton.A)
                    || OVRInput.Get(OVRInput.RawButton.RIndexTrigger)
                    || OVRInput.Get(OVRInput.Button.One, OVRInput.Controller.RHand)
                    || HandInput.IsPinching(left: false);
        bool pressed = down && !clickWasDown;
        clickWasDown = down;

        var rect = (RectTransform)exitButton.transform;
        var ray = new Ray(rayOrigin.position, rayOrigin.forward);
        bool hover = false;
        bool hitPanel = new Plane(rect.forward, rect.position).Raycast(ray, out float distance);
        if (hitPanel)
        {
            Vector3 hit = ray.GetPoint(distance);
            hover = rect.rect.Contains(rect.InverseTransformPoint(hit));

            if (pointerDot != null)
            {
                // The button sits on the canvas plane (z = 0); draw the dot slightly in front of it.
                Vector3 local = streamDisplayCanvas.transform.InverseTransformPoint(hit);
                pointerDot.localPosition = new Vector3(local.x, local.y, local.z - 0.5f);
            }

            // The panel is ~50 m away but the laser is only a few meters long; seen from the
            // eyes (above the hand) the dot then looks far above the laser tip. Extend the line
            // to the hit point so both read as one ray. Runs after SimpleLaser.Update.
            if (pointerLaser != null && pointerLaser.lineRenderer != null && pointerLaser.lineRenderer.enabled)
                pointerLaser.lineRenderer.SetPosition(1, hit);
        }
        }
        if (pointerDot != null && pointerDot.gameObject.activeSelf != hitPanel)
            pointerDot.gameObject.SetActive(hitPanel);

        exitImage.color = hover ? ExitHoverColor : ExitNormalColor;

        if (hover && pressed) ExitTeleopSession();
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

        bool hands = activeInput == ActiveInput.Hands;
        HandlePauseButton(hands ? HandInput.IsMenuGestureHeld() : IsXPressed(), !hands);

        if (isPaused) return;

        if (hands && IsTrackingLost())
        {
            Debug.LogWarning("TeleopSessionManager: hand tracking lost, pausing");
            SetPaused(true);
        }
        else if (InputSwitched())
        {
            Debug.LogWarning($"TeleopSessionManager: input changed from {activeInput}, pausing");
            SetPaused(true);
        }
    }

    static bool IsXPressed()
    {
        return OVRInput.Get(OVRInput.RawButton.X) || OVRInput.Get(OVRInput.Button.Three, OVRInput.Controller.LTouch);
    }

    void HandlePauseButton(bool pressed, bool vibrate)
    {
        if (waitForRelease)
        {
            if (!pressed) waitForRelease = false;
            return;
        }

        if (pressed)
        {
            holdTimer += Time.deltaTime;

            if (holdTimer >= holdTimeForExit && !holdActionHandled)
            {
                holdActionHandled = true;
                ExitTeleopSession();

                if (vibrate)
                {
                    OVRInput.SetControllerVibration(1, 1, OVRInput.Controller.LTouch);
                    StartCoroutine(StopVibration(0.5f));
                }
            }
        }
        else if (holdTimer > 0)
        {
            if (holdTimer < holdTimeForExit && !holdActionHandled)
                TogglePause();

            holdTimer = 0f;
            holdActionHandled = false;
        }
    }

    bool InputSwitched()
    {
        OVRInput.Controller active = OVRInput.GetActiveController();
        bool hands = (active & OVRInput.Controller.Hands) != 0;
        bool touch = (active & OVRInput.Controller.Touch) != 0;
        bool switched = activeInput == ActiveInput.Hands ? touch : hands && !touch;

        switchedTime = switched ? switchedTime + Time.unscaledDeltaTime : 0f;
        return switchedTime >= inputSwitchSeconds;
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
        holdTimer = 0f;
        holdActionHandled = false;
        switchedTime = 0f;
        waitForRelease = activeInput == ActiveInput.Hands ? HandInput.IsMenuGestureHeld() : IsXPressed();

        if (mainMenuCanvas) mainMenuCanvas.SetActive(false);
        if (streamDisplayCanvas) streamDisplayCanvas.SetActive(true);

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

        ShowMainMenu();
    }

    private void TogglePause()
    {
        SetPaused(!isPaused);
    }

    private void SetPaused(bool paused)
    {
        isPaused = paused;
        switchedTime = 0f;
        UpdateTeleopState();
    }

    private void UpdateTeleopState()
    {
        if (leftSender) leftSender.IsPaused = isPaused;
        if (rightSender) rightSender.IsPaused = isPaused;
        if (headSender) headSender.IsPaused = isPaused;

        if (streamBorder != null)
            streamBorder.color = isPaused ? Color.red : Color.green;

        // Paused: enable the ray pointer so the exit button can be clicked with hand tracking
        // (the system-gesture hold is unreliable, see issue #2) or with a controller.
        ControlLaser(isPaused);
        if (exitButton != null) exitButton.gameObject.SetActive(isPaused);
        if (pointerDot != null && !isPaused) pointerDot.gameObject.SetActive(false);
        // Require a fresh press after pausing, so a pinch/trigger held at that moment doesn't click.
        clickWasDown = true;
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
