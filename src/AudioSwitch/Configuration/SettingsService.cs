using System.Text.Json;
using System.Text.Encodings.Web;
using AudioSwitch.Hotkeys;
using AudioSwitch.Models;

namespace AudioSwitch.Configuration;

internal sealed class SettingsService(string directory)
{
    private readonly string path = Path.Combine(directory, "settings.json");
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        // Local JSON only. Keep shortcut separators and Unicode device names readable.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    public AppSettings? Load()
    {
        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }

        // Check the envelope before attempting to bind a potentially newer device format.
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("schemaVersion", out var version) ||
            version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int schema) || schema <= 0)
        {
            throw new JsonException();
        }
        if (schema != 1)
        {
            throw new InvalidDataException("Unsupported settings version. The file was left unchanged.");
        }
        var settings = root.Deserialize<AppSettings>(Options) ?? throw new JsonException();
        if (settings.Devices is not { Length: 2 } ||
            settings.Devices.Any(device => device is null || string.IsNullOrWhiteSpace(device.Id)
                || string.IsNullOrWhiteSpace(device.Name)) ||
            settings.Devices[0].Id == settings.Devices[1].Id ||
            Shortcut.ParseSet([settings.Devices[0].Hotkey, settings.Devices[1].Hotkey, settings.ToggleHotkey]) is null)
        {
            throw new JsonException();
        }
        return settings;
    }

    public void Save(AppSettings settings, bool preserveInvalid)
    {
        Directory.CreateDirectory(directory);
        string temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings, Options));
            if (preserveInvalid)
            {
                File.Replace(temporary, path, $"{path}.{Guid.NewGuid():N}.bak");
            }
            else
            {
                File.Move(temporary, path, overwrite: true);
            }
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
