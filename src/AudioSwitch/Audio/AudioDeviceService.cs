using AudioSwitch.Models;
using AudioSwitch.Platform.Windows;

namespace AudioSwitch.Audio;

internal static class AudioDeviceService
{
    public static IReadOnlyList<AudioDevice> GetActiveOutputs()
    {
        using var audio = new CoreAudioReader();
        var outputs = audio.ReadActiveOutputs();
        if (outputs.Count == 0)
        {
            return [];
        }

        var defaults = Enum.GetValues<AudioRole>().ToDictionary(role => role, audio.GetDefaultId);
        return outputs.Select(output => new AudioDevice(
            output.Id,
            output.Name,
            defaults.Where(pair => pair.Value == output.Id).Select(pair => pair.Key).ToArray()
        )).ToArray();
    }
}
