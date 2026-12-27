global using Shortcut = AudioSwitch.Hotkeys.Shortcut;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text.Json;
using AudioSwitch.Configuration;
using AudioSwitch.Platform.Windows;
using AudioSwitch.Tray;

namespace AudioSwitch;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--version"])
        {
            Console.WriteLine($"AudioSwitch {Application.ProductVersion}");
            return 0;
        }

        if (args is ["--list"])
        {
            return ConsoleApp.Run(args);
        }

        bool tray = args is ["--tray"] || (args.Length == 0 && ConsoleWindow.OwnsConsole());
        using var instance = new Mutex(false, @"Local\AudioSwitch.9B668B86", out bool created);
        if (!created)
        {
            Console.Error.WriteLine("AudioSwitch is already running. Exit the active instance first.");
            return 1;
        }
        if (!tray)
        {
            return ConsoleApp.Run(args);
        }

        ConsoleWindow.FreeConsole();
        ApplicationConfiguration.Initialize();
        try
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(root))
            {
                throw new InvalidDataException("Local application data is unavailable.");
            }
            var store = new SettingsService(Path.Combine(root, "AudioSwitch"));
            using var context = new TrayContext(store, store.Load());
            context.Run();
            return 0;
        }
        catch (Exception error) when (error is IOException or JsonException or InvalidDataException
            or UnauthorizedAccessException or COMException or Win32Exception or InvalidCastException)
        {
            string message = error is JsonException ? "Invalid settings. Run AudioSwitch.exe --configure to repair them." : error.Message;
            MessageBox.Show(message, "AudioSwitch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 1;
        }
    }
}
