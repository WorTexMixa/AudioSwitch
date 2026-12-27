using AudioSwitch.Hotkeys;

namespace AudioSwitch.Tests;

public class ShortcutTests
{
    [Theory]
    [InlineData("ctrl+alt+1", "Ctrl+Alt+1")]
    [InlineData(" shift + ctrl + a ", "Ctrl+Shift+A")]
    [InlineData("alt+0", "Alt+0")]
    [InlineData("alt+shift+ctrl+z", "Ctrl+Alt+Shift+Z")]
    public void NormalizesBindings(string input, string expected)
    {
        var keys = Shortcut.ParseSet([input, "Ctrl+Alt+2", "Ctrl+Alt+3"]);
        Assert.NotNull(keys);
        Assert.Equal(expected, keys[0].ToString());
    }

    [Theory]
    [InlineData("ctrl+c")]
    [InlineData("alt+ctrl+2")]
    [InlineData("Ctrl+Ctrl+5")]
    [InlineData("Shift+A")]
    [InlineData("Ctrl+10")]
    [InlineData("Ctrl+Ж")]
    [InlineData("Alt+")]
    [InlineData("Z")]
    [InlineData("")]
    public void RejectsInvalidReservedOrDuplicateKeys(string input)
    {
        Assert.Null(Shortcut.ParseSet([input, "Ctrl+Alt+2", "Ctrl+Alt+3"]));
    }

    [Fact]
    public void RequiresThreeCommands() =>
        Assert.Null(Shortcut.ParseSet(["Ctrl+A", "Ctrl+B"]));
}
