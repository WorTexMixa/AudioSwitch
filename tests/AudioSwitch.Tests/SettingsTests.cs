using System.Text.Json;
using AudioSwitch.Configuration;
using AudioSwitch.Models;

namespace AudioSwitch.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("AudioSwitch.Tests-");
    private string PathToFile => Path.Combine(directory.FullName, "settings.json");
    private SettingsService Store => new(directory.FullName);
    private static AppSettings Example => new(1, [
        new("one", "Headphones", "Ctrl+Alt+1"),
        new("two", "Headphones", "Ctrl+Alt+2")
    ], "Ctrl+Alt+3");

    [Fact]
    public void MissingFileRequiresExplicitSetup() => Assert.Null(Store.Load());

    [Fact]
    public void UpdateRoundTripsAllOptionsAndKeepsIdenticalNamesDistinct()
    {
        Store.Save(Example, false);
        var updated = Example with { Theme = "Dark", StartWithWindows = true,
            ShowNotifications = false, SwitchCommunicationsDevice = true };
        Store.Save(updated, false);
        var actual = Store.Load();
        Assert.NotNull(actual);
        Assert.Equal(updated.Devices, actual.Devices);
        Assert.Equal(updated, actual with { Devices = updated.Devices });
        Assert.Single(directory.GetFiles());
    }

    [Fact]
    public void OldSettingsKeepSafeDefaults()
    {
        File.WriteAllText(PathToFile, JsonSerializer.Serialize(new {
            schemaVersion = 1, devices = Example.Devices, toggleHotkey = Example.ToggleHotkey
        }, JsonSerializerOptions.Web));
        var loaded = Store.Load();
        Assert.NotNull(loaded);
        Assert.False(loaded.StartWithWindows);
        Assert.False(loaded.SwitchCommunicationsDevice);
        Assert.True(loaded.ShowNotifications);
        Assert.Equal("System", loaded.Theme);
    }

    [Fact]
    public void RecoveryKeepsOriginalBytes()
    {
        File.WriteAllText(PathToFile, "{broken");
        Assert.ThrowsAny<JsonException>(() => Store.Load());
        Store.Save(Example, true);
        Assert.Equal("{broken", File.ReadAllText(Assert.Single(directory.GetFiles("*.bak")).FullName));
        Assert.NotNull(Store.Load());
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"schemaVersion\":1,\"devices\":[null,null]}")]
    public void InvalidSettingsRequireRecovery(string json)
    {
        File.WriteAllText(PathToFile, json);
        Assert.ThrowsAny<JsonException>(() => Store.Load());
    }

    [Theory]
    [InlineData("{\"schemaVersion\":2}")]
    [InlineData("{\"schemaVersion\":2,\"devices\":{\"newFormat\":true}}")]
    public void UnknownVersionsAreNeverTreatedAsCorrupt(string json)
    {
        File.WriteAllText(PathToFile, json);
        Assert.Throws<InvalidDataException>(() => Store.Load());
        Assert.Equal(json, File.ReadAllText(PathToFile));
    }

    [Fact]
    public void DuplicateDeviceIdsAreInvalid()
    {
        var example = Example;
        example.Devices[1] = example.Devices[1] with { Id = "one" };
        File.WriteAllText(PathToFile, JsonSerializer.Serialize(example, JsonSerializerOptions.Web));
        Assert.ThrowsAny<JsonException>(() => Store.Load());
    }

    public void Dispose() => directory.Delete(recursive: true);
}
