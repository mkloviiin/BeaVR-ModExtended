# BeaVR-ModExtended

VR robot teleoperation for Meta Quest using the Touch controllers.

This project is a modified version of [**BeaVR**](https://github.com/ARCLab-MIT/BeaVR-app) by ARCLab (MIT License), developed during an internship at the Advanced Center for Electrical and Electronic Engineering ([AC3E](https://ac3e.usm.cl)). The original app controls the robot with hand tracking; this version uses the Meta Quest Touch controllers instead. Support for both input methods (controllers and hand tracking) is planned.

---

## What it does

- Streams the pose (position + rotation) of both controllers to a server over WiFi
- Streams the analog triggers, the grip triggers and the face buttons
- Streams the headset rotation
- Shows the robot camera feed and a graph stream inside the headset
- Lets you pause and resume teleoperation without leaving the session

---

## Controls

### Main menu

| Action | How |
|--------|-----|
| Point / click UI | Laser pointer on the right controller |
| Set server IP | Open the IP field and type it with the virtual keyboard |
| Start teleoperation | Press **Start Teleop** |

### During teleoperation

| Button | Action |
|--------|--------|
| **X** (left) - short press | Pause / resume streaming |
| **X** (left) - hold 1.5 s | Return to main menu (the controller vibrates) |
| Index triggers | Sent to the server as analog values (0-1) |
| Grip triggers | Sent to the server as analog values (0-1) |
| **A** (right) | Sent to the server (press / release) |
| **B** (right) / **Y** (left) | Sent to the server (press / release) |
| Thumbstick click (both) | Sent to the server (press / release) |

The X button is reserved for pause/exit and is not sent to the server.

The border of the stream view shows the current state: **green** = streaming, **red** = paused.

---

## Quick start

1. Install the APK on the Quest (see Releases).
2. On the server, find its IP (`hostname -I` on Linux, `ipconfig` on Windows). The Quest and the server must be on the same network.
3. Launch the app, enter the server IP and press **Start Teleop**.
4. Check that the border is green and move the controllers.

---

## Network protocol

The app uses NetMQ (ZeroMQ). All outgoing channels are **PUSH** sockets that connect to the server, so the server must **bind PULL** sockets on these ports. Incoming video uses **SUB** sockets.

Ports are defined in `BeaVR-Unity/Assets/Resources/Configurations/Network.json`. The IP is entered in the app and saved on the device.

### Outgoing (Quest -> server)

| Channel | Port | Message | Sent |
|---------|------|---------|------|
| RightHandPose | 8117 | `x,y,z,qx,qy,qz,qw` | Every frame while active |
| LeftHandPose | 8121 | `x,y,z,qx,qy,qz,qw` | Every frame while active |
| Head | 8115 | `qx,qy,qz,qw` | Every frame while active |
| Buttons | 8119 | See below | On change |
| Pause | 8100 | `High` (active) / `Low` (paused) | Every frame during session |

Positions are in meters and rotations are quaternions, both in Unity world space (left-handed, Y up).

**Buttons channel messages:**

```
INDEX_RIGHT:0.75        index trigger, 0.00-1.00 (also INDEX_LEFT)
HAND_LEFT:0.30          grip trigger, 0.00-1.00 (also HAND_RIGHT)
BTN_ONE_RIGHT:PRESS     A button (PRESS / RELEASE)
BTN_TWO_RIGHT:PRESS     B button (BTN_TWO_LEFT = Y)
BTN_STICK_LEFT:RELEASE  thumbstick click (LEFT / RIGHT)
```

Analog values are only sent when they change by more than 0.02.

### Incoming (server -> Quest)

| Channel | Port | Content |
|---------|------|---------|
| Camera (left / mono) | 10505 | JPEG frames (multipart: `[topic, jpeg]`) |
| Camera (right) | 10506 | JPEG frames (multipart: `[topic, jpeg]`), optional |
| Graph | 15001 | JPEG frames (multipart: `[topic, jpeg]`) |

**Mono / stereo:** the display switches automatically. If frames arrive on the right camera port, each eye sees its own camera (stereo). If not, both eyes see the 10505 image (mono). The panel adapts to the image aspect ratio.

The server should publish with a small send queue (`SNDHWM = 1`) so old frames are dropped instead of queued. See `tools/stereo_test_publisher.py` for a reference publisher that also works as a test without a robot.

The original hand-tracking channels (`RightHand` 8087, `LeftHand` 8110, `Resolution` 8095) are still created but are not used in controller mode.

---

## Development

**Requirements**

- Unity **6000.2.2f1** (Unity 6.2) with Android Build Support
- Meta Quest 2 / Pro / 3

**Opening the project**

1. Clone the repo.
2. Open the `BeaVR-Unity` folder from Unity Hub.
3. The first import takes a few minutes (Unity rebuilds `Library` and downloads packages such as the Meta XR SDK).
4. Open `Assets/Scenes/MainScene.unity`.

**Main scripts** (`BeaVR-Unity/Assets/Scripts/`)

| Script | Purpose |
|--------|---------|
| `ControllerSender.cs` | Sends controller pose, triggers and buttons (one per controller) |
| `Network/HeadTrackingSender.cs` | Sends headset rotation |
| `TeleopSessionManager.cs` | Start/exit session, pause, X button handling |
| `Network/NetMQController.cs` | Creates and manages the NetMQ sockets |
| `NetworkManager.cs` | Loads `Network.json` and builds the addresses |
| `Camera Stream Scripts/CameraOneStreamer.cs` | Receives and displays the camera feed |
| `GraphStream.cs` | Receives and displays the graph stream |
| `Gesture Detection/GestureDetectorXR.cs` | Original hand tracking (disabled during the session) |

**Dependencies**

- Meta XR SDK 78.0.0, OpenXR 1.15.1, XR Hands 1.6.1, XR Interaction Toolkit 3.2.1 (Unity Package Manager)
- NetMQ 4.0.2.2, AsyncIO 0.1.69, NaCl.Net 0.1.13 (NuGet, in `Assets/Packages/`)

**Building for Quest**

File -> Build Profiles -> Android -> Build. Settings (IL2CPP, ARM64, OpenXR) are already configured.

For scene setup, script details and troubleshooting, see [`BeaVR-Unity/README.md`](BeaVR-Unity/README.md).

---

## Roadmap

- [ ] Support hand tracking and controllers in the same build, switchable at runtime

---

## Credits and license

Based on [BeaVR](https://github.com/ARCLab-MIT/BeaVR-app) by ARCLab, released under the MIT License.
Modifications for controller-based teleoperation by mkloviiin, developed during an internship at AC3E.

This project is licensed under the [MIT License](LICENSE).

Third-party libraries keep their own licenses (NetMQ is LGPL-3.0; the Meta XR SDK is under the Meta Platform Technologies SDK License).
