namespace AudioSwitch.Hotkeys;

[Flags]
internal enum Modifiers : uint
{
    Alt = 1,
    Ctrl = 2,
    Shift = 4
}

internal readonly record struct Shortcut(Modifiers Modifiers, char Key)
{
    public static Shortcut[]? ParseSet(string[] bindings)
    {
        var result = new List<Shortcut>();
        foreach (var binding in bindings)
        {
            if (string.IsNullOrWhiteSpace(binding) || Parse(binding) is not Shortcut key ||
                key == new Shortcut(Modifiers.Ctrl, 'C') || result.Contains(key))
            {
                return null;
            }
            result.Add(key);
        }
        return result.Count == 3 ? result.ToArray() : null;
    }

    private static Shortcut? Parse(string text)
    {
        var parts = text.ToUpperInvariant().Split('+', StringSplitOptions.TrimEntries);
        if (parts.Length < 2 || parts[^1].Length != 1 || !char.IsAsciiLetterOrDigit(parts[^1][0]))
        {
            return null;
        }

        Modifiers modifiers = 0;
        foreach (var part in parts[..^1])
        {
            var flag = part switch
            {
                "CTRL" => Modifiers.Ctrl,
                "ALT" => Modifiers.Alt,
                "SHIFT" => Modifiers.Shift,
                _ => (Modifiers)0
            };
            if (flag == 0 || (modifiers & flag) != 0)
            {
                return null;
            }
            modifiers |= flag;
        }

        return (modifiers & (Modifiers.Ctrl | Modifiers.Alt)) == 0
            ? null
            : new Shortcut(modifiers, parts[^1][0]);
    }

    public override string ToString() =>
        (Modifiers.HasFlag(Modifiers.Ctrl) ? "Ctrl+" : "") +
        (Modifiers.HasFlag(Modifiers.Alt) ? "Alt+" : "") +
        (Modifiers.HasFlag(Modifiers.Shift) ? "Shift+" : "") + Key;
}
