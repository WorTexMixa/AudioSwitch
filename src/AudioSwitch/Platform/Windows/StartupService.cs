using Microsoft.Win32;

namespace AudioSwitch.Platform.Windows;

internal sealed class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "AudioSwitch";
    private readonly string? executable = Environment.ProcessPath;

    private static string? Read()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        var value = key?.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (value is null) return null;
        if (value is string command && command.StartsWith('"') &&
            command.EndsWith("\\AudioSwitch.exe\" --tray", StringComparison.OrdinalIgnoreCase) &&
            command.Count(c => c == '"') == 2 && key!.GetValueKind(ValueName) == RegistryValueKind.String)
        {
            return command;
        }
        throw new InvalidDataException("The AudioSwitch startup name is already in use.");
    }

    public bool IsEnabled() => Read() is not null;

    public void Save(bool enabled, Action saveSettings)
    {
        var previous = Read();
        if (enabled == (previous is not null))
        {
            saveSettings();
            return;
        }

        string? command = null;
        if (enabled)
        {
            if (!string.Equals(Path.GetFileName(executable), "AudioSwitch.exe", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Launch AudioSwitch.exe to enable startup.");
            command = $"\"{executable}\" --tray";
            if (command.Length > 260)
                throw new InvalidDataException("Move AudioSwitch to a shorter path to enable startup.");
        }

        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        void Write(string? value)
        {
            if (value is null) key.DeleteValue(ValueName, false);
            else key.SetValue(ValueName, value, RegistryValueKind.String);
        }

        Write(command);
        try
        {
            saveSettings();
        }
        catch
        {
            // Restore the exact previous command if the JSON replacement failed.
            Write(previous);
            throw;
        }
    }
}
