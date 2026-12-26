using System.ComponentModel;
using System.Runtime.InteropServices;
using AudioSwitch.Platform.Windows;

namespace AudioSwitch.Hotkeys;

internal static class HotkeyService
{
    public static void Run(Shortcut[] shortcuts, Action onRegistered, Action<int> onPressed)
    {
        int registered = 0;
        var thread = HotkeyNative.GetCurrentThreadId();
        void Stop(object? sender, ConsoleCancelEventArgs args)
        {
            args.Cancel = HotkeyNative.PostThreadMessageW(thread, HotkeyNative.Quit, 0, 0);
        }

        try
        {
            foreach (var shortcut in shortcuts)
            {
                var flags = (uint)shortcut.Modifiers | HotkeyNative.NoRepeat;
                if (!HotkeyNative.RegisterHotKey(0, registered + 1, flags, shortcut.Key))
                {
                    int code = Marshal.GetLastPInvokeError();
                    var reason = code == 1409 ? "already in use" : new Win32Exception(code).Message;
                    throw new Win32Exception(code, $"Cannot register {shortcut}: {reason} (Windows error {code}).");
                }
                registered++;
            }

            Console.CancelKeyPress += Stop;
            onRegistered();
            Console.WriteLine("Hotkeys active. Press Ctrl+C in this terminal to stop.");
            while (true)
            {
                // A null hotkey window delivers WM_HOTKEY directly to this thread.
                int status = HotkeyNative.GetMessageW(out var message, -1, 0, 0);
                if (status == 0)
                {
                    return;
                }
                if (status == -1)
                {
                    throw new Win32Exception(Marshal.GetLastPInvokeError());
                }
                if (message.Id == HotkeyNative.Hotkey && message.WParam >= 1 && message.WParam <= (nuint)registered)
                {
                    onPressed((int)message.WParam - 1);
                }
            }
        }
        finally
        {
            Console.CancelKeyPress -= Stop;
            // Roll back earlier registrations even if a later shortcut was taken.
            for (int id = registered; id > 0; id--)
            {
                if (!HotkeyNative.UnregisterHotKey(0, id))
                {
                    Console.Error.WriteLine($"Could not release {shortcuts[id - 1]} (Windows error {Marshal.GetLastPInvokeError()}).");
                }
            }
        }
    }
}
