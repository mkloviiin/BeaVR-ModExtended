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
│   ├── ControllerSender.cs              # Controller pose, triggers and buttons
│   ├── TeleopSessionManager.cs          # Session start/exit, pause, X button
│   ├── NetworkManager.cs                # Network.json + address building
│   ├── GraphStream.cs                   # Incoming graph stream
│   ├── SimpleLaser.cs                   # Menu laser pointer
│   ├── NetworkKeepAlive.cs              # Not used in MainScene
│   ├── TeleopUIManager.cs               # Not used in MainScene (older session manager)
│   ├── Network/
│   │   ├── NetMQController.cs           # Socket creation, sending, reconnection
│   │   └── HeadTrackingSender.cs        # Headset rotation
│   ├── Camera Stream Scripts/
│   │   └── CameraOneStreamer.cs         # Incoming camera stream
│   ├── Gesture Detection/
│   │   └── GestureDetectorXR.cs         # Original hand tracking input
│   └── UI/                              # IP input, canvas switching, toasts, slider
├── Resources/Configurations/
│   └── Network.json                     # Ports (IP is set in the app)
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
| `GestureDetector` | `GestureDetectorXR` | Hand tracking; disabled during the session |
| `MainMenu` | `StartTeleop`, `CanvasSwitch`, ... | Start button, IP button, hand multiplier slider |
| `IPChangeCanvas` | `IPFieldManager`, `SaveAndReturnIP`, `ToastManager` | IP entry with validation |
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

**Ports:** `Assets/Resources/Configurations/Network.json`. Keep `"IPAddress": "undefined"` in the repo; the real IP is entered in the app and stored in `PlayerPrefs`.

**Tunable values in the Inspector:**

| Component | Field | Default |
|-----------|-------|---------|
| `TeleopSessionManager` | `holdTimeForExit` | 1.5 s |
| `ControllerSender` | `controllerAnchor` | Controller anchor of the camera rig |
| `HeadTrackingSender` | `headCamera` | `CenterEyeAnchor` |

---

## Adding a new message

1. Add the port to `Network.json` and to the `NetworkSettings` class in `NetMQController.cs`.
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
- **No video:** the server must publish on ports 10505 (camera) and 15001 (graph) as multipart `[topic, jpeg]`.
- **Controllers not moving the robot:** make sure `controllerAnchor` is assigned on both `ControllerSender` components.
- **Logs on the device:** `adb logcat -s Unity`
