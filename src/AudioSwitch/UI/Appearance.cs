using Microsoft.Win32;

namespace AudioSwitch.UI;

internal sealed record Appearance(Color Canvas, Color Surface, Color Border, Color Text,
    Color Muted, Color Accent, Color AccentText, Color Hover, Color Active, Color Error, bool Dark)
{
    private static Color Hex(int rgb) => Color.FromArgb(255, Color.FromArgb(rgb));

    public static Appearance Resolve(string mode)
    {
        if (SystemInformation.HighContrast)
        {
            return new(SystemColors.Window, SystemColors.Window, SystemColors.WindowText,
                SystemColors.WindowText, SystemColors.WindowText, SystemColors.Highlight,
                SystemColors.HighlightText, SystemColors.Control, SystemColors.WindowText,
                SystemColors.WindowText, false);
        }

        bool dark = mode == "Dark" || mode == "System" &&
            Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 1) is 0;
        return dark
            ? new(Hex(0x202124), Hex(0x2c2d31), Hex(0x45464b), Hex(0xf6f6f7), Hex(0xbfc1c8),
                Hex(0x72d8ed), Hex(0x08252d), Hex(0x393b40), Hex(0x63dbae), Hex(0xffaaa8), true)
            : new(Hex(0xf3f5f8), Color.White, Hex(0xd9dfe6), Hex(0x192431), Hex(0x566372),
                Hex(0x006c85), Color.White, Hex(0xe8eff5), Hex(0x087453), Hex(0xb12c2c), false);
    }
}
