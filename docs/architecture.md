# Architecture

## Current implementation

The .NET 10 application supports a WinForms tray and a console interface. `CoreAudioReader` reads active render endpoints and default IDs through the COM declarations in `CoreAudioInterop.cs`. It releases property values and COM references after reading a snapshot.

`AudioDeviceService` matches each default ID to the corresponding output. A missing default leaves that role unassigned. `ConsoleApp` prints names and roles without IDs. Rerun the list command to refresh a console snapshot.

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

`SettingsService` reads schema version 1 from `%LOCALAPPDATA%\AudioSwitch\settings.json`. Each device binding holds an endpoint ID, display name and shortcut. The toggle shortcut belongs to the pair. Missing endpoints require explicit reassignment by the user.

After registration succeeds, the app writes a temporary file in the same directory and renames it into place. Replacing malformed data creates a backup. Unknown versions block setup to protect settings written by newer builds.

## Switching risk

The [undocumented](https://github.com/microsoft/windows-rs/issues/1355) `IPolicyConfig::SetDefaultEndpoint` call is isolated in `PolicyConfigClient`. Its private COM declaration reserves ten unused method slots. Recheck the interface layout before changing those slots.

`AudioSwitchService` rechecks the selected ID against active outputs and writes only roles that need a change. By default, it verifies that the communications output stays unchanged. With `switchCommunicationsDevice` enabled, it requests and verifies the selected ID for all three playback roles. It reads all roles back even after a COM write failure. Changes are not atomic. The app reports partial failures without automatically choosing a replacement. A manually routed app may keep its own output.

## Sign-in and notifications

`StartupService` reads the current user's [Run entry](https://learn.microsoft.com/en-us/windows/win32/setupapi/run-and-runonce-registry-keys) when the editor opens. Only changing the switch and saving writes or removes the AudioSwitch value. The command quotes the executable path and passes `--tray`. If JSON persistence fails, the service attempts to restore the previous registration. A separate Windows startup policy can still block execution.

Version 1 JSON stores `startWithWindows`, `showNotifications` and `switchCommunicationsDevice`. Older files default to false, true and false respectively. Loading a file never enables startup by itself. Successful switches request a tray notification only if at least one role changed. The Windows shell controls delivery. Errors remain separate from success notifications.

## Global shortcuts

The console keeps two explicitly selected endpoint IDs in memory. Direct commands and toggle share the verified switch path. Toggle reads the live multimedia default and refuses to infer a target outside the pair.

`HotkeyService` registers three thread hotkeys with `MOD_NOREPEAT` and waits in `GetMessageW`. It performs no keyboard or device polling. Ctrl+C posts `WM_QUIT` to the owning thread so the same thread unregisters the keys in a finally block, including after partial registration failures.

## Desktop lifetime

The settings form edits a draft and keeps assigned IDs even if a device goes offline. Endpoint notifications refresh availability without changing the draft. The optional JSON field `theme` defaults to `System` for existing version 1 files. Theme selection applies to the settings window.

While a shortcut field is recording, the form processes focused key messages. The tray forwards shortcuts already owned by AudioSwitch to the editor. No global keyboard hook is installed. Closing the dialog resumes normal switching.

The tray settings dialog revalidates endpoint IDs before saving. Shortcut changes reuse existing registrations, including when commands swap keys. New registrations are acquired before writing the JSON file. A conflict or failed write releases only new registrations. After a successful save, obsolete registrations are released and the tray menu reflects the new bindings.

A named session-local mutex guards all modes except read-only listing. The console subsystem stays enabled for CLI compatibility. Tray startup detaches the process from the console and runs a WinForms application context with no main form.

Tray mode targets a hidden control with [RegisterHotKey](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey). Core Audio notifications schedule a refresh on the UI thread, coalescing pending events. Opening the menu also refreshes it. Exit ends the message loop, unsubscribes from device events, releases hotkeys and disposes the notification icon and menu.
