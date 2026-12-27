using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using AudioSwitch.Audio;
using AudioSwitch.Configuration;
using AudioSwitch.Hotkeys;
using AudioSwitch.Models;

namespace AudioSwitch;

internal static class ConsoleApp
{
    public static int Run(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("AudioSwitch");
        if (args is not ([] or ["--list"] or ["--hotkeys" or "--configure"] or ["--hotkeys" or "--configure", _, _, _]))
        {
            Console.Error.WriteLine("Usage: AudioSwitch [--version | --tray | --list | (--hotkeys | --configure) [first second toggle]]");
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
            if (args.Length > 0)
            {
                return RunHotkeys(devices, args[0] == "--configure", args[1..]);
            }

            var target = Choose(devices, "Select a playback device");
            if (target is null) return 0;
            bool includeCalls = false;
            try
            {
                var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrEmpty(root))
                {
                    var store = new SettingsService(Path.Combine(root, "AudioSwitch"));
                    includeCalls = store.Load()?.SwitchCommunicationsDevice ?? false;
                }
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                Console.Error.WriteLine("Cannot read preferences. The communications device will be left unchanged.");
            }
            return Switch(target, includeCalls);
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

    static int RunHotkeys(IReadOnlyList<AudioDevice> devices, bool configure, string[] bindings)
    {
        if (devices.Count < 2)
        {
            Console.Error.WriteLine("Connect two outputs and retry. Saved settings are unchanged.");
            return 1;
        }

        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrEmpty(root))
        {
            Console.Error.WriteLine("Local application data is unavailable.");
            return 1;
        }
        var store = new SettingsService(Path.Combine(root, "AudioSwitch"));
        AppSettings? saved = null;
        bool invalid = false;
        try
        {
            saved = store.Load();
        }
        catch (System.Text.Json.JsonException)
        {
            invalid = true;
            Console.Error.WriteLine("Invalid settings. Completing setup will back up the original file.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Console.Error.WriteLine($"Cannot load settings. {error.Message}");
            return 1;
        }

        bool overrideKeys = bindings.Length > 0;
        if (!overrideKeys)
        {
            bindings = saved is null ? ["Ctrl+Alt+1", "Ctrl+Alt+2", "Ctrl+Alt+3"]
                : [saved.Devices[0].Hotkey, saved.Devices[1].Hotkey, saved.ToggleHotkey];
        }
        var keys = Shortcut.ParseSet(bindings);
        if (keys is null)
        {
            Console.Error.WriteLine("Use three distinct shortcuts with Ctrl or Alt and a letter or digit. Ctrl+C is reserved.");
            return 2;
        }

        AudioDevice? first = null;
        AudioDevice? second = null;
        if (!configure && saved is not null)
        {
            first = devices.FirstOrDefault(device => device.Id == saved.Devices[0].Id);
            second = devices.FirstOrDefault(device => device.Id == saved.Devices[1].Id);
            if (first is null || second is null)
            {
                Console.Error.WriteLine("Saved output unavailable. Select both outputs again or enter 0 to keep settings.");
            }
        }
        bool save = overrideKeys || first is null || second is null;
        if (first is null || second is null)
        {
            first = Choose(devices, $"Output for {keys[0]}");
            if (first is null)
            {
                return 0;
            }
            second = Choose(devices, $"Output for {keys[1]}", first.Id);
            if (second is null)
            {
                return 0;
            }
        }

        void SaveAssignments()
        {
            if (!save)
            {
                return;
            }

            var settings = new AppSettings(1, [
                new DeviceBinding(first.Id, first.Name, keys[0].ToString()),
                new DeviceBinding(second.Id, second.Name, keys[1].ToString())
            ], keys[2].ToString())
            {
                Theme = saved?.Theme ?? "System",
                StartWithWindows = saved?.StartWithWindows ?? false,
                ShowNotifications = saved?.ShowNotifications ?? true,
                SwitchCommunicationsDevice = saved?.SwitchCommunicationsDevice ?? false
            };
            try
            {
                store.Save(settings, invalid);
                Console.WriteLine("Settings saved.");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Console.Error.WriteLine("Cannot save settings. Shortcuts are active for this session only.");
            }
        }

        Console.WriteLine($"\n{keys[0]}: {first.Name}\n{keys[1]}: {second.Name}\n{keys[2]}: Toggle");
        HotkeyService.Run(keys, SaveAssignments, index =>
        {
            try
            {
                var toggleId = index == 2 ? AudioSwitchService.GetToggleTargetId(first.Id, second.Id) : null;
                var target = index switch
                {
                    0 => first,
                    1 => second,
                    _ => devices.FirstOrDefault(d => d.Id == toggleId)
                };
                if (target is null)
                {
                    Console.WriteLine($"Select {keys[0]} or {keys[1]} first. The current output is outside the pair.");
                    return;
                }
                Switch(target, saved?.SwitchCommunicationsDevice ?? false);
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

    static int Switch(AudioDevice target, bool includeCalls)
    {
        var result = AudioSwitchService.SwitchTo(target.Id, includeCalls);
        if (result is null)
        {
            Console.Error.WriteLine("The selected device is no longer active. Refresh the list and try again.");
            return 1;
        }

        Console.WriteLine($"Console: {(result.ConsoleMatches ? "verified" : "mismatch")}");
        Console.WriteLine($"Multimedia: {(result.MultimediaMatches ? "verified" : "mismatch")}");
        var callStatus = result.CommunicationsMatches ? (includeCalls ? "verified" : "unchanged") : "mismatch";
        Console.WriteLine($"Communications: {callStatus}");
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
