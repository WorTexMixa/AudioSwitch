namespace AudioSwitch.Models;

internal sealed record DeviceBinding(string Id, string Name, string Hotkey);

internal sealed record AppSettings(int SchemaVersion, DeviceBinding[] Devices, string ToggleHotkey)
{
    public string Theme { get; init; } = "System";

    public bool StartWithWindows { get; init; }
    public bool ShowNotifications { get; init; } = true;
    public bool SwitchCommunicationsDevice { get; init; }

    public Shortcut[] Shortcuts() => Shortcut.ParseSet([Devices[0].Hotkey, Devices[1].Hotkey, ToggleHotkey])
        ?? throw new InvalidDataException("Invalid shortcuts.");
}
