# BeaVR-ModExtended - Unity Project

**Unity 6000.2.2f1** | **Meta XR SDK 78** | **OpenXR** | **NetMQ**

Technical notes for working on the Unity project. For controls, the network protocol and general usage, see the [main README](../README.md).

---

## Project structure

```
Assets/
├── Scenes/
│   ├── MainScene.unity                  # The app (only scene in the build)
│   └── HandsDemoScene.unity             # Hand tracking demo from the original project
├── Scripts/
│   ├── ControllerSender.cs              # Pose + triggers/buttons (controllers) or closure/keypoints (hands)
│   ├── TeleopSessionManager.cs          # Session, input mode lock, pause (X / menu gesture), sockets
│   ├── NetworkManager.cs                # Network.json + address building
│   ├── GraphStream.cs                   # Incoming graph stream
│   ├── SimpleLaser.cs                   # Menu laser pointer
│   ├── NetworkKeepAlive.cs              # Not used in MainScene
│   ├── TeleopUIManager.cs               # Not used in MainScene (older session manager)
│   ├── Network/
│   │   ├── NetMQController.cs           # Socket creation, sending, reconnection
│   │   └── HeadTrackingSender.cs        # Headset rotation
│   ├── Camera Stream Scripts/
│   │   ├── CameraOneStreamer.cs         # Camera display (mono / stereo)
│   │   └── JpegStreamReceiver.cs        # Background JPEG receiver (keeps newest frame)
│   ├── Gesture Detection/
│   │   └── GestureDetectorXR.cs         # Original hand tracking input (kept, disabled at startup)
│   ├── Input/
│   │   ├── InputMode.cs                 # Auto / Controllers / Hands preference and resolution
│   │   └── HandInput.cs                 # XR Hands: hand closure, keypoints, menu gesture
│   ├── Settings/
│   │   ├── RobotProfiles.cs             # Profile store: load, save, create, duplicate, rename, delete
│   │   ├── MotionScale.cs               # Motion scale of the active profile
│   │   ├── SettingsPanel.cs             # Tabbed settings (Robot, Input, Video, Network), hand calibration
│   │   ├── VideoPreview.cs              # Stereo reference image showing the video settings
│   │   └── ProfileSummaryLabel.cs       # "Robot profile: X" label in the main menu
│   ├── Editor/
│   │   ├── MenuBuilder.cs               # Menu BeaVR > Build Menus
│   │   └── ThemeBuilder.cs              # Menu BeaVR > Apply Theme (colors, font, main menu layout)
│   └── UI/                              # IP input, canvas switching, toasts, slider, segmented control, right-hand UI input module
├── Resources/
│   ├── Configurations/Network.json      # Ports (IP is set in the app)
│   └── Shaders/StereoImage.shader       # Shows a different texture to each eye
└── Packages/                            # NuGet: NetMQ, AsyncIO, NaCl.Net, ...
```

---

## Scene layout (MainScene)

| GameObject | Components | Role |
|------------|------------|------|
| `[BuildingBlock] Camera Rig` | `HeadTrackingSender` | Meta camera rig; sends headset rotation |
| `.../RightHandAnchor` | `SimpleLaser` | Laser pointer for the menus |
| `.../CenterEyeAnchor/StreamDisplayCanvas` | `CameraOneStreamer`, `GraphStream` | Video shown during the session |
| `NetworkConfigsLoader` | `NetworkManager` | Loads ports, connects/disconnects everything |
| `NetworkConfigsLoader/Sender_Right` | `ControllerSender` (`isLeftHand = false`) | Right controller |
| `NetworkConfigsLoader/Sender_Left` | `ControllerSender` (`isLeftHand = true`) | Left controller |
| `TeleopSessionManager` | `TeleopSessionManager` | Session state and X button |
| `GestureDetector` | `GestureDetectorXR` | Original gesture input; `TeleopSessionManager` disables it at startup |
| `MainMenu` | `StartTeleop`, `CanvasSwitch`, ... | Start button, IP button, hand multiplier slider |
| `IPChangeCanvas` | `IPFieldManager`, `SaveAndReturnIP`, `ToastManager` | IP entry with validation |
| `SettingsCanvas` | `SettingsPanel` | Tabbed settings editor for the active profile (built with the editor menu) |
| `[BuildingBlock] Passthrough` | - | Passthrough background |

`NetMQController` is not in the scene: it is a singleton created on first access (`NetMQController.Instance`) and marked `DontDestroyOnLoad`.

---

## Data flow

