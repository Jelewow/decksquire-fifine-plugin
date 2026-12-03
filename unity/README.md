# Unity controls for FIFINE D6

- **Play Mode** runs the project in Unity Editor. Press it again to return to Edit Mode.
- **Pause** pauses or resumes Play Mode.
- **Next Frame** advances one frame and leaves Play Mode paused. [Unity Editor toolbar](https://docs.unity.com/en-us/engine/6000.0/manual/unity-editor/editor-navigating-managing/toolbar)

With one Unity Editor open, the keys also work in the background. With several projects open, they control the focused Editor.

## Installation

You need Windows 10 or 11, Unity 6, and FIFINE Control Deck 3.10.201.0506 or later.

For DeckSquire, add `%APPDATA%\HotSpot\StreamDock\plugins\local.fifine.micmute.sdPlugin\unity-package\package.json` through **Package Manager → Add package from disk** in each Unity project. Assign **Play Mode**, **Pause**, or **Next Frame** from the **DeckSquire** category. The key settings also show the package path.

1. Extract the archive. In each Unity project, open **Package Manager → + → Add package from disk** and select `package/package.json` from the archive. Use `unity/package/package.json` when installing from the repository. [Install a local Unity package](https://docs.unity.com/en-us/engine/6000.0/manual/packages-list/managing-packages-window/upm-ui-actions/upm-ui-local)
2. Fully exit Control Deck from the system tray. Copy `local.fifine.unitycontrols.sdPlugin` from the archive to `%APPDATA%\HotSpot\StreamDock\plugins` and reopen Control Deck.
3. Drag **Play Mode**, **Pause**, and **Next Frame** from the **Unity** category onto the D6.

The key shows a checkmark when Unity accepts a command. An exclamation mark means the Editor is unavailable or cannot run the action in its current state.

## Build

Run this from the repository root.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1 -Plugin Unity
```

The build produces a ZIP in `dist` containing the Control Deck plugin, the Unity Editor package, and this guide.
