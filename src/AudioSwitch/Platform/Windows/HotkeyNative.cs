using System.Runtime.InteropServices;

namespace AudioSwitch.Platform.Windows;

internal static class HotkeyNative
{
    internal const uint NoRepeat = 0x4000;
    internal const uint Hotkey = 0x0312;
    internal const uint Quit = 0x0012;

    [StructLayout(LayoutKind.Sequential)]
    internal struct Message
    {
        public nint Window;
        public uint Id;
        public nuint WParam;
        public nint LParam;
        public uint Time;
        public int X, Y;
        public uint Private;
    }

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool UnregisterHotKey(nint window, int id);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern int GetMessageW(out Message message, nint window, uint min, uint max);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool PostThreadMessageW(uint thread, uint message, nuint wParam, nint lParam);

    [DllImport("kernel32.dll")]
    internal static extern uint GetCurrentThreadId();
}
