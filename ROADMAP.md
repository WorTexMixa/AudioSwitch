# Roadmap

## Console prototype · 0.1.0 target

- [x] 0. Inspect the development environment and evaluate Windows audio APIs.
- [x] 1. Create the solution, document the design, build and run the console entry point.
- [x] 2. List active render endpoints and mark each default role. Handle an empty list without changing audio.
- [x] 3. Switch to an explicitly selected endpoint and verify each requested role by reading it back.
- [x] 3.5. Review the local history for publication and document the prototype milestones.

## Desktop MVP

- [x] 4. Register configurable global shortcuts. Detect conflicts and release registrations on exit.
- [x] 5. Persist and validate assignments in local JSON. Handle missing devices and invalid settings.
- [x] 6. Add a single-instance tray application and device notifications.
- [x] 6.1. Add a basic WinForms editor for first launch and live tray settings.
- [x] 7. Refine the settings interface and test keyboard navigation, simulated scaling and changes in device availability.

## Stable release · 1.0.0 target

- [x] 8. Add per-user startup, switch notifications and optional communications output switching.
- [x] 8.1. Correct settings repaint artifacts in the live WinForms window.
- [x] 9. Review switching and recovery, automate regression tests, measure idle usage and reduce tray refresh allocations.
- [ ] 9.1. Complete the [Windows checklist](docs/testing.md) for sign-in, notifications, physical disconnects, mixed DPI, role changes and shortcut conflicts.
- [x] 10. Configure Windows CI and validate the Release build, tests and self-contained x64 executable locally.
- [x] 10.1. Verify [Windows build #1](https://github.com/WorTexMixa/AudioSwitch/actions/runs/52089219266), download the artifact, verify its digest and run the packaged executable.
- [ ] 10.2. Confirm the hosted artifact runs offline on a clean Windows x64 machine without .NET 10.
- [x] 11. Document compatibility, installation, removal and the first preview release process.
- [x] 11.1. Publish [v0.1.0-preview.1](https://github.com/WorTexMixa/AudioSwitch/releases/tag/v0.1.0-preview.1) with maintainer approval and verify the public downloads, checksum and executable.

Versions are targets. See the [changelog](CHANGELOG.md) for completed work.
