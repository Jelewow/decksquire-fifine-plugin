# DeckSquire on Space

These are the files and listing details for DeckSquire 1.4.0. Upload the installer first, then replace the automatically filled overview with the text below.

## Upload files

- **Product file** · [DeckSquire 1.4.0 installer](1.4.0/local.fifine.micmute.sdPlugin). Keep the filename so it matches the plugin folder inside.
- **Product avatar** · [DeckSquire mascot, 480×480](assets/decksquire-avatar.png).
- **Product imgs** · [Feature overview](assets/decksquire-overview.png), [Audio Output settings](assets/control-deck-audio-output.png), and [Mouse Battery settings](assets/control-deck-mouse-battery.png). All three PNGs use 16:9. The settings images use the Control Deck screenshots from the [project README](../../README.md).

## Listing fields

- **Product Name** · DeckSquire
- **Version** · 1.4.0
- **Language and support language** · English
- **Product type** · Utilities, Audio, Gaming, Development, Monitoring
- **Product author** · The name supplied by the signed-in Space account
- **Support devices** · 293V3, the device option selected for the FIFINE AmpliGame D6 submission.
- **Support system** · Windows
- **Also support Keyboard Plugins** · Off
- **Membership Free** · No
- **Price and VIP price** · 0
- **Related links** · [DeckSquire repository](https://github.com/Jelewow/fifine-d6-control-deck-tools)

## Overview

DeckSquire brings eight actions to the FIFINE AmpliGame D6 in Control Deck.

**Windows controls**

- **Windows Microphone** mutes or unmutes the default microphone and displays its mute state.
- **Audio Output** switches between two playback devices selected in the key settings and shows the active output. The switch applies to Windows audio and communications.
- **Caps Lock** shows whether Caps Lock is on or off. The indicator turns red when Caps Lock is on.

**Battery indicators**

- **Mouse Battery** displays the charge level of a supported mouse.
- **Keyboard Battery** displays the charge level of a supported keyboard.

Choose a device in the key settings or use **Automatic**. The indicators refresh about once a minute while visible. Support depends on the battery data available for the device and connection.

**Unity Editor**

- **Play Mode** enters or exits Play Mode.
- **Pause** pauses or resumes Play Mode.
- **Next Frame** advances one frame in Play Mode.

Requires Windows 10 or 11 and FIFINE Control Deck 3.10.201.0506 or later. Unity actions also require Unity 6 and the bundled Editor package in each project. The Unity key settings show the package path.

## New information

Version 1.4.0 adds mouse and keyboard battery indicators and Unity Editor controls to DeckSquire. The installer includes the Unity Editor package and setup instructions.

## Build from source

Run this from the repository root.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1 -Plugin DeckSquire
```

The build produces `dist/decksquire/local.fifine.micmute.sdPlugin`. The archived installer above is the 1.4.0 build from commit `ad81388` with SHA-256 `8d466bd7d8b74b80ea0868264638291f53b605e171e58eecc1e18ba67734bcb4`.
