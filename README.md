# AudioSwitch

Switch the default Windows playback device from the terminal while keeping calls on their current output.

**Console prototype** · C# · .NET 10 · Windows 11 x64 · [MIT](LICENSE)

AudioSwitch lists active outputs and shows which ones Windows uses for console audio, media and calls. After a switch, it reads all three defaults back and reports any mismatch. Apps with a manually selected output may keep using it.

Global shortcuts work while the console is open. AudioSwitch remembers the selected devices and shortcuts between runs. There are no packaged releases yet. A tray interface is on the [roadmap](ROADMAP.md).

## Run the development build

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows. Open PowerShell in the repository root and run

```powershell
dotnet restore AudioSwitch.slnx
dotnet build AudioSwitch.slnx --no-restore
dotnet run --project src/AudioSwitch --no-build -- --list
```

The `--list` option only reads the current configuration. Example with separate call audio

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

## Switch outputs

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

To select both devices again, stop the running instance and run

```powershell
dotnet run --project src/AudioSwitch -- --configure
```

This keeps your current shortcuts unless you supply three new ones. Setup starts hotkey mode and saves only after all registrations succeed. A conflict or cancellation leaves the previous file intact. The single-switch and `--list` modes do not use this file.

If an endpoint is unavailable, reconnect it and restart or explicitly reassign the pair. Names and list positions never substitute for IDs. If the JSON is malformed, completing setup preserves the old file as a uniquely named backup. Unsupported schema versions are left untouched.

## Design and privacy

The prototype uses Windows Core Audio and has no third-party package dependencies. Switching relies on the undocumented `IPolicyConfig` interface, which may change in a Windows update. The local file `%LOCALAPPDATA%\AudioSwitch\settings.json` contains endpoint IDs, names and shortcuts. Keep it and its backups private. Review console output before sharing screenshots or logs.

See the [architecture](docs/architecture.md), [roadmap](ROADMAP.md), and [changelog](CHANGELOG.md).

## License

[MIT](LICENSE)
