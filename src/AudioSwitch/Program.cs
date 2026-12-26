using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using AudioSwitch.Audio;
using AudioSwitch.Hotkeys;
using AudioSwitch.Models;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("AudioSwitch");
if (args is not ([] or ["--list"] or ["--hotkeys"] or ["--hotkeys", _, _, _]))
{
    Console.Error.WriteLine("Usage: AudioSwitch [--list | --hotkeys [first second toggle]]");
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
    if (args is ["--hotkeys", ..])
    {
        return RunHotkeys(devices, args.Length == 1 ? ["Ctrl+Alt+1", "Ctrl+Alt+2", "Ctrl+Alt+3"] : args[1..]);
    }

    var target = Choose(devices, "Select a playback device");
    return target is null ? 0 : Switch(target);
}
catch (Exception error) when (IsAudioError(error))
{
    return ReportError(error);
}
catch (Win32Exception error)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

static AudioDevice? Choose(IReadOnlyList<AudioDevice> devices, string prompt, string? excludedId = null)
{
    while (true)
    {
        Console.Write($"\n{prompt}: ");
        var input = Console.ReadLine();
        if (input is null || input.Trim() == "0")
        {
            return null;
        }
        if (!int.TryParse(input, out var number) || number < 1 || number > devices.Count)
        {
            Console.WriteLine($"Enter a number from 0 to {devices.Count}.");
            continue;
        }

        var device = devices[number - 1];
        if (device.Id != excludedId)
        {
            return device;
        }
        Console.WriteLine("Choose a different output for the second shortcut.");
    }
}

static int RunHotkeys(IReadOnlyList<AudioDevice> devices, string[] bindings)
{
    var parsed = bindings.Select(Shortcut.Parse).ToArray();
    if (parsed.Contains(null) || parsed.Distinct().Count() != 3)
    {
        Console.Error.WriteLine("Use three distinct shortcuts with Ctrl or Alt, optional Shift and one letter or digit.");
        return 2;
    }
    if (devices.Count < 2)
    {
        Console.Error.WriteLine("Hotkey mode requires two active outputs.");
        return 1;
    }

    var keys = parsed.Select(key => key!.Value).ToArray();
    if (keys.Contains(new Shortcut(Modifiers.Ctrl, 'C')))
    {
        Console.Error.WriteLine("Ctrl+C is reserved for stopping AudioSwitch.");
        return 2;
    }
    var first = Choose(devices, $"Output for {keys[0]}");
    if (first is null)
    {
        return 0;
    }
    var second = Choose(devices, $"Output for {keys[1]}", first.Id);
    if (second is null)
    {
        return 0;
    }

    Console.WriteLine($"\n{keys[0]}: {first.Name}\n{keys[1]}: {second.Name}\n{keys[2]}: Toggle");
    HotkeyService.Run(keys, index =>
    {
        try
        {
            var target = index switch
            {
                0 => first,
                1 => second,
                _ => AudioSwitchService.GetToggleTarget(first, second)
            };
            if (target is null)
            {
                Console.WriteLine($"Select {keys[0]} or {keys[1]} first. The current output is outside the pair.");
                return;
            }
            Switch(target);
        }
        catch (Exception error) when (IsAudioError(error))
        {
            ReportError(error);
        }
    });
    return 0;
}

static bool IsAudioError(Exception error) =>
    error is COMException or InvalidCastException or UnauthorizedAccessException;

static int ReportError(Exception error)
{
    Console.Error.WriteLine($"Cannot verify Windows audio settings (0x{error.HResult:X8}). Check the current output.");
    return 1;
}

static int Switch(AudioDevice target)
{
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
