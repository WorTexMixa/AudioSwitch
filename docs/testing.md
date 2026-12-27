# Testing AudioSwitch

Run these commands from the repository root on Windows with the .NET 10 SDK. Exit any copy running from the target build directory first.

```powershell
dotnet restore AudioSwitch.slnx
dotnet build AudioSwitch.slnx --no-restore -warnaserror
dotnet test AudioSwitch.slnx --no-build
dotnet build AudioSwitch.slnx -c Release --no-restore -warnaserror
dotnet test AudioSwitch.slnx -c Release --no-build
```

The stage 9 run passed 41 cases in both configurations. The xUnit project uses synthetic endpoint IDs, simulated role reads and writes, and temporary settings directories. It never registers global shortcuts or changes playback. The application has no runtime dependency on xUnit.

## Review findings

- A newer settings schema with a different device structure could enter corrupt-file recovery. A failing regression test reproduced this. The reader now checks the version before mapping device fields.
- Removing an endpoint during enumeration could hide all outputs. Skip only the affected item on missing or invalidated device errors. Tests check the error codes. Physical unplug timing still needs a hardware check.
- An audio event could read endpoints twice with settings open. Both views now share one snapshot. Menu items are reused and receive the current endpoint ID on every refresh.

## Local measurements

Windows 11 x64, Release, four active outputs. A local diagnostic harness called `TrayContext.RefreshOutputs` with the editor closed and two synthetic assignments. It read real endpoints without switching. After 25 warm-up calls, each run measured three batches of 100 calls using Stopwatch and GC.GetAllocatedBytesForCurrentThread.

| Median | Stage 8 (7df6406) | Stage 9 |
| --- | ---: | ---: |
| Managed bytes allocated per refresh | 16,936 | 2,856 |
| Elapsed time per 100 refreshes | 1,149.4 ms | 1,120.2 ms |

The allocation reduction was 83%. This measures temporary allocations on the UI thread. It does not predict total RAM savings. Timing varied between batches. GDI and USER object counts both stayed at 15 across the stage 9 refresh run.

A separate 60-second idle sample used a hidden tray context with Windows audio callbacks and no registered shortcuts. CPU time increased by 0.016 seconds and working set went from 44.0 to 45.2 MiB. This short sample cannot establish long-term memory stability. The diagnostic harness is local and separate from the automated tests.

## Windows checklist

### First hosted build

[Windows build #1](https://github.com/WorTexMixa/AudioSwitch/actions/runs/52089219266) ran on push for commit `1db1ef8`. Release built with zero warnings and errors. All 41 tests passed. The downloaded ZIP matched the SHA-256 digest in the job log and contained only `AudioSwitch.exe`. On the development PC, `--version` reported the expected commit and `--list` succeeded.

The maintainer also ran a locally published executable on another PC. Its installed runtimes and offline status were not verified. Repeat the checks below with the hosted artifact before release.

### Standalone build

1. Follow the [standalone build instructions](../README.md#standalone-windows-x64-build). Confirm the output folder contains only `AudioSwitch.exe`.
2. After the first hosted build, download its artifact and extract it on a clean Windows x64 machine without .NET 10. Disconnect from the network.
3. Run `.\AudioSwitch.exe --version` and confirm a successful exit without a runtime installation prompt. Run `.\AudioSwitch.exe --list` with Windows Audio enabled.
4. Start the executable from Explorer. Check the first-run settings, tray icon and clean exit.

### Interactive checks

Use a safe volume and record the original defaults and preferences before testing. Restore them afterwards. Keep private settings and endpoint IDs out of reports.

- [ ] Launch twice. Verify one tray icon and one active set of shortcuts. Exit and confirm another launch can reclaim the shortcuts.
- [ ] Try a shortcut held by another application. Check the conflict message and verify the previous shortcuts still work after cancelling.
- [ ] Disconnect and reconnect a USB or Bluetooth device with settings open. Confirm offline status, preserved assignments and recovery. Check that a different ID requires explicit selection.
- [ ] Reopen Other outputs after adding or removing a device. Check the selected label against the actual Windows output.
- [ ] Switch with communications disabled and enabled. Check all roles with `--list`. Verify notification preferences after a real change and repeat the same selection.
- [ ] Move settings between displays with different scaling. Check text, toggles and shortcut recording in both themes.
- [ ] Enable startup from a stable executable path, sign out and back in, then verify a single tray instance. Disable startup and verify the next sign-in.
