using System.ComponentModel;
using System.Runtime.InteropServices;
using AudioSwitch.Platform.Windows;

namespace AudioSwitch.Hotkeys;

internal static class HotkeyService
{
    public static void Run(Shortcut[] shortcuts, Action onRegistered, Action<int> onPressed)
    {
        using var registration = new Registration(shortcuts, 0);
        var thread = HotkeyNative.GetCurrentThreadId();
        void Stop(object? sender, ConsoleCancelEventArgs args)
        {
            args.Cancel = HotkeyNative.PostThreadMessageW(thread, HotkeyNative.Quit, 0, 0);
        }

        try
        {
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
                if (message.Id == HotkeyNative.Hotkey && message.WParam >= 1 && message.WParam <= (nuint)shortcuts.Length)
                {
                    onPressed((int)message.WParam - 1);
                }
            }
        }
        finally
        {
            Console.CancelKeyPress -= Stop;
        }
    }

    internal sealed class Registration : IDisposable
    {
        private readonly nint window;
        private Dictionary<Shortcut, int> registered = new();
        private int nextId = 1;
        private int[] commandIds = [];

        public Registration(Shortcut[] shortcuts, nint window)
        {
            this.window = window;
            Replace(shortcuts, () => { });
        }

        public void Replace(Shortcut[] shortcuts, Action save)
        {
            // Keep existing keys live until all new registrations and the file write succeed.
            var next = new Dictionary<Shortcut, int>();
            try
            {
                foreach (var shortcut in shortcuts)
                {
                    if (!registered.TryGetValue(shortcut, out int id))
                    {
                        do
                        {
                            id = nextId;
                            nextId = nextId == 0xBFFF ? 1 : nextId + 1;
                        }
                        while (registered.ContainsValue(id) || next.ContainsValue(id));
                        var flags = (uint)shortcut.Modifiers | HotkeyNative.NoRepeat;
                        if (!HotkeyNative.RegisterHotKey(window, id, flags, shortcut.Key))
                        {
                            int code = Marshal.GetLastPInvokeError();
                            var reason = code == 1409 ? "already in use" : new Win32Exception(code).Message;
                            throw new Win32Exception(code, $"Cannot register {shortcut}: {reason} (Windows error {code}).");
                        }
                    }
                    next.Add(shortcut, id);
                }
                save();
            }
            catch
            {
                ReleaseExcept(next, registered);
                throw;
            }

            ReleaseExcept(registered, next);
            commandIds = shortcuts.Select(key => next[key]).ToArray();
            registered = next;
        }

        public int IndexOf(int id) => Array.IndexOf(commandIds, id);

        private void ReleaseExcept(Dictionary<Shortcut, int> source, Dictionary<Shortcut, int> keep)
        {
            foreach (var item in source)
            {
                if (!keep.ContainsKey(item.Key))
                {
                    HotkeyNative.UnregisterHotKey(window, item.Value);
                }
            }
        }

        public void Dispose()
        {
            ReleaseExcept(registered, new());
            registered.Clear();
        }
    }
}
