# SharedAR Integrated

Co-located shared AR on Meta Quest for the **VIP Metaverse for Education** project.
Two users look at the same printed QR code, each device aligns its coordinate system to
that QR, and their head and hand poses are then exchanged over the network, so each user
sees the other's avatar at the right physical spot.

This repository integrates two earlier projects:

| Source | Author | What it contributes |
|---|---|---|
| [SharedAR-Quest3-2026](https://github.com/mhs8911/SharedAR-Quest3-2026) | Mariam | Networking (Netcode for GameObjects): host/client, player avatars, shared object spawning, status panel |
| [Marker-Based-Alignments](https://github.com/Mitsuki-Nakajima/Marker-Based-Alignments) | Mitsuki | QR alignment: `QRMarkerProvider` (MRUK QR tracking, single or multi-QR), marker-space math |

The code was brought over file by file (with `.meta` files), not by `git merge`. Where both
projects had the same class, the SharedAR version was kept.

The current demo setup is **one Quest (host) + the Unity Editor (client)**.

---

## 1. Requirements

**Unity:** `6000.6.6f1` (from `ProjectSettings/ProjectVersion.txt`). Built-in render pipeline.

**Target device:** Meta Quest 3 / 3S, Android arm64. Tested on a Quest 3S.
Passthrough is set to *Required* in `Assets/Oculus/OculusProjectConfig.asset`.
Player settings: package `com.DefaultCompany.SharedARIntegrated`, product name
*SharedAR Integrated*, min SDK 32, target SDK 34. The package name is different from the
Marker-Based-Alignments app, so both can be installed side by side.

**Main packages** (from `Packages/manifest.json`; where Unity resolves a different version,
the version in `Packages/packages-lock.json` is shown too):

| Package | manifest.json | Resolved |
|---|---|---|
| `com.meta.xr.sdk.core` (Meta XR Core SDK) | 209.0.0 | |
| `com.meta.xr.mrutilitykit` (MRUK, QR tracking) | 209.0.0 | |
| `com.meta.xr.sdk.interaction.ovr` (Interaction SDK) | 209.0.0 | |
| `com.unity.netcode.gameobjects` | 2.14.0 | |
| `com.unity.transport` | 2.6.0 | 6.6.0 |
| `com.unity.multiplayer.playmode` | 3.0.0 | |
| `com.unity.xr.openxr` | 1.18.0 | |
| `com.unity.xr.meta-openxr` | 2.7.0 | |
| `com.unity.xr.management` | 4.3.3 | 4.7.0 |
| `com.unity.xr.arfoundation` | 6.6.2 | |
| `com.unity.xr.interaction.toolkit` | 3.6.1 | |
| `com.unity.inputsystem` | 1.20.0 | |
| `com.unity.ugui` | 2.6.0 | |
| `com.coplaydev.unity-mcp` (MCP for Unity, optional dev tool) | git `#main` | |

Meta packages come from the scoped registry `https://npm.developer.oculus.com`
(already set in `manifest.json`).

---

## 2. Setup

### 2.1 Clone (install Git LFS first)

The repository stores 117 binary files (models, textures, fonts, etc.) in **Git LFS**.
If Git LFS is not installed when you clone, those files are checked out as small pointer
files, and the project breaks with missing assets and import errors.

```bash
brew install git-lfs        # or see https://git-lfs.com
git lfs install
git clone https://github.com/Mitsuki-Nakajima/SharedAR-Integrated.git
cd SharedAR-Integrated
git lfs ls-files | wc -l    # should print 117
```

If you already cloned without LFS: install it, then run `git lfs pull`.

### 2.2 Unity

1. Install Unity **6000.6.6f1** with **Android Build Support** (including OpenJDK and
   Android SDK & NDK Tools) from Unity Hub.
2. Open the project. The first import takes a while.
3. *File > Build Profiles*: the platform should be **Android**. The build includes one scene,
   `Assets/Scenes/SharedARMain.unity`.

### 2.3 Quest

1. **Developer mode:** in the Meta Horizon phone app, *Devices > (your headset) > Headset
   settings > Developer mode* ON.
2. **USB debugging:** connect the Quest by USB-C and accept *Allow USB debugging* inside the
   headset. Check with `adb devices`. Unity ships an adb at
   `<Unity install>/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb`.
3. **Enable experimental features (needed for MRUK QR tracking):**
   ```bash
   adb shell setprop debug.oculus.experimentalEnabled 1
   ```
   This setting is **reset on every reboot of the headset**. Run it again after each
   restart, before launching the app. Without it, no QR codes are detected.
4. **Spatial data permission:** on first launch the app asks for permission to use spatial
   data (`com.oculus.permission.USE_SCENE`). Allow it; MRUK does not start QR tracking
   without it. If you denied it, allow *spatial data* for the app again in the Quest's
   privacy / app permission settings, or uninstall and reinstall the app.

### 2.4 Build and install

*File > Build Profiles > Build* (or *Build And Run*) to an APK, e.g.
`Builds/SharedAR-Integrated.apk` (the `Builds/` folder is git-ignored), then:

```bash
adb install -r Builds/SharedAR-Integrated.apk
```

---

## 3. Running the demo (Quest host + Editor client)

### 3.1 Network

Put the Quest and the Mac on the **same network**. A phone hotspot (tethering) works best:
both devices join it. Campus or office Wi-Fi often isolates clients from each other or
blocks the port, and the Quest and the Mac can end up on different subnets, so the Editor
cannot reach the Quest. The connection uses UDP port **7777** (Unity Transport).

### 3.2 On the Quest (host)

1. Run `adb shell setprop debug.oculus.experimentalEnabled 1` if the headset was restarted.
2. Launch **SharedAR Integrated**. You should see passthrough and a status panel about
   0.8 m in front of you:
   - `Network  Offline - X to host` (yellow)
   - `Anchor  Waiting for QR...` (yellow)
   - `Players  0 / 2`
3. **Hold the controllers in your hands.** Buttons do nothing while the Quest is in hand
   tracking mode. If X does not respond, pick the controllers up (or press a button) so the
   Quest switches back from hands to controllers.
4. Look at the printed QR code until `Anchor` turns green: `Aligned`.
5. Press **X** (left controller). `Network` turns green: `Hosting  <IP address>`.
   Note this IP address. (X is refused until the anchor is aligned.)

### 3.3 In the Unity Editor (client)

1. Open `Assets/Scenes/SharedARMain.unity` and press Play.
   In the Editor there is no QR tracking. `QRMarkerProvider` falls back to the
   `FakeMarkers` object (`editorFallback`), so the Editor is aligned immediately.
2. In the **top-right panel** of the Game view (*Join Quest host (Editor)*), type the
   Quest's IP in **Host IP** and press **Join**. You can also set `hostAddress` on the
   `EditorJoinPanel` component (on the `NetworkManager` object) in the Inspector.
3. When connected: the panel shows `Connected to <IP>`, both status panels show
   `Players 2 / 2`, and each side sees the other's head and hands.

**Editor controls** (`EditorXRSimulator`, help box in the top-left; **H** shows/hides it):

| Key | Action |
|---|---|
| W A S D | Move head (hold Shift to move faster) |
| R / F | Head up / down |
| Right mouse drag | Look around |
| Q / E (hold) | Reach left / right hand forward |
| Z / C (hold) | Wave left / right hand |
| H | Show / hide the help box |

Extra Editor test keys (`EditorTestKeys`): **1** host, **2** join `127.0.0.1`,
**3** spawn shared object, **4** despawn, **5** grab, **6** release.

On the Quest: **X** host, **Y** join the address set in `SharedARNetworkManager`
(`connectionAddress`, default `127.0.0.1`, so Y is not used in this demo),
**A** spawn shared object, **B** despawn.

### 3.4 Testing without a headset (Multiplayer Play Mode)

*Window > Multiplayer > Multiplayer Play Mode*: activate Player 2. On the `NetworkManager`
object, turn on `MppmAutoConnect.autoConnect`. On Play, the main Editor starts as host and
the virtual player joins `127.0.0.1` as client. `[MppmCheck]` log lines show the poses sent
and received. Turn `autoConnect` off again for the Quest demo (it is off in the committed
scene).

---

## 4. Project structure

### 4.1 Scenes

| Scene | Role |
|---|---|
| `Assets/Scenes/SharedARMain.unity` | The only scene in the build. Contains everything below. |
| `Assets/Scenes/Bootstrap.unity` | Empty, not in the build. (It was a placeholder in the original project.) |

Main objects in `SharedARMain`:

| Object | Components | Notes |
|---|---|---|
| `OVRCameraRig` | `OVRManager`, `OVRPassthroughLayer` | Active rig (camera, controllers). Passthrough on, camera background Solid Color with alpha 0. |
| `XR Origin (XR Rig)`, `XR Device Simulator` | | **Disabled**, so only one camera runs. |
| `RigSwitcher` | `RigSwitcher` | `startMode = MetaOvr` (OVRCameraRig). |
| `MRUK` | MRUK prefab | QR code tracking on; scene loading and world lock off. |
| `QRMarkers (Multi)` | `QRMarkerProvider` | **The marker source used by `AlignmentManager`.** |
| `FakeMarkers` | `FakeMarkerProvider` | Editor fallback pose for `QRMarkerProvider`. |
| `QrMarkers` | `MrukQrMarkerProvider` | Mariam's QR provider (requires payload `shared-ar-anchor`). Not connected. |
| `ManualMarkers` | `ManualMarkerProvider` | Manual "right hand = marker" provider. Not connected. |
| `AlignmentManager` | `AlignmentManager` | Moves `SharedSpace` to the marker pose. |
| `NetworkManager` | `NetworkManager`, `SharedARNetworkManager`, `EditorTestKeys`, `MppmAutoConnect`, `EditorJoinPanel` | Port 7777. |
| `PlayerPoseProvider` | `SharedPlayerPoseProvider` | Local head/hands (CenterEyeAnchor, hand anchors). |
| `XrInputShortcuts` | `XrInputShortcuts` | X / Y / A / B via the Input System. |
| `SharedObjectSpawner` | `SharedObjectSpawner` | Spawns `Resources/SharedObject.prefab`. |
| `StatusPanel` | `DebugStatusUI` | World-space status panel that follows the head. |
| `GameObject` | `NetworkObject`, `NetworkedPlayerPose`, `RemoteHeadHandsVisualizer`, `PlayerCommands` | In-scene network object. Its `PlayerCommands` is used by the shared-object spawner. It is not a player, so the player count ignores it. |
| `EditorXRSImulator` | `EditorXRSimulator` | Editor-only head/hand simulation. |

Player avatar prefab: `Assets/Resources/PlayerAvatar.prefab` (one per connection).

### 4.2 Scripts: alignment side (`Assets/Scripts/Alignment/`)

| Script | Origin | Role |
|---|---|---|
| `QRMarkerProvider.cs` | Mitsuki (ported from Marker-Based-Alignments) | MRUK QR tracking. Single QR or a fixed multi-QR layout. Keeps the last pose when the QR leaves the view. Logs `[QR]` lines (`verboseLogging`). |
| `MarkerProviderBase.cs` | Mariam | Abstract marker source: `TryGetMarkerPose(out position, out rotation)`. |
| `AlignmentManager.cs` | Mitsuki | Reads the provider and moves `sharedSpace`. World ↔ shared conversion (`WorldToSharedPosition/Rotation`, `SharedToWorldPosition/Rotation`). Optional `lockWhenStable`. Logs `[AlignDiag]`. |
| `FakeMarkerProvider.cs` | Mitsuki | Marker pose from a Transform (Editor / VR testing). |
| `MrukQrMarkerProvider.cs` | Mariam | Alternative MRUK QR provider (payload `shared-ar-anchor`). Not used. |
| `MarkerProviderSelector.cs` | | Contains `ManualMarkerProvider` (marker = right hand, on A / keyboard C). Not used. |
| `SharedPlayerPose.cs` | Mitsuki | Head + hands pose struct, network-serializable. |
| `SharedPlayerPoseProvider.cs` | Mitsuki | Local head/hands converted to shared space. |
| `RemoteHeadHandsVisualizer.cs` | Mitsuki | Shows a remote player's head/hands, converted from shared space to this device's world. |
| `AlignmentFeedback.cs`, `SharedCoordinateDebug.cs`, `SharedPlayerPoseDebug.cs` | | Debug visuals / logs. |
| `RemotePoseSimulator.cs` | Mitsuki | Offline AR↔VR simulation without networking. Do not enable together with real Netcode. |
| `NetPose.cs` | Mariam | Small serializable pose used by `MarkerSpaceTransform`. |

### 4.3 Scripts: networking side

| Script | Origin | Role |
|---|---|---|
| `Network/SharedARNetworkManager.cs` | Mariam | Starts host / client (port 7777, host listens on `0.0.0.0`). Refuses to connect until aligned (`requireAlignmentBeforeConnect`). X / Y shortcuts via `OVRInput`. |
| `Network/NetworkedPlayerPose.cs` | Mariam | On the PlayerAvatar. The owner writes its marker-relative `SharedPlayerPose` into a `NetworkVariable` (30 Hz). |
| `Network/PlayerCommands.cs` | Mariam | RPCs to ask the server to spawn / despawn the shared object. |
| `Network/DebugStatusUI.cs` | Mariam (modified) | Status panel: Network / Anchor / Players, colour-coded (green OK, yellow waiting, red error). Counts only spawned player objects. |
| `Network/StatusColors.cs` | | Shared colours for the status panel and the Editor join panel. |
| `Network/SpawnTrigger.cs`, `Network/EditorTestKeys.cs` | Mariam | Controller (A/B) and keyboard (1-6) test input. |
| `Objects/SharedObjectSpawner.cs`, `NetworkedSharedObject.cs`, `MarkerSpaceTransform.cs` | Mariam | Shared object, synced in marker space. |
| `XrInputShortcuts.cs` | | X host, Y join, A spawn, B despawn (Input System bindings). |
| `RigSwitcher.cs` | | Switches between OVRCameraRig (`MetaOvr`) and XR Origin (`UnityXr`). |
| `Passthrough/PassthroughController.cs` | Mariam | Enables passthrough on OVRManager. |
| `Anchors/ARSceneBootstrapper.cs` | Mariam | Scene loader from the original Bootstrap flow. |
| `Testing/EditorJoinPanel.cs` | | Editor-only Join panel (top-right), scaled to the screen DPI. |
| `Testing/EditorXRSimulator.cs`, `Testing/EditorUiScale.cs` | | Editor-only HMD/controller simulation and overlay scaling. |
| `Testing/MppmAutoConnect.cs` | | Editor-only Multiplayer Play Mode auto host/client. |

### 4.4 Data flow

```
MRUK (QR trackable: pose + payload)
   │
   ▼
QRMarkerProvider ── TryGetMarkerPose() ──►  AlignmentManager
                                             moves SharedSpace to the marker pose
                                             (origin = QR, Y up, yaw from the QR)
   │
   ▼
SharedPlayerPoseProvider: local head / hands  →  WorldToShared (marker-relative)
   │
   ▼
NetworkedPlayerPose (owner): NetworkVariable<SharedPlayerPose>, 30 Hz
   │      Netcode for GameObjects / Unity Transport, UDP 7777
   ▼
RemoteHeadHandsVisualizer (other device): SharedToWorld → draw remote head / hands
```

Only marker-relative poses go over the network, never raw world positions. Each device's
world origin is different, but the QR is at the same physical place for both, so the
poses line up. Shared objects work the same way through `MarkerSpaceTransform`.

---

## 5. Networking

*Design by Mariam (from SharedAR-Quest3-2026). Checked against the current code; where the
integration changed something, this section describes the code as it is now.*

Unity Netcode for GameObjects (NGO) is used **only to move data between devices**. The
shared coordinate system comes from the physical QR marker: each device detects the marker
and makes it its own `SharedSpace` origin. Every position sent over the network is converted
from the sender's world space into **marker space**, and converted back into world space on
the receiving device.

That is why the project does **not use `NetworkTransform`**: it sends world-space positions,
and each headset's world frame is different (it depends on where the headset was started).

### 5.1 Connection

- **Host / client model.** One device is the host (server + player); the others join as
  clients over **UDP port 7777** through Unity Transport.
- `SharedARNetworkManager` starts the host or client. The host listens on all interfaces
  (`0.0.0.0`).
- **Connection is gated by alignment** (`requireAlignmentBeforeConnect`, on): host and
  client are refused until the device is aligned to the marker, so a device that has not
  seen the QR cannot join with a wrong coordinate frame (status: *Scan the QR marker first*).
- When a client connects, NGO spawns a `PlayerAvatar` (`Assets/Resources/PlayerAvatar.prefab`)
  for it automatically.
- The host's status panel shows its IP (`Hosting  <IP>`), which is the address clients
  connect to.

How each side starts in the current project:

| Where | Host | Client |
|---|---|---|
| Quest | **X** (`OVRInput` in `SharedARNetworkManager`, and `XrInputShortcuts`) | **Y** connects to `connectionAddress` set on `SharedARNetworkManager` (default `127.0.0.1`). To join another headset, set it to the host's IP before building. |
| Editor | Key **1** (`EditorTestKeys`) | **Join panel** (top-right, `EditorJoinPanel`): type the host IP and press Join. Key **2** joins `127.0.0.1`. |
| Editor + MPPM | `MppmAutoConnect` (main Editor) | `MppmAutoConnect` (virtual player, `127.0.0.1`) |

Differences from the original design: the original used **H** (host) and **J** (join) in
the Editor. Those bindings are not in this project: **H only toggles the
`EditorXRSimulator` help box**, and the Editor keys are **1 / 2**. The demo setup is the
Quest as host (X) and the Editor as client (Join panel). Automatic hosting
(`MppmAutoConnect.autoConnect`) is **off** in the committed scene; it is only for
Multiplayer Play Mode tests.

### 5.2 Player poses

- Each `PlayerAvatar` has `NetworkedPlayerPose`: head, left hand and right hand (position
  + rotation) in **one `NetworkVariable<SharedPlayerPose>`**, writable only by the owner,
  sent at **30 Hz** (`sendRate`).
- The poses come from `SharedPlayerPoseProvider`, which converts the local head and hand
  transforms into marker space through `AlignmentManager.WorldToSharedPosition/Rotation`.
- Size: 3 poses × (3 + 4 floats) × 4 bytes = **84 bytes per update**, about **2.5 KB/s
  per player** before NGO's overhead.
- On the receiving side `RemoteHeadHandsVisualizer` converts the marker-space poses back
  into the viewer's world (`SharedToWorldPosition/Rotation`) and draws the other players.
  Your own avatar is not drawn for you (`hideWhenOwner`).

### 5.3 Shared object

**Spawning is server-authoritative.** Clients cannot spawn network objects, so:

1. A device calls `SharedObjectSpawner.SpawnSharedObject()` (Quest **A**, Editor key **3**).
2. It sends the spawn pose in marker space through `PlayerCommands` (on the PlayerAvatar),
   an RPC to the server.
3. The server runs `SharedObjectSpawner.ServerSpawn`, instantiates
   `Assets/Resources/SharedObject.prefab` and calls `NetworkObject.Spawn()`.

The request is dropped unless the device is connected, aligned and has its
`PlayerCommands`. **Only one shared object exists at a time** (despawn first: Quest **B**,
Editor key **4**). Spawn position: with `useFixedSpawn` (**on** in the current scene) the
object appears at shared position (0, 0, 0.6), i.e. 0.6 m from the marker along shared +Z;
with it off, 0.6 m (`spawnDistance`) in front of the requesting player's head.

**Position sync: `MarkerSpaceTransform`** (replaces `NetworkTransform`):

- The owner writes the object's marker-space pose into a `NetworkVariable`, at most 30 Hz,
  and only when it moved more than **0.5 mm** (`positionThreshold = 0.0005`) or rotated more
  than **0.1°** (`angleThreshold`).
- Everyone else converts it back to world space and applies it with smoothing
  (`smoothing = 25`).
- Non-owners keep the object hidden until the first pose arrives, so it never flashes at
  the wrong place.

**Grabbing and ownership** (`NetworkedSharedObject`, decided by the server):

- Grab (`Grab()`, Editor key **5**) sends a server RPC. If the object is free, or already
  held by the same player, the server records the holder (`HolderId`) and transfers
  ownership to that client, who then controls the object's position.
- Release (`Release()`, Editor key **6**) clears the holder but **leaves ownership with the
  last holder**, so the final position is not lost. The next grab transfers it.
- If the holder disconnects, the server frees the object.
- Colour shows the holder: **white = free**, **blue = held by the host**,
  **red = held by a client** (materials `SharedWhite`, `SharedBlue`, `SharedRed`).

---

## 6. Multiple QR codes (fixed layout)

`QRMarkerProvider` has two modes, chosen by its **Layout** list:

- **Layout empty → single-QR mode (current scene setting).** The first accepted QR
  becomes the shared origin. `Payload Filter` limits which QR text is accepted (empty =
  any QR, e.g. the printed `TEST` code).
- **Layout not empty → multi-QR mode.** Each entry gives a QR's known place in shared space:

  | Field | Meaning |
  |---|---|
  | `payload` | Text encoded in the QR, e.g. `ORIGIN`, `QR-1` |
  | `positionCm` | QR centre in shared space, **centimetres**: x = right, y = up, z = forward |
  | `headingDeg` | Rotation around up, degrees. 0 = the QR's heading points along shared +Z. For a QR lying flat, heading = its top edge; for a QR on a wall, heading = out of the wall. |

  All visible QRs in the layout are fitted together (2D rigid fit: yaw + translation,
  height averaged). The more spread out the QRs are, the smaller the rotation error, and
  alignment keeps working when one QR is covered. Below `minSpreadForPositionYaw`
  (default 0.15 m) the yaw comes from the QR headings instead of their positions.
  `FitErrorCm` reports the RMS fit error.

Example: two QRs on a table, 1 m apart, both with their top edge pointing the same way:

| payload | positionCm | headingDeg |
|---|---|---|
| `ORIGIN` | (0, 0, 0) | 0 |
| `QR-1` | (100, 0, 0) | 0 |

**Every device must use the same layout**, and the printed QRs must be placed exactly as
described. Measure the positions carefully: errors in the layout become alignment errors.

Other options: `followWhileTracked` (keep following the QR while it is visible),
`requestScenePermission`, `verboseLogging` (`[QR]` log lines every second; turn off for
quieter logs).

---

## 7. Debugging

```bash
adb logcat -s Unity | grep -E '\[QR\]|\[AlignDiag\]|\[Net\]|Started as Host'
```

- `[QR] Trackable added: type=QRCode payload='TEST' tracked=True accepted=True` means the
  QR was detected.
- `[QR] Acquired: ...` means alignment snapped to it.
- `[AlignDiag] ... returned NO pose` means the provider has no pose yet.

The `[QR]` / `[AlignDiag]` logs are frequent and fill the default 256 KiB log buffer in
about 40 seconds. Enlarge it with `adb logcat -G 16M` (resets on reboot).

---

## 8. Known issues and not yet verified

**Known issues (harmless or by design)**

- **OpenXR validation error during the build** (`NullReferenceException` from the
  `MetaQuestFeature` validation rules). This comes from the OpenXR package; the build still
  succeeds and the app runs.
- **`ProjectSettings/UnityConnectSettings.asset` changes by itself** on every build.
  Do **not** commit it. Also do not commit `.vscode/`.
- An `Only one instance of OVRCameraRig` error can appear at startup. There is only one rig
  in the scene; it comes from the SDK and has no visible effect.
- In the Editor, `MRUK Shared: Open XR session is not available` and other XR warnings
  are expected (no headset).
- The Editor help box still lists **Space = align**. That key belonged to a calibration
  script that is not in this project; in the Editor, alignment comes from `FakeMarkers`.
- `OVRComprehensiveInteractionRig` / Locomotor is disabled: its gravity made the rig fall,
  which pushed the status panel away.
- **Access token in git history:** `Assets/Resources/DevAgentSettings.asset` is now in
  `.gitignore`, but it is still present in old commits. The token in it must be revoked
  (invalidated).

**Not yet verified**

- **Two Quests** (Quest ↔ Quest). Only Quest host + Editor client has been tested.
- **Multi-QR layout on a device.** Only single-QR mode (`TEST`) has been tested on a Quest.
- **Accuracy measurement:** how closely the two coordinate systems actually agree has not
  been measured.

---

## 9. Credits

- **Mariam** — original SharedAR project
  ([SharedAR-Quest3-2026](https://github.com/mhs8911/SharedAR-Quest3-2026)) and the
  **networking design** (section 5): Netcode for GameObjects host/client with
  alignment-gated connection, marker-space pose sync instead of `NetworkTransform`,
  server-authoritative spawning, grab/ownership rules, status panel.
- **Mitsuki Nakajima** — QR marker alignment
  ([Marker-Based-Alignments](https://github.com/Mitsuki-Nakajima/Marker-Based-Alignments)):
  `QRMarkerProvider` (single and multi-QR), `AlignmentManager` and the marker-space pose
  scripts; integration of both projects into this repository and the Quest + Editor demo.
