# AudioSwitch

[![Windows build](https://github.com/WorTexMixa/AudioSwitch/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/WorTexMixa/AudioSwitch/actions/workflows/build.yml)
[![License MIT](https://img.shields.io/badge/license-MIT-097a68)](LICENSE)

Switch between speakers and headphones with a shortcut, even while another app has focus. Keep calls on a separate output or switch them along with media.

**Windows x64 preview** · C# · .NET 10 · WinForms

[Download and install](docs/guide.md) · [Remove AudioSwitch](docs/guide.md#remove-audioswitch) · [Build from source](#run-the-development-build) · [Test results](docs/testing.md) · [Roadmap](ROADMAP.md)

### Watch AudioSwitch in action

Switch between speakers and headphones using keyboard shortcuts or the system tray in this 25-second demo with English narration.

https://github.com/user-attachments/assets/bf89bf30-d725-48df-b4f5-9e812ce6404a

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/settings-dark.png">
  <img src="docs/screenshots/settings-light.png" alt="AudioSwitch settings with two example outputs, their shortcuts and the toggle shortcut" width="706">
</picture>

## Try it in a minute

1. [Download a Windows x64 build](docs/guide.md), extract the ZIP and double-click `AudioSwitch.exe`.
2. Choose two connected playback devices and select **Save changes**. The app stays in the system tray.
3. Use **Ctrl + Alt + 1** for the first device, **Ctrl + Alt + 2** for the second or **Ctrl + Alt + 3** to toggle. All three shortcuts are configurable.

Right-click the tray icon to try another output without changing the pair. AudioSwitch works offline, listens for Windows device events and keeps settings on this PC. It checks the default roles after each switch. Apps with a manually selected output may keep using it.

**Compatibility** · Tested on Windows 11 x64. Windows 10 remains unverified. Builds are unsigned. See [known limitations](docs/guide.md#limitations).

## Run the development build

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows. Open PowerShell in the repository root and run

```powershell
dotnet restore AudioSwitch.slnx
dotnet build AudioSwitch.slnx --no-restore -warnaserror
dotnet test AudioSwitch.slnx --no-build
dotnet run --project src/AudioSwitch --no-build -- --list
```

The [test suite](docs/testing.md) uses simulated endpoints and temporary settings. The `--list` option only reads the current configuration. Example with separate call audio

```text
AudioSwitch

Available playback devices: 2
Current output: Speakers

[1] Speakers
    Default for: Console, Multimedia
[2] Headset
    Default for: Communications
```

`Current output` shows the Windows multimedia default. If no listed device has that role, the summary shows `Unavailable`. The list still shows the console and communications defaults separately.

Numbers reflect the current list order. The list command never saves endpoint IDs. With no active outputs the app prints `No active playback devices found.` and exits successfully.

## Standalone Windows x64 build

With the .NET 10 SDK installed, run this from the repository root in PowerShell.

```powershell
dotnet publish src/AudioSwitch/AudioSwitch.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -warnaserror -o artifacts/win-x64
./artifacts/win-x64/AudioSwitch.exe --version
./artifacts/win-x64/AudioSwitch.exe --list
```

Copy just `AudioSwitch.exe` to a stable folder before enabling startup. The executable includes the .NET runtime. Double-click it in Explorer to start tray mode. Settings remain in the current user's local application data.

The [Windows build workflow](.github/workflows/build.yml) runs on pushes to main, pull requests targeting main and manual dispatch. It builds Release, runs the tests and checks that the standalone executable can print its version without audio hardware. After a successful run, open **Actions → Windows build → run → Artifacts** and download `AudioSwitch-win-x64`. Extract the ZIP before use. These unsigned development builds expire after 14 days. Releases require separate approval.

## Run in the system tray

On first launch, choose two different connected outputs and three shortcuts in the settings window. Click **Save changes** to start the tray app.

From the repository root, launch the built application in the background.

```powershell
Start-Process -FilePath .\src\AudioSwitch\bin\Debug\net10.0-windows\AudioSwitch.exe -ArgumentList '--tray' -WindowStyle Hidden
```

Look for the turquoise waveform in the notification area or its overflow menu. Hover to see the multimedia output. Right-click to select an assigned device, toggle outputs or choose **Exit**. Disconnected outputs are disabled until they return.

- **Other outputs** switches to another connected device once without replacing your saved pair. Use a direct shortcut to return to the pair.
- **Settings…** edits both device assignments and all three shortcuts. Output labels show the current, connected and offline states. The list updates on Windows audio events. **Refresh** also requests a fresh snapshot.
- Click a shortcut or focus it with **Tab** and press **Space**. Press your new combination, or press **Esc** to stop recording. Switching pauses while settings are open.
- Choose **System**, **Light** or **Dark** for the settings window. **Save changes** updates the theme and bindings without switching the current output. **Cancel** discards edits. If registration or saving fails, the previous configuration stays registered.

Only one controlling instance can run per Windows session. The read-only `--list` command remains available. Exit the tray app before rebuilding or using an interactive console mode.

## Preferences

Open **Settings…** from the tray and choose **Save changes** to apply these options.

| Option | Default | Behavior |
| --- | --- | --- |
| Start with Windows | Off | Starts this copy of AudioSwitch in tray mode when the current user signs in. |
| Show notifications after switching | On | Requests a Windows notification after a verified change from the tray or its hotkeys. Warnings still appear when this is off. |
| Also switch the default communications output | Off | Includes the Windows communications playback role on the next switch. Microphones are never changed. |

Enable startup from the copy you plan to keep. Before moving the executable, turn startup off and save. Enable it again from the new location. Windows startup policies and notification settings can delay or suppress these actions.

The communications preference applies to tray actions, hotkeys and terminal selection. Turning it off preserves the current communications output on future switches. It does not restore an earlier assignment. Voice apps such as Discord may keep using a manually selected device. Choose the appropriate Windows default in the app to follow system changes.

## Switch outputs from the terminal

```powershell
dotnet run --project src/AudioSwitch --no-build
```

Enter the number of the desired output or enter `0` to cancel. A selection changes Windows defaults immediately and persists after exit. To switch back, run the app again and select the original device.

AudioSwitch checks the selected endpoint ID again before switching and reads all three roles back afterward. If verification fails, inspect the current settings with `--list`. A partial change is possible. Exit codes are 0 for success or cancellation, 1 for a runtime failure and 2 for invalid arguments.

## How the prototype evolved

| Commit | Milestone | What to look for |
| --- | --- | --- |
| `c28cd8e` | Project setup | A minimal Windows console project and build conventions. |
| `1b6d1c0` | Design | The original architecture, roadmap and MIT license. |
| `792d05e` | Device discovery | Read-only enumeration and role matching by endpoint ID. |
| `64fd11a` | Output switching | Selection by number, endpoint revalidation and role verification. |

Open the repository's commit history to inspect each change. In a local clone, run `git log --reverse --oneline` for the timeline or `git show 64fd11a` for the switching implementation.

Development is AI-assisted. The [agent instructions](AGENTS.md) describe the workflow. The maintainer tested device selection and switching on Windows 11 x64. Windows 10 compatibility remains unverified.

## Global shortcuts

```powershell
dotnet run --project src/AudioSwitch -- --hotkeys
```

On first use, enter two different device numbers. Their order determines the assignments. Enter `0` to cancel setup. After registration, switch to another app and use the top-row digits. Return to the terminal and press **Ctrl+C** to stop. Subsequent `--hotkeys` runs reuse the saved pair.

| Shortcut | Action |
| --- | --- |
| Ctrl + Alt + 1 | Select the first assigned output |
| Ctrl + Alt + 2 | Select the second assigned output |
| Ctrl + Alt + 3 | Toggle between the assigned outputs |

Toggle checks the current multimedia default on every press. If it is outside the pair, choose one of the two direct shortcuts first. A disconnected target is never replaced by another device. Restart setup if its ID changes.

To change and save all three combinations, pass them in first, second, toggle order.

```powershell
dotnet run --project src/AudioSwitch -- --hotkeys Ctrl+Shift+7 Ctrl+Shift+8 Ctrl+Shift+9
```

Use Ctrl or Alt or both, optional Shift, and one letter (A–Z) or digit (0–9). Ctrl+C is reserved. If a combination is in use, registration stops and any shortcuts acquired during setup are released. Choose another combination and retry.

## Local settings

To select both devices again from the terminal, stop the running instance and run

```powershell
dotnet run --project src/AudioSwitch -- --configure
```

This keeps your current shortcuts unless you supply three new ones. Setup starts hotkey mode and saves only after all registrations succeed. A conflict or cancellation leaves the previous file intact. Single-switch mode reads the communications preference. The `--list` command ignores the file.

If an endpoint is unavailable, reconnect it and restart or explicitly reassign the pair. Names and list positions never substitute for IDs. If the JSON is malformed, completing setup preserves the old file as a uniquely named backup. Unsupported schema versions are left untouched.

## Design and privacy

The prototype uses Windows Core Audio and has no third-party package dependencies. Switching relies on the undocumented `IPolicyConfig` interface, which may change in a Windows update. The local file `%LOCALAPPDATA%\AudioSwitch\settings.json` contains endpoint IDs, names and shortcuts. Keep it and its backups private. Review console output before sharing screenshots or logs.

See the [architecture](docs/architecture.md), [roadmap](ROADMAP.md), and [changelog](CHANGELOG.md).

## License

[MIT](LICENSE)
