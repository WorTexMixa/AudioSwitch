# AudioSwitch

A Windows utility in development for switching audio output devices with global keyboard shortcuts.

**Stage 3 complete · Console prototype · No releases yet**

The console app lists active playback devices and lets you change the Windows console and multimedia defaults. It checks that the communications default stays unchanged. Global shortcuts and the tray interface are planned.

## Run the development build

Use Windows and the .NET 10 SDK. From the repository root in PowerShell, run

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

Tested on Windows 11 x64. Windows 10 compatibility remains unverified. The current project has no third-party package dependencies.

## Planned workflow

Choose two playback devices on first launch. Assign a shortcut to each device and one to switch between them. The proposed defaults are configurable.

| Shortcut | Action |
| --- | --- |
| Ctrl + Alt + 1 | Select the first assigned output |
| Ctrl + Alt + 2 | Select the second assigned output |
| Ctrl + Alt + 3 | Toggle between the assigned outputs |

Changing the communications output will be optional. Apps that explicitly select a device may keep using it after the system default changes.

## Design and privacy

AudioSwitch will store device assignments locally and respond to Windows device notifications. A missing device will require reconnection or explicit reassignment. Switching uses an undocumented Windows interface and needs testing on each supported Windows version.

See the [architecture](docs/architecture.md), [roadmap](ROADMAP.md), and [changelog](CHANGELOG.md).

## License

[MIT](LICENSE)
