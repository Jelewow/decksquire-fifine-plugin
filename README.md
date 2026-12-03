<div align="center">

# FIFINE D6 Control Deck Tools

Windows plugins for the FIFINE D6. Switch audio outputs, mute the system microphone, check Caps Lock and battery levels, and control Unity Editor from the deck.

**DeckSquire** combines all eight actions in one plugin for Space.

<img src="plugin/images/muted.png" width="72" alt="Microphone muted">
<img src="docs/images/audio-output.png" width="72" alt="Active audio output">
<img src="plugin/images/caps-lock-on.png" width="72" alt="Caps Lock enabled">
<img src="docs/images/mouse-battery.png" width="72" alt="Mouse battery">
<img src="docs/images/keyboard-battery.png" width="72" alt="Keyboard battery">
<img src="unity/plugin/images/play.png" width="72" alt="Unity Play Mode">

[Download](https://github.com/Jelewow/fifine-d6-control-deck-tools/releases/latest) · [Quick start](#quick-start) · [Audio settings](#audio-output) · [Battery support](#battery-indicators) · [Unity](#unity-editor)

</div>

## Actions

| Plugin | D6 actions |
| --- | --- |
| **Windows** | Toggle the default microphone's mute state, switch between two chosen audio outputs, and see Caps Lock at a glance. |
| **Device Batteries** | Track a keyboard and a mouse. Choose an individual device or use automatic selection. |
| **Unity** | Enter or exit Play Mode, pause or resume, and advance a frame. |

## Quick start

You need a FIFINE D6, Windows 10 or 11, and FIFINE Control Deck 3.10.201.0506 or later. Unity controls also require Unity 6.

Download the ZIP for each plugin you want from [GitHub Releases](https://github.com/Jelewow/fifine-d6-control-deck-tools/releases/latest). To build from source, run the matching commands from the repository root. The build uses the .NET Framework compiler included with Windows.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1 -Plugin Battery
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1 -Plugin Unity
```

1. Extract each downloaded ZIP. If you built from source, use the plugin folders in `dist`.
2. Fully exit Control Deck from the system tray.
3. Copy the plugin folders into `%APPDATA%\HotSpot\StreamDock\plugins`.
4. Reopen Control Deck and drag the actions you want onto the D6. Select a key on the layout to open its settings. [Stream Dock SDK installation guide](https://sdk.key123.vip/en/guide/get-started.html)

| Plugin | Plugin folder |
| --- | --- |
| Windows | `local.fifine.micmute.sdPlugin` |
| Device Batteries | `local.fifine.battery.sdPlugin` |
| Unity | `local.fifine.unitycontrols.sdPlugin` |

### DeckSquire for Space

Build the combined installer from the repository root.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1 -Plugin DeckSquire
```

Upload `dist/decksquire/local.fifine.micmute.sdPlugin` as the DeckSquire installer. The same file can be installed from Windows by opening it with Control Deck. Keep the installer filename so it matches the package folder.

The [Space listing kit](docs/space/README.md) contains the upload files and listing text.

DeckSquire uses the existing Windows action IDs, so assigned microphone, audio output, and Caps Lock keys keep their settings. To move keys from the individual Battery and Unity plugins to DeckSquire, assign the corresponding actions from the **DeckSquire** category.

For Unity actions, open the key settings in Control Deck and follow the setup instructions to add the bundled package to each Unity 6 project.

## Windows controls

### Audio output

1. Add **Audio Output** from the **Windows** category, then select that key in Control Deck.
2. Choose two different Windows devices under **First output** and **Second output**.
3. Click **Save**. Use **Refresh list** after connecting another output.

![Audio Output settings in Control Deck with two selected Windows playback devices](docs/images/control-deck-audio-output.png)

For example, set the first output to your speakers and the second to your headphones. Press the D6 key to switch between them. The key draws the active device's name from Windows and follows changes made in Windows Settings. If another output is active, the key selects the first available device from the chosen pair.

The key changes the default output for both regular audio and communications. In TeamSpeak, select **Default** for playback to follow these changes. Profiles using the original SIMGOT/Redmi pair can start with those devices whenever Windows can find them. [Windows communications devices](https://learn.microsoft.com/en-us/windows/win32/coreaudio/using-the-communication-device)

### Microphone and Caps Lock

- **Windows Microphone** toggles the Windows default input. **ON** is unmuted, **MUTED** is muted, and **N/A** means the input is unavailable. The key also follows mute changes from Windows. [Windows endpoint volume](https://learn.microsoft.com/en-us/windows/win32/api/endpointvolume/nn-endpointvolume-iaudioendpointvolume)
- **Caps Lock** turns red and shows **ON** when enabled, and shows **OFF** when disabled. The label updates automatically when Caps Lock changes in Windows. Pressing the D6 key refreshes the display.

## Battery indicators

Add **Mouse Battery** or **Keyboard Battery** from **Device Batteries**. Open the key settings and choose **Automatic** or a specific device.

![Mouse Battery settings in Control Deck with automatic device selection](docs/images/control-deck-mouse-battery.png)

The keys get a reading when they appear or when you select a different device, then refresh about once a minute while visible. **CHARGING** means the device reports that it is charging. **CACHED** marks the last known percentage, and **NO DATA** means no reading is available.

Battery indicators work with mice and keyboards that report a battery percentage to Windows, regardless of brand. Support depends on what the device or its driver reports over the current connection.

| Connection | How readings are obtained |
| --- | --- |
| Bluetooth | Windows battery properties for devices that expose battery data. |
| USB or 2.4 GHz receiver | Windows battery properties when the driver exposes them, or a built-in reader for the model. |

We tested the battery indicators on the **I/O Aurora** and **Keychron Q1 HE**. Both have dedicated readers for USB and 2.4 GHz. The Q1 HE requires compatible firmware for those modes. [Battery guide](battery/README.md)

## Unity Editor

The Unity build bundles the D6 plugin and a local Editor package. Add `unity/package/package.json` to each project through **Package Manager → Add package from disk**, then assign **Play Mode**, **Pause**, and **Next Frame** from the **Unity** category. The controls work in the background with one Editor open. With several projects open, they target the focused Editor. [Unity setup guide](unity/README.md)

## Troubleshooting

- **An audio output is missing.** Check that it is enabled in **Windows Settings → System → Sound**, then refresh the list on the D6 key.
- **A battery key shows a cached reading.** Wake the peripheral and wait for the next automatic update. Battery reporting can vary with the connection used for the same device.
- **Control Deck still shows an old version.** Exit it from the tray, replace the plugin folder with the new build, and reopen it.

## Project layout

- `src/` and `plugin/` contain the Windows plugin and its D6 artwork.
- `battery/` contains device discovery, battery readers, and battery artwork.
- `unity/` contains the D6 plugin and the Unity Editor package.
- `inspector/` contains the settings page shared by the audio and battery actions.
