<div align="center">

<img src="docs/space/assets/decksquire-avatar.png" width="96" height="96" alt="DeckSquire robot mascot">

# DeckSquire

Nine actions for the FIFINE AmpliGame D6 and compatible MiraBox Stream Dock controllers on Windows. Switch audio outputs, mute your mic, monitor Caps Lock and peripheral batteries, and control Unity Editor from the deck.

[![Get DeckSquire on MiraBox Space](https://img.shields.io/badge/MiraBox%20Space-Get%20DeckSquire-5060C7?style=flat&labelColor=30363D)](https://space.mirabox.net/product/20261204000419?lang=en)
[![FIFINE AmpliGame D6 compatibility](https://img.shields.io/badge/FIFINE-AmpliGame%20D6-287A7C?style=flat&labelColor=30363D)](#device-compatibility)
[![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%2F%2011-0078D4?style=flat&labelColor=30363D)](#quick-start)
[![Unity 6 Editor controls](https://img.shields.io/badge/Unity-6-545A69?style=flat&labelColor=30363D&logo=unity&logoColor=white)](#unity-editor)

[Quick start](#quick-start) · [Device compatibility](#device-compatibility) · [GitHub Packages](#github-packages) · [Audio settings](#audio-output) · [Battery support](#battery-indicators) · [Unity setup](#unity-editor)

</div>

![DeckSquire robot with the Windows controls, battery indicators, and Unity actions](docs/space/assets/decksquire-overview.png)

## Actions

| Feature | Keypad actions |
| --- | --- |
| **Windows** | Toggle the default microphone's mute state, switch between two chosen audio outputs, and see Caps Lock at a glance. |
| **Device Batteries** | Track a keyboard, mouse, and gamepad. Choose an individual device or use automatic selection. |
| **Unity** | Enter or exit Play Mode, pause or resume, and advance a frame. |

## Device compatibility

DeckSquire runs on Windows 10 and 11 and uses MiraBox SDK keypad actions. The installer requires a compatible FIFINE Control Deck or MiraBox Stream Dock Windows build at version `3.10.201.0506` or later.

- **FIFINE AmpliGame D6 Pro** is the model used to test the actions.
- **MiraBox 293V3, XL, H1 Pro, 293S, N3, N4, and N4 Pro** are expected to work with Stream Dock `3.10.203` on Windows. MiraBox lists the corresponding device families for that release. [MiraBox software downloads](https://mirabox.net/pages/download)
- **MiraBox M3, M18, N1, Mini, and MiniW** require a version check for the specific model. Use a Windows Stream Dock build that supports the device and meets the installer minimum. The `3.10.195.1021` Streamdock-Game build listed for the M18 is below that minimum. [Model-specific downloads](https://mirabox.net/pages/download)

## Quick start

You need a [compatible controller](#device-compatibility) and its Windows software. Unity controls also require Unity 6.

### Install DeckSquire

To get DeckSquire through the MiraBox Space web marketplace, open the listing and select **Get**. [DeckSquire on Space](https://space.mirabox.net/product/20261204000419?lang=en)

The manual installer for **DeckSquire 1.4.2** includes **Gamepad Battery**.

1. Download the [DeckSquire 1.4.2 installer](https://github.com/Jelewow/decksquire-fifine-plugin/releases/download/v1.4.2/local.fifine.micmute.sdPlugin) and open it with Control Deck.
2. Drag the actions you want from **DeckSquire** onto your controller. Select a key in the layout to open its settings.
3. If you use the Unity actions, follow the [Unity Editor setup](#unity-editor) in each project.

Existing microphone, audio output, and Caps Lock keys keep their settings. If you use the standalone battery or Unity plugins, reassign their keys from **DeckSquire** to use the combined plugin.

### Install standalone plugins

Download a standalone ZIP below. Device Batteries and Unity are also available from [GitHub Packages](#github-packages).

1. Extract each downloaded ZIP. If you built from source, use the plugin folders in `dist`.
2. Fully exit Control Deck from the system tray.
3. Copy the plugin folders into `%APPDATA%\HotSpot\StreamDock\plugins`.
4. Reopen Control Deck and drag the actions you want onto the D6. Select a key on the layout to open its settings. [Stream Dock SDK installation guide](https://sdk.key123.vip/en/guide/get-started.html)

| Plugin | Download | Plugin folder |
| --- | --- | --- |
| Windows | [1.3.1 ZIP](https://github.com/Jelewow/decksquire-fifine-plugin/releases/download/v1.0.0/fifine-mic-mute-1.3.1.zip) | `local.fifine.micmute.sdPlugin` |
| Device Batteries | [1.2.4 ZIP](https://github.com/Jelewow/decksquire-fifine-plugin/releases/download/v1.4.2/fifine-battery-indicators-1.2.4.zip) | `local.fifine.battery.sdPlugin` |
| Unity | [1.0.1 ZIP](https://github.com/Jelewow/decksquire-fifine-plugin/releases/download/v1.0.0/fifine-unity-controls-1.0.1.zip) | `local.fifine.unitycontrols.sdPlugin` |

### GitHub Packages

GitHub Packages hosts the same standalone ZIP files as GitHub Releases. [Battery 1.2.4](https://github.com/Jelewow/decksquire-fifine-plugin/pkgs/container/decksquire-battery) · [Unity 1.0.1](https://github.com/Jelewow/decksquire-fifine-plugin/pkgs/container/decksquire-unity)

Install ORAS, then run the command for the plugin you want to download its ZIP to the current directory. [ORAS installation guide](https://oras.land/docs/installation/)

```powershell
oras pull ghcr.io/jelewow/decksquire-battery:1.2.4
oras pull ghcr.io/jelewow/decksquire-unity:1.0.1
```

Extract the ZIP and follow the [standalone installation steps](#install-standalone-plugins). The Unity ZIP also contains the [Editor package](#unity-editor) for your Unity project.

### Build from source

Run the matching command from the repository root. The build uses the .NET Framework compiler included with Windows.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1 -Plugin DeckSquire
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1 -Plugin Battery
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1 -Plugin Unity
```

The DeckSquire build writes the installer to `dist/decksquire/local.fifine.micmute.sdPlugin`. The standalone builds write their plugin folders and ZIPs to `dist`.

## Windows controls

### Audio output

1. Add **Audio Output** from **DeckSquire** or the standalone **Windows** category, then select that key in Control Deck.
2. Choose two different Windows devices under **First output** and **Second output**.
3. Click **Save**. Use **Refresh list** after connecting another output.

![Audio Output settings in Control Deck with two selected Windows playback devices](docs/space/assets/control-deck-audio-output.png)

For example, set the first output to your speakers and the second to your headphones. Press the D6 key to switch between them. The key draws the active device's name from Windows and follows changes made in Windows Settings. If another output is active, the key selects the first available device from the chosen pair.

The key changes the default output for both regular audio and communications. In TeamSpeak, select **Default** for playback to follow these changes. Profiles using the original SIMGOT/Redmi pair can start with those devices whenever Windows can find them. [Windows communications devices](https://learn.microsoft.com/en-us/windows/win32/coreaudio/using-the-communication-device)

### Microphone and Caps Lock

- **Windows Microphone** toggles the default input devices for recording and voice calls. **MUTED** means all those inputs are muted. **ON** means at least one is unmuted. **N/A** means the key couldn't read or change their state. The key follows mute changes from Windows. [Windows endpoint volume](https://learn.microsoft.com/en-us/windows/win32/api/endpointvolume/nn-endpointvolume-iaudioendpointvolume)
- **Caps Lock** turns red and shows **ON** when enabled, and shows **OFF** when disabled. The label updates automatically when Caps Lock changes in Windows. Pressing the D6 key refreshes the display.

## Battery indicators

Add **Mouse Battery**, **Keyboard Battery**, or **Gamepad Battery** from **DeckSquire** or the standalone **Device Batteries** category. Open the key settings and choose **Automatic** or a specific device.

![Mouse Battery settings in Control Deck with automatic device selection](docs/space/assets/control-deck-mouse-battery.png)

The keys get a reading when they appear or when you select a different device, then refresh about once a minute while visible. **CHARGING** means the device reports that it is charging. **CACHED** marks the last known reading, and **NO DATA** means no reading is available.

| Connection | How readings are obtained |
| --- | --- |
| Bluetooth | Windows battery properties, supported game controller reports, or a direct KeyLinker reading on the Thunderobot G70. |
| USB or 2.4 GHz receiver | Windows battery properties, supported game controller reports, or a built-in reader for the model. |

We tested the battery indicators on the **I/O Aurora** and **Keychron Q1 HE**. Both have dedicated readers for USB and 2.4 GHz. The Q1 HE requires compatible firmware for those modes. [Battery guide](battery/README.md)

### Gamepad Battery

For the **Thunderobot G70**, set the controller to **X** and connect it over Bluetooth. We tested the direct KeyLinker reading in this mode. The key displays **1/4** through **4/4**, matching the controller's four-step gauge. Other gamepads can report a percentage or levels such as **LOW** or **FULL** through Windows. [Battery guide](battery/README.md#devices-and-connections) · [Windows gamepad battery reporting](https://learn.microsoft.com/en-us/windows/uwp/gaming/input-practices-for-games#get-the-state-of-the-battery)

## Unity Editor

![DeckSquire Play Mode, Pause, and Next Frame keys with the Unity 6 setup panel](docs/space/assets/control-deck-unity.png)

In each Unity 6 project, open **Package Manager → Add package from disk** and select `package.json` from the plugin you installed.

- **DeckSquire** · `%APPDATA%\HotSpot\StreamDock\plugins\local.fifine.micmute.sdPlugin\unity-package\package.json`. The key settings also show this path.
- **Standalone Unity ZIP** · `package/package.json` in the extracted ZIP. Keep that folder where Unity can access it.
- **Repository checkout** · `unity/package/package.json`.

Assign **Play Mode**, **Pause**, and **Next Frame** from **DeckSquire** or the standalone **Unity** category. The controls work in the background with one Editor open. With several projects open, they target the focused Editor. [Unity setup guide](unity/README.md)

## Troubleshooting

- **An audio output is missing.** Check that it is enabled in **Windows Settings → System → Sound**, then refresh the list on the D6 key.
- **A battery key shows a cached reading.** Wake the peripheral and wait for the next automatic update. Battery reporting can vary with the connection used for the same device.
- **Control Deck still shows an old version.** Exit it from the tray, replace the plugin folder with the new build, and reopen it.

## Project layout

- `src/` and `plugin/` contain the Windows plugin and its D6 artwork.
- `battery/` contains device discovery, battery readers, and battery artwork.
- `unity/` contains the D6 plugin and the Unity Editor package.
- `inspector/` contains the settings page shared by the audio and battery actions.
