using System.Runtime.InteropServices;
using System.Text;
using AudioSwitch.Audio;
using AudioSwitch.Models;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("AudioSwitch");
if (args is not ([] or ["--list"]))
{
    Console.Error.WriteLine("Usage: AudioSwitch [--list]");
    return 2;
}

try
{
    var devices = AudioDeviceService.GetActiveOutputs();
    if (devices.Count == 0)
    {
        Console.WriteLine("No active playback devices found.");
        return 0;
    }

    var currentOutput = devices.FirstOrDefault(device =>
        device.DefaultRoles.Contains(AudioRole.Multimedia));

    Console.WriteLine($"\nAvailable playback devices: {devices.Count}");
    Console.WriteLine($"Current output: {currentOutput?.Name ?? "Unavailable"}");
    Console.WriteLine();
    for (int i = 0; i < devices.Count; i++)
    {
        var device = devices[i];
        Console.WriteLine($"[{i + 1}] {device.Name}");
        if (device.DefaultRoles.Count > 0)
        {
            Console.WriteLine($"    Default for: {string.Join(", ", device.DefaultRoles)}");
        }
    }
    if (args is ["--list"])
    {
        return 0;
    }

    Console.WriteLine("[0] Exit without changes");
    while (true)
    {
        Console.Write("\nSelect a playback device: ");
        var input = Console.ReadLine();
        if (input is null || input.Trim() == "0")
        {
            return 0;
        }
        if (!int.TryParse(input, out var number) || number < 1 || number > devices.Count)
        {
            Console.WriteLine($"Enter a number from 0 to {devices.Count}.");
            continue;
        }

        var target = devices[number - 1];
        var result = AudioSwitchService.SwitchTo(target.Id);
        if (result is null)
        {
            Console.Error.WriteLine("The selected device is no longer active. Refresh the list and try again.");
            return 1;
        }

        Console.WriteLine($"Console: {(result.ConsoleMatches ? "verified" : "mismatch")}");
        Console.WriteLine($"Multimedia: {(result.MultimediaMatches ? "verified" : "mismatch")}");
        Console.WriteLine($"Communications: {(result.CommunicationsUnchanged ? "unchanged" : "changed")}");
        if (result.WriteError is int code)
        {
            Console.Error.WriteLine($"Windows audio policy request failed (0x{code:X8}).");
        }
        if (!result.Success)
        {
            Console.Error.WriteLine("Switch incomplete. Check the current Windows output settings.");
            return 1;
        }

        Console.WriteLine($"Current output: {target.Name}");
        return 0;
    }
}
catch (Exception error) when (error is COMException or InvalidCastException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Cannot verify Windows audio settings (0x{error.HResult:X8}). Check the current output.");
    return 1;
}
