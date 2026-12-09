# Mouse, keyboard, and gamepad battery indicators

The **Device Batteries** category contains **Mouse Battery**, **Keyboard Battery**, and **Gamepad Battery**. Select a key in Control Deck, choose **Automatic** or a specific device, and click **Save**.

## Devices and connections

A mouse, keyboard, or gamepad can appear in the list when Windows identifies its device type and exposes a battery percentage. Bluetooth accessories commonly use the Battery Service. Windows can also expose battery data supplied by a USB or 2.4 GHz receiver's driver. [Microsoft Bluetooth battery guidelines](https://learn.microsoft.com/en-us/windows-hardware/design/accessory-guidelines/bluetooth-accessory-guidelines/bluetooth-accessory-guidelines-battery-profiles-services)

Automatic selection prefers a working dedicated reader, then a Windows-reported device of the relevant type. Use the device list to pin a specific peripheral when several are connected. Refresh the list after changing connections if Windows creates a separate device entry.

**Gamepad Battery** also checks Windows Gaming Input and XInput. Some controllers report charge in steps, which the key displays as **EMPTY**, **CRITICAL**, **LOW**, **MEDIUM**, or **FULL**. A receiver that exposes the controller as wired may leave the key at **NO DATA**. An **XInput Controller** entry follows its player slot, which Windows can assign to a different controller after reconnection. [Windows Gaming Input battery reports](https://learn.microsoft.com/en-us/windows/uwp/gaming/input-practices-for-games#get-the-state-of-the-battery) · [XInput battery levels](https://learn.microsoft.com/en-us/windows/win32/api/xinput/ns-xinput-xinput_battery_information)

The **Thunderobot G70** in Bluetooth XInput mode uses a direct KeyLinker query. The key displays the controller's four-step gauge as **1/4** through **4/4**. A temporarily unavailable KeyLinker reading follows the same **CACHED** and **NO DATA** rules. [KeyLinker frame and power-status reference](https://github.com/AmjadAAYD/x20ctl/blob/6b7fe08ea5a2b969077753bdfa1c9da95edd2b80/x20ctl/protocol.py)

### Tested devices with dedicated readers

- **I/O Aurora.** The dedicated reader queries the USB cable and 2.4 GHz receiver, preferring the cable when both are available. The reader shows the charging state when it is present in the report. 2.4 GHz has been tested on the physical mouse. [Compx battery protocol](https://github.com/sopparus/hitscan-battery#protocol)
- **Keychron Q1 HE ANSI Knob.** The dedicated reader uses compatible modified firmware for USB and Keychron Link 2.4 GHz. In cable mode, it can also show charging. Bluetooth readings can come from Windows. [Q1 HE battery firmware](https://github.com/OutersGIT/q1he-battery-firmware)

## Reading the key

- **Percentage or level** is the latest reading from the device.
- **CHARGING** means the reader reports charging.
- **CACHED** marks the last known reading for that device when a new reading is unavailable.
- **NO DATA** means the plugin has no stored reading for the selected source.

A key gets a reading when it appears or when you select a different device. It then refreshes about once a minute while visible. Readings with a stable device ID are cached between Control Deck restarts.

## Keychron firmware for USB and 2.4 GHz

The compatible binary is `keychron_q1_he_ansi_encoder_keychron.bin` for the **Q1 HE ANSI Knob** with USB ID `3434:0B10`. Back up your key assignments and keep the stock firmware before flashing the keyboard. [Firmware and flashing instructions](https://github.com/OutersGIT/q1he-battery-firmware/tree/03207a6de186d59f87b351f1326497578e0ae00c#flash-the-prebuilt-firmware-recommended-for-testers) · [Stock Keychron firmware](https://www.keychron.com/pages/firmware-and-json-files-of-the-keychron-qmk-q-he-and-q-he-8k-series-keyboards)

After flashing, select the Keychron reader and check the D6 in **Cable** mode. To check wireless reporting, select **2.4G**, unplug the keyboard cable, and wait for the next automatic update. Wake the keyboard if it has gone to sleep.

## Build and install

Run this from the repository root.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1 -Plugin Battery
```

The build produces `dist/local.fifine.battery.sdPlugin` and a ZIP. Follow the [quick start](../README.md#quick-start) to install it in Control Deck.
