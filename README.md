# AudioSwitch

A Windows utility in development for switching audio output devices with global keyboard shortcuts.

**Stage 2 complete · Pre-release · No downloads yet**

The console app lists active playback devices, shows the default output for each Windows audio role and exits. It does not change audio settings. Run it again to refresh the list.

## Run the development build

Use Windows and the .NET 10 SDK. From the repository root in PowerShell, run

```powershell
dotnet restore AudioSwitch.slnx
dotnet build AudioSwitch.slnx --no-restore
dotnet run --project src/AudioSwitch --no-build
```

Example output with separate call audio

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

Windows 11 x64 is the first development target. Windows 10 compatibility remains unverified. The current project has no third-party package dependencies.

## Planned workflow

Choose two playback devices on first launch. Assign a shortcut to each device and one to switch between them. The proposed defaults are configurable.

| Shortcut | Action |
| --- | --- |
| Ctrl + Alt + 1 | Select the first assigned output |
| Ctrl + Alt + 2 | Select the second assigned output |
| Ctrl + Alt + 3 | Toggle between the assigned outputs |

Changing the communications output will be optional. Apps that explicitly select a device may keep using it after the system default changes.

## Design and privacy

AudioSwitch will store device assignments locally and respond to Windows device notifications. A missing device will require reconnection or explicit reassignment. The planned switching mechanism uses an undocumented Windows interface and needs testing on each supported Windows version.

See the [architecture](docs/architecture.md), [roadmap](ROADMAP.md), and [changelog](CHANGELOG.md).

## License

[MIT](LICENSE)