```
Start Teleop button
      │
      ▼
TeleopSessionManager.StartTeleopSession()
      ├── hides MainMenu, shows StreamDisplayCanvas
      ├── disables GestureDetectorXR and the laser
      ├── NetworkManager.ConnectAllNetworkComponents()
      │        └── NetMQController creates the PUSH sockets
      └── unpauses the senders

Every frame (while not paused):
  ControllerSender (R/L) ──► RightHandPose / LeftHandPose / Buttons ──┐
  HeadTrackingSender      ──► Head                                    ├──► NetMQController ──► server
  ControllerSender (R)    ──► Pause (High/Low, also while paused)   ──┘

  server ──► SUB sockets ──► CameraOneStreamer / GraphStream ──► textures on StreamDisplayCanvas

X short press ──► TeleopSessionManager.TogglePause()  (border green/red)
X hold 1.5 s  ──► TeleopSessionManager.ExitTeleopSession()
```

---

## Configuration

**Profiles:** every profile is a JSON file in `Application.persistentDataPath/profiles/` (a serialized `NetworkConfiguration`, defined in `NetworkManager.cs`). The first run creates `Default.json` from `Assets/Resources/Configurations/Network.json`; keys missing from a file take the values of `Network.json`, so new fields can be added without breaking old profiles. `RobotProfiles.Active` is the live, editable configuration; call `RobotProfiles.Save()` after changing it, which writes the file and raises `RobotProfiles.Changed`. `GetActiveConfiguration()` returns a copy. `NetworkManager` reloads on `Changed`; `NetMQController` reads the ports every time it creates the sockets (session start). `CameraOneStreamer` reads the video fields every frame and `ControllerSender.Configure()` reads the hand fields at session start.

To add a setting: add a field with a default value to `NetworkConfiguration`, read it where needed, and add a control to `SettingsPanel` plus its layout in `MenuBuilder.BuildSettings()`. A new port only needs an entry in `RobotProfiles.Ports` to appear in the Network tab.

**Settings panel:** if `SettingsCanvas` is missing from the scene, run **BeaVR > Build Menus** with `MainScene` open and save the scene. It clones `IPChangeCanvas` (so it keeps the ray interaction setup), builds the four tabs (`SegmentedControl` for option groups, cloned slider and input field templates), adds a **Settings** button to the main menu, and replaces the static port texts of the main menu with the active profile name. It removes the old `PauseCanvas` if present, replaces the `OVRInputModule` of the `EventSystem` with `RightHandInputModule` (same settings; UI clicks only from the right A button, right trigger or right hand pinch, because `OVRInput.Button.One` on the active controller also maps to X or the left pinch when only the left side is active), then applies the theme. It also raises the maximum length of the hand ray (the `Template_HandRayInteractor` instance, `_maxRayLength`) from 20 m to 40 m, because the menus are 18 m away and the corners of the settings panel were out of reach. Other ray interactors keep their prefab value, so they stay out of reach of the menus. The icons of the Robot tab are generated into `Assets/Icons/Settings/` by `IconFactory` the first time. Running it again rebuilds the panel.

**Theme:** **BeaVR > Apply Theme** restyles `MainMenu`, `IPChangeCanvas`, `SettingsCanvas` and `MenuButtonCanvas`: rounded panels and buttons (built-in `UISprite`), Roboto Bold for all text, hover/pressed colors, slider colors, and the main menu layout (logo, title, primary Start button, status lines). Colors are constants at the top of `ThemeBuilder.cs` (accent `#3A86FF`). Buttons named `StartButton`, `Resume` or `SaveAndReturn` use the accent color. It is safe to run again after editing the colors.

**Motion scale:** `ControllerSender` sends `anchorOut + (current - anchorIn) * MotionScale.Value`. Both anchors reset to the current position when the sender is unpaused (session start or resume), so 1.0x is identical to the raw pose. If the scale changes mid-session, it re-anchors at the last sent position to avoid a jump.

**IP:** keep `"IPAddress": "undefined"` in the repo; the real IP is entered in the app and stored in `PlayerPrefs`.

**Tunable values in the Inspector:**

