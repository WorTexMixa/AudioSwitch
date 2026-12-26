using System.Runtime.InteropServices;
using System.Text;
using AudioSwitch.Audio;
using AudioSwitch.Models;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("AudioSwitch");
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
    return 0;
}
catch (COMException error)
{
    Console.Error.WriteLine($"Cannot read Windows audio devices (0x{error.HResult:X8}). Check Windows Audio and retry.");
    return 1;
}
