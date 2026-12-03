<div align="center">

# FIFINE D6 Control Deck Tools

Windows plugins for the FIFINE D6. Switch audio outputs, mute the system microphone, check Caps Lock and battery levels, and control Unity Editor from the deck.

<img src="plugin/images/muted.png" width="72" alt="Microphone muted">
<img src="plugin/images/output-redmi.png" width="72" alt="Active audio output">
<img src="plugin/images/caps-lock-on.png" width="72" alt="Caps Lock enabled">
<img src="battery/plugin/images/mouse.png" width="72" alt="Mouse battery">
<img src="battery/plugin/images/keyboard.png" width="72" alt="Keyboard battery">
<img src="unity/plugin/images/play.png" width="72" alt="Unity Play Mode">

[Quick start](#quick-start) · [Audio settings](#audio-output) · [Battery support](#battery-indicators) · [Unity](#unity-editor)

</div>

## Actions

| Plugin | D6 actions |
| --- | --- |
| **Windows** | Toggle the default microphone's mute state, switch between two chosen audio outputs, and see Caps Lock at a glance. |
| **Device batteries** | Track a keyboard and a mouse. Choose an individual device or use automatic selection. |
| **Unity** | Enter or exit Play Mode, pause or resume, and advance a frame. |

## Quick start

You need a FIFINE D6, Windows 10 or 11, and FIFINE Control Deck 3.10.201.0506 or later. Unity controls also require Unity 6.

Build the plugins you want from the repository root. The build uses the .NET Framework compiler included with Windows.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1 -Plugin Battery
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1 -Plugin Unity
```

1. Fully exit Control Deck from the system tray.
2. Copy the folders you built from `dist` into `%APPDATA%\HotSpot\StreamDock\plugins`. Each build also creates a ZIP for distribution.
3. Reopen Control Deck and drag the actions you want onto the D6. Select a key on the layout to open its settings. [Stream Dock SDK installation guide](https://sdk.key123.vip/en/guide/get-started.html)

| Build | Plugin folder |
| --- | --- |
| Default | `local.fifine.micmute.sdPlugin` |
| `-Plugin Battery` | `local.fifine.battery.sdPlugin` |
| `-Plugin Unity` | `local.fifine.unitycontrols.sdPlugin` |

## Windows controls

### Audio output

1. Add **Вывод звука** from the **Windows** category, then select that key in Control Deck.
2. Choose two different Windows devices under **Первый выход** (first output) and **Второй выход** (second output).
3. Click **Сохранить** (Save). Use **Обновить список** (Refresh list) after connecting another output.

For example, set the first output to your speakers and the second to your headphones. Press the D6 key to switch between them. The key shows the current Windows output, including changes made in Windows Settings. If another output is active, the key selects the first available device from the chosen pair.

The key changes the default output for both regular audio and communications. In TeamSpeak, select **Default** for playback to follow these changes. Profiles using the original SIMGOT/Redmi pair can start with those devices whenever Windows can find them. [Windows communications devices](https://learn.microsoft.com/en-us/windows/win32/coreaudio/using-the-communication-device)

### Microphone and Caps Lock

- **Микрофон Windows** toggles the Windows default input. **ВКЛ** is unmuted, **МУТ** is muted, and **Н/Д** means the input is unavailable. The key also follows mute changes from Windows. [Windows endpoint volume](https://learn.microsoft.com/en-us/windows/win32/api/endpointvolume/nn-endpointvolume-iaudioendpointvolume)
- **Caps Lock** turns red and shows **ВКЛ** when enabled. The label updates automatically when Caps Lock changes in Windows. Pressing the D6 key refreshes the display.

## Battery indicators

Add **Заряд мыши** (mouse battery) or **Заряд клавиатуры** (keyboard battery) from **Заряд устройств**. Open the key settings and choose **Автоматически** (Automatic) or a specific device. The device list includes peripherals that are currently reporting a battery percentage to Windows.

The keys refresh about once a minute while visible. Press a key to refresh immediately. **ПОСЛЕДНИЙ** marks a cached reading and **НЕТ ДАННЫХ** means a reading is unavailable.

| Connection | How readings are obtained |
| --- | --- |
| Bluetooth | Windows battery properties for devices that expose battery data. |
| USB or 2.4 GHz receiver | A compatible Windows battery report or a dedicated reader for the device. |
| I/O Aurora and Keychron Q1 HE | Built-in readers for their supported USB and 2.4 GHz modes. Q1 HE wired and 2.4 GHz readings require compatible firmware. |

See the [battery guide](battery/README.md) for model details and firmware requirements.

## Unity Editor

The Unity build bundles the D6 plugin and a local Editor package. Add `unity/package/package.json` to each project through **Package Manager → Add package from disk**, then assign **Play Mode**, **Пауза** (Pause), and **Следующий кадр** (Next frame) from the **Unity** category. The controls work in the background with one Editor open. With several projects open, they target the focused Editor. [Unity setup guide](unity/README.md)

## Troubleshooting

- **An audio output is missing.** Check that it is enabled in **Windows Settings → System → Sound**, then refresh the list on the D6 key.
- **A battery key shows a cached reading.** Wake the peripheral and press the key to read again. Battery reporting can vary with the connection used for the same device.
- **Control Deck still shows an old version.** Exit it from the tray, replace the plugin folder with the new build, and reopen it.

## Project layout

- `src/` and `plugin/` contain the Windows plugin and its D6 artwork.
- `battery/` contains device discovery, battery readers, and battery artwork.
- `unity/` contains the D6 plugin and the Unity Editor package.
- `inspector/` contains the settings page shared by the audio and battery actions.