| Component | Field | Default |
|-----------|-------|---------|
| `TeleopSessionManager` | `holdTimeForExit` | 1.5 s |
| `CameraOneStreamer` | `stereoConvergence` | 0 (shift of each eye's image) |
| `CameraOneStreamer` | `stereoTimeout` | 1 s |
| `CameraOneStreamer` | `logStats` | on |
| `ControllerSender` | `controllerAnchor` | Controller anchor of the camera rig |
| `HeadTrackingSender` | `headCamera` | `CenterEyeAnchor` |

---

## Input modes

`TeleopSessionManager.StartTeleopSession()` resolves the input once with `InputMode.Resolve()` (preference from Settings; `Auto` uses `OVRInput.GetActiveController()`) and calls `ControllerSender.Configure()` on both senders. The mode stays fixed until the session ends.

| | Controllers | Hands |
|---|---|---|
| Pose source | `controllerAnchor` | `handAnchor` (defaults to the parent `*HandAnchor`) with `handRotationOffset` |
| Grasp | `INDEX_<side>` from the index trigger | `INDEX_<side>` from finger flexion |
| Other inputs | Grip, A/B/Y, thumbstick click | - |
| Pause / exit | X short / X hold | Menu gesture short / hold |
| Safety | Auto-pause if the controllers are put down | Auto-pause if a used hand loses tracking (`trackingLossSeconds`) or the controllers are picked up |

**Hand closure:** for index, middle, ring and little fingers, `HandInput` adds the angles between consecutive bones (metacarpal -> tip) and maps the sum from `openCurlDegrees` (30) to `closedCurlDegrees` (200) to 0-1, then averages the four fingers. Tune both values on the `ControllerSender` components if your open hand does not reach 0 or your fist does not reach 1.

**Hand pose orientation:** the hand anchor orientation can differ from the controller orientation the server was written for. If the robot wrist is rotated in hand mode, adjust `handRotationOffset` (Euler degrees) on each `ControllerSender`.

**Joint data:** XR Hands (`XRHandSubsystem`, OpenXR Hand Tracking feature). The menu gesture and system-gesture state come from `MetaAimHand` (Meta Hand Tracking Aim feature), with `OVRInput.Button.Start` as fallback.

**Sockets:** `GestureDetectorXR` used to create the sockets and also reacted to pinches in the main menu (sending `Pause: High` and keypoints outside a session). It is now disabled at startup; `TeleopSessionManager` creates the sockets 2 s after startup (so the server receives `Pause: Low` from the menu) and recreates them at every session start with the active profile.

---

## Video pipeline

```
server PUB (10505 / 10506)
      │  multipart [topic, jpeg]
      ▼
JpegStreamReceiver (background thread, one per stream)
      │  drains the socket and keeps only the newest frame
      ▼
CameraOneStreamer.Update (main thread)
      │  decodes only when a new frame arrived (Texture2D.LoadImage)
      ▼
RawImage on StreamDisplayCanvas
      ├── mono:   default UI material, left texture
      └── stereo: BeaVR/UI/StereoImage, left texture -> left eye, right texture -> right eye
```

The profile's `videoMode` decides the display: `auto` enables stereo while right-eye frames keep arriving (`stereoTimeout`, default 1 s), `mono` does not open the right-eye socket, and `stereo` never falls back. `stereoConvergence` (-1..1) is scaled by `maxConvergence` and passed to the shader, and `panelScale` scales `StreamDisplayCanvas`. Every 5 s `CameraOneStreamer` logs received fps, skipped frames and average decode time (`logStats`); with `showStats` the same line is shown over the image, updated every second.

**Outgoing queues:** pose, head and pause channels keep at most 2 pending messages (`SendHighWatermark = 2`) so the robot always gets the newest pose instead of a backlog. `Buttons` and `Resolution` keep up to 100 so no press/release event is lost. Sending never blocks the main thread.

---

## Adding a new message

1. Add the port to `Network.json`, to `NetworkConfiguration` and to `RobotProfiles.Ports` (so it is editable in Settings).
2. Create the socket in `NetMQController.CreateStandardSockets()` (and in `ReconnectSocket()`).
3. Send from any script with `NetMQController.Instance.SendMessage("<SocketName>", data)`.
4. Bind a PULL socket on the same port on the server.

Use `CultureInfo.InvariantCulture` when formatting numbers, otherwise devices with a Spanish locale send `0,75` instead of `0.75`.

---

## Building for Quest

| Setting | Value |
|---------|-------|
| Platform | Android |
| Scripting Backend | IL2CPP |
| Architecture | ARM64 |
| Min / Target API | 32 / 34 |
| XR Provider | OpenXR |

These are already set. Use File -> Build Profiles -> Android -> Build (or Build And Run with the Quest connected by USB).

To install an APK manually: `adb install -r BeaVR.apk`

---

## Troubleshooting

- **NetMQ errors on first open:** the DLLs in `Assets/Packages/` must be present. If they are missing, restore them with NuGetForUnity (NuGet -> Restore Packages).
- **Border stays green but the server receives nothing:** check that the Quest and the server are on the same network, that the server binds PULL sockets on the ports in `Network.json`, and that the firewall allows them.
- **No video:** the server must publish on ports 10505 (left / mono camera), 10506 (right camera, optional) and 15001 (graph) as multipart `[topic, jpeg]`. Test with `tools/stereo_test_publisher.py`.
- **Stereo looks uncomfortable:** adjust `stereoConvergence` on `CameraOneStreamer`, or check that left and right are not swapped on the server.
- **Video lag:** check the `CameraOneStreamer:` stats line in `adb logcat -s Unity` (received fps, skipped frames, decode time). Skipped frames mean the app drops old frames to stay current; a high decode time means the images are too large for the headset CPU.
- **Controllers not moving the robot:** make sure `controllerAnchor` is assigned on both `ControllerSender` components.
- **Logs on the device:** `adb logcat -s Unity`
