using System.Runtime.InteropServices;

namespace AudioSwitch.Platform.Windows;

internal static class ConsoleWindow
{
    // Explorer normally starts the executable with its own console.
    public static bool OwnsConsole() => !Console.IsInputRedirected && !Console.IsOutputRedirected
        && GetConsoleProcessList(new uint[2], 2) == 1;

    [DllImport("kernel32.dll")]
    private static extern uint GetConsoleProcessList([Out] uint[] processes, uint size);

    [DllImport("kernel32.dll")]
    internal static extern bool FreeConsole();
}
