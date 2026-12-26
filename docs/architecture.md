# Architecture

## Current implementation

The solution contains one .NET 10 Windows console project. Its entry point prints a development status and exits. The first milestone keeps the console so audio behavior can be verified independently of the desktop UI.

## Planned boundaries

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
