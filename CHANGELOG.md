# Changelog

This project follows [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.1.0-preview.1](https://github.com/WorTexMixa/AudioSwitch/releases/tag/v0.1.0-preview.1) - 2026-12-27

First Windows x64 pre-release. The download includes the standalone executable, user guide and license files. A SHA-256 checksum is available alongside the ZIP.

### Added

- Windows CI for Release builds, automated tests and a downloadable single-file Windows x64 executable.
- A read-only `--version` command that works without audio devices or a running audio service.

- Automated regression tests for output selection, role verification, shortcuts and settings recovery.

- Optional tray startup at Windows sign-in for the current user.
- Configurable notifications for verified output changes in tray mode.
- Optional switching and verification of the communications playback role in tray and console modes.

- Windows 11-style settings with system, light and dark themes, live device status and keyboard shortcut recording.
- Per-monitor DPI awareness and a multi-resolution application icon.

- Background tray mode with an output menu, shortcut labels, live endpoint updates and an Exit command.
- Single-instance protection for interactive modes within each Windows session.
- Tray settings for changing the saved pair and shortcuts without restarting, plus one-time switching to other outputs.

- Global shortcuts for two user-selected outputs and a toggle in `--hotkeys` mode.
- Persistent shortcut overrides, conflict detection and cleanup on exit.
- Per-user JSON settings, explicit device reassignment via `--configure` and recovery from malformed settings.

- Read-only playback device listing with separate console, multimedia and communications defaults.
- Summary of the available output count and current multimedia output.
- Windows console entry point targeting .NET 10.
- Solution, repository conventions, development instructions and architecture notes.

### Fixed

- Check the settings version before reading device records to protect files written by newer versions.
- Keep other outputs available when a device disappears during enumeration.

- Prevented stale text and button fragments from appearing behind settings switches and rounded button corners during repainting.

### Changed

- Share a single device snapshot between the tray and settings on audio events, reuse menu items and filter unrelated property changes.

- The console now prompts for an output and validates its endpoint ID before switching. Use `--list` for read-only output.
- Verify console and multimedia defaults after selection and report any change to the communications default.

### Documentation

- Added a Windows installation, demo, update and removal guide and a checklist for the first preview.

- Added a guide to the first four commits and clarified the prototype's compatibility and privacy limits.
