# Architecture

## Current implementation

The .NET 10 Windows console project takes one read-only snapshot per run. `CoreAudioReader` reads active render endpoints and default IDs through the COM declarations in `CoreAudioInterop.cs`. It releases property values and COM references before the snapshot reaches the console.

`AudioDeviceService` matches each default ID to the corresponding output. A missing default leaves that role unassigned. `Program.cs` prints names and roles without IDs. Device changes during enumeration can make a snapshot stale. Rerun the command to refresh it.

## Component boundaries and planned additions

| Area | Responsibility |
| --- | --- |
| Audio | Enumerate playback devices and apply selection rules. |
| Platform/Windows | Own COM declarations, endpoint events, policy calls and Win32 bindings. |
| Hotkeys | Register shortcuts, report conflicts and unregister on shutdown. |
| Configuration | Validate and atomically replace local JSON settings. |
| Tray and UI | Own the WinForms message loop, tray icon and settings form. |

Add each component with its first use. Keep selection rules independent of Windows so they can be tested with synthetic endpoints.

## Read before writing

Use [IMMDeviceEnumerator](https://learn.microsoft.com/en-us/windows/win32/api/mmdeviceapi/nn-mmdeviceapi-immdeviceenumerator) to enumerate active render endpoints. Query the console, multimedia and communications defaults separately. Treat [endpoint IDs](https://learn.microsoft.com/en-us/windows/win32/coreaudio/endpoint-id-strings) as opaque. Display names can collide or change.

Store user assignments in `%LOCALAPPDATA%\AudioSwitch\settings.json`. Preserve unavailable assignments and offer reassignment. Never infer a replacement from a name or list position.

## Switching risk

The proposed `IPolicyConfig::SetDefaultEndpoint` call is [undocumented](https://github.com/microsoft/windows-rs/issues/1355). Isolate it in `PolicyConfigClient`. Interface availability alone does not prove switching works.

Recheck the target before switching. Request console and multimedia roles, adding communications only when enabled. Read back each role and report partial failures. Never report success based solely on a return code. A manually routed app may keep its own output.

## Lifetime

Use a WinForms application context and a per-session mutex. Route [RegisterHotKey](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey) messages and device events to the application thread. Keep callbacks short. Unsubscribe, unregister shortcuts and dispose owned resources on shutdown.
