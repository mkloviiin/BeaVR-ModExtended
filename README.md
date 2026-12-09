# BeaVR-ModExtended

VR robot teleoperation for Meta Quest, with Touch controllers or hand tracking.

This project is a modified version of [**BeaVR**](https://github.com/ARCLab-MIT/BeaVR-app) by ARCLab (MIT License), developed during an internship at the Advanced Center for Electrical and Electronic Engineering ([AC3E](https://ac3e.usm.cl)). The original app controls the robot with hand tracking only; this version supports both the Touch controllers and hand tracking, with the same network protocol for both, so a server written for controllers also works with hands.

---

## What it does

- Streams the pose (position + rotation) of both controllers or hands to a server
- Streams the analog triggers, the grip triggers and the face buttons (controllers), or how closed each hand is (hands)
- Streams the headset rotation
- Shows the robot camera feed and a graph stream inside the headset
- Lets you pause and resume teleoperation without leaving the session

---

## Controls

### Main menu

| Action | How |
|--------|-----|
| Point / click UI | Right hand only: laser on the right controller, or right hand ray + pinch |
| Set server IP | Open the IP field and type it with the virtual keyboard |
| Motion scale | Slider, 0.5x - 3.0x (see below) |
| Robot profile, input, video and ports | **Settings** button (see [Settings](#settings)) |
| Start teleoperation | Press **Start Teleop** |

### Input mode

Set in **Settings > Input**: `Auto` (default), `Controllers` or `Hands`. With `Auto`, the app checks what you are holding when you press **Start Teleop** and uses that for the whole session; it does not switch if you put the controllers down mid-session. To change input, return to the menu and start again.

### During teleoperation (controllers)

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

### During teleoperation (hands)

| Gesture | Action |
|---------|--------|
| Open / close the hand | Sent as `INDEX_RIGHT` / `INDEX_LEFT` (0 = open, 1 = closed), the same value as the controller index trigger |
| Menu gesture (left palm facing you + pinch) - short | Pause / resume streaming |
| Menu gesture - hold 1.5 s | Return to main menu |

For safety, the session pauses automatically if a hand used by the robot loses tracking for more than 0.25 s, and it stays paused until you resume it. The left hand pose is not sent while the menu gesture is in progress.

The session also pauses if the input changes after it started: picking up the controllers in a hand session, or putting them down in a controller session. Resume with the input the session started with, or return to the menu to start again with the other one.

The border of the stream view shows the current state: **green** = streaming, **red** = paused.

### Motion scale

Scales how far the robot moves compared to your hand. With 2.0x, moving the controller 10 cm sends a 20 cm displacement, which helps in small spaces. Values below 1.0 give finer control.

The scale applies to both controllers and to position only (rotation is not scaled). It is measured from where the controller was when the session started or was last resumed, so a common workflow is: pause (X), bring your hand back, resume (X) and continue. At 1.0x the app sends exactly the tracked pose. The value is saved in the active robot profile.

---

## Settings

Everything is configured inside the headset from the **Settings** button; no files or `adb` are needed. The panel has four tabs. Changes are saved immediately.

Settings are stored in **robot profiles**, one per robot. Each profile keeps its own arms, end effector, motion scale, hand calibration, video options and ports. The input mode is global, because it depends on the operator and not on the robot.

### Robot

| Setting | Options | Effect |
|---------|---------|--------|
| Profile | `<` name `>` + copy trash | Arrows switch profiles; tap the name to rename it with the system keyboard. `+` creates a profile with the defaults, copy duplicates the current one, and the trash icon deletes it (press twice; the last profile cannot be deleted). |
| Arms | Left, Right, Both | Which hands must stay tracked in hand mode. With Right, losing the left hand does not pause the session. |
| End effector | Gripper, Hand | Gripper sends only the hand closure. Hand also sends the 26 hand joints on the keypoint ports (for dexterous hands). |
| Motion scale | 0.5x - 3.0x | Same value as the main menu slider (see [Motion scale](#motion-scale)). |

### Input

| Setting | Options | Effect |
|---------|---------|--------|
| Input mode | Auto, Controllers, Hands | See [Input mode](#input-mode). |
| Hand closure | Calibrate | Put the controllers down, press Calibrate, keep your hand open, then make a fist when asked. The range is saved in the profile. |
| Wrist rotation | 0, 90, 180, 270 degrees | Rolls the hand pose around its forward axis, for servers that expect a different wrist orientation in hand mode. |

### Video

| Setting | Options | Effect |
|---------|---------|--------|
| Display | Auto, Mono, Stereo | Auto shows stereo while frames arrive on the right camera port. Mono ignores the right camera. Stereo keeps the last right frame instead of falling back to mono. |
| Stereo depth | -1 to 1 | Shifts the two images horizontally to adjust convergence. |
| Panel size | 0.5x - 2.0x | Size of the video panel. |
| Show stats | Off, On | Overlay with resolution, received fps, skipped frames, decode time and app fps. |

A preview at the bottom of the tab shows the effect of these settings on a stereo reference image (video only arrives after **Start Teleop**). In stereo the three cubes appear at different distances; **Stereo depth** moves the whole image closer or farther.

### Network

The ports of every channel (see [Network protocol](#network-protocol)), editable with the system keyboard, and **Reset to defaults**. Port changes apply when the next session starts. The server IP is not part of the profile; it is set from the main menu.

Profiles are stored as JSON files in `/sdcard/Android/data/<package>/files/profiles/`, so they can also be backed up or copied with `adb pull` / `adb push`. The first profile, `Default`, is created from `Network.json`.

---

## Quick start

1. Install the APK on the Quest (see Releases).
2. On the server, find its IP (`hostname -I` on Linux, `ipconfig` on Windows). The Quest and the server must be on the same network.
3. Launch the app, enter the server IP and press **Start Teleop**.
4. Check that the border is green and move the controllers or your hands.

---

## Network protocol

The app uses NetMQ (ZeroMQ). All outgoing channels are **PUSH** sockets that connect to the server, so the server must **bind PULL** sockets on these ports. Incoming video uses **SUB** sockets.

Default ports are defined in `BeaVR-Unity/Assets/Resources/Configurations/Network.json` and can be changed per profile in **Settings > Network**. The IP is entered in the app and saved on the device.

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

Analog values are only sent when they change by more than 0.02. In hand mode only `INDEX_<side>` is sent on this channel (hand closure); grip and buttons are controller-only.

**Hand keypoints** (hand mode with end effector `Hand`, ports 8087 right / 8110 left), same format as the original BeaVR:

```
relative:x,y,z|x,y,z|...|x,y,z:
```

26 joints in this order: wrist, palm, thumb (metacarpal, proximal, distal, tip), then index, middle, ring and little (metacarpal, proximal, intermediate, distal, tip). Positions are in meters in tracking space; a joint that is not tracked is sent as `0,0,0`.

### Incoming (server -> Quest)

| Channel | Port | Content |
|---------|------|---------|
| Camera (left / mono) | 10505 | JPEG frames (multipart: `[topic, jpeg]`) |
| Camera (right) | 10506 | JPEG frames (multipart: `[topic, jpeg]`), optional |
| Graph | 15001 | JPEG frames (multipart: `[topic, jpeg]`) |

**Mono / stereo:** with Display set to Auto (default), the display switches automatically. If frames arrive on the right camera port, each eye sees its own camera (stereo). If not, both eyes see the 10505 image (mono). The panel adapts to the image aspect ratio.

The server should publish with a small send queue (`SNDHWM = 1`) so old frames are dropped instead of queued. See `tools/stereo_test_publisher.py` for a reference publisher that also works as a test without a robot.

`RightHand` (8087) and `LeftHand` (8110) only carry keypoints in hand mode with end effector `Hand`. `Resolution` (8095) is kept from the original app and is not used.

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
| `TeleopSessionManager.cs` | Start/exit session, pause (X button or menu gesture), safety pauses |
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

- [x] Support hand tracking and controllers in the same build
- [x] Stereo camera view
- [x] UI redesign (dark theme, blue accent)

---

## Credits and license

Based on [BeaVR](https://github.com/ARCLab-MIT/BeaVR-app) by ARCLab, released under the MIT License.
Modifications for controller-based teleoperation by mkloviiin, developed during an internship at AC3E.

This project is licensed under the [MIT License](LICENSE).

Third-party libraries keep their own licenses (NetMQ is LGPL-3.0; the Meta XR SDK is under the Meta Platform Technologies SDK License).
