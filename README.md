# AudioSwitch

Switch the default Windows playback device from the terminal while keeping calls on their current output.

**Console prototype** · C# · .NET 10 · Windows 11 x64 · [MIT](LICENSE)

AudioSwitch lists active outputs and shows which ones Windows uses for console audio, media and calls. After a switch, it reads all three defaults back and reports any mismatch. Apps with a manually selected output may keep using it.

There are no packaged releases yet. Global shortcuts and a tray interface are on the [roadmap](ROADMAP.md).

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

Numbers reflect the current list order. Endpoint IDs stay in memory. With no active outputs the app prints `No active playback devices found.` and exits successfully.

## Switch outputs

```powershell
dotnet run --project src/AudioSwitch --no-build
```

Enter the number of the desired output or enter `0` to cancel. A selection changes Windows defaults immediately and persists after exit. To switch back, run the app again and select the original device.

AudioSwitch checks the selected endpoint ID again before switching and reads all three roles back afterward. If verification fails, inspect the current settings with `--list`. A partial change is possible. Exit codes are 0 for success or cancellation, 1 for an audio failure and 2 for invalid arguments.

## How the prototype evolved

| Commit | Milestone | What to look for |
| --- | --- | --- |
| `c28cd8e` | Project setup | A minimal Windows console project and build conventions. |
| `1b6d1c0` | Design | The original architecture, roadmap and MIT license. |
| `792d05e` | Device discovery | Read-only enumeration and role matching by endpoint ID. |
| `64fd11a` | Output switching | Selection by number, endpoint revalidation and role verification. |

Open the repository's commit history to inspect each change. In a local clone, run `git log --reverse --oneline` for the timeline or `git show 64fd11a` for the switching implementation.

Development is AI-assisted. The [agent instructions](AGENTS.md) describe the workflow. The maintainer tested device selection and switching on Windows 11 x64. Windows 10 compatibility remains unverified.

## Planned workflow

Choose two playback devices on first launch. Assign a shortcut to each device and one to switch between them. The proposed defaults are configurable.

| Shortcut | Action |
| --- | --- |
| Ctrl + Alt + 1 | Select the first assigned output |
| Ctrl + Alt + 2 | Select the second assigned output |
| Ctrl + Alt + 3 | Toggle between the assigned outputs |

Changing the communications output will be optional.

## Design and privacy

The prototype uses Windows Core Audio and has no third-party package dependencies. Switching relies on the undocumented `IPolicyConfig` interface, which may change in a Windows update. The app does not save endpoint IDs. Console output contains local device names, so review it before sharing screenshots or logs.

See the [architecture](docs/architecture.md), [roadmap](ROADMAP.md), and [changelog](CHANGELOG.md).

## License

[MIT](LICENSE)
