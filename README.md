# AudioSwitch

A Windows utility in development for switching audio output devices with global keyboard shortcuts.

**Stage 1 complete · Pre-release · No downloads yet**

The current executable prints a status message and exits. It does not read or change audio devices, register shortcuts, or run in the background.

## Run the development build

Use Windows and the .NET 10 SDK. From the repository root in PowerShell, run

```powershell
dotnet restore AudioSwitch.slnx
dotnet build AudioSwitch.slnx --no-restore
dotnet run --project src/AudioSwitch --no-build
```

Expected output

```text
AudioSwitch
Development build. Audio switching is not available yet.
```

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
