namespace AudioSwitch.Models;

internal sealed record DeviceBinding(string Id, string Name, string Hotkey);

internal sealed record AppSettings(int SchemaVersion, DeviceBinding[] Devices, string ToggleHotkey);
