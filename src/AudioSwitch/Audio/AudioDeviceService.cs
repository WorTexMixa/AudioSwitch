using AudioSwitch.Models;
using AudioSwitch.Platform.Windows;

namespace AudioSwitch.Audio;

internal static class AudioDeviceService
{
    private static readonly AudioRole[] Roles = Enum.GetValues<AudioRole>();

    public static IReadOnlyList<AudioDevice> GetActiveOutputs()
    {
        using var audio = new CoreAudioReader();
        return MatchDefaults(audio.ReadActiveOutputs(), audio.GetDefaultId);
    }

    internal static IReadOnlyList<AudioDevice> MatchDefaults(
        IReadOnlyList<(string Id, string Name)> outputs, Func<AudioRole, string?> read)
    {
        if (outputs.Count == 0) return [];

        // Only three roles exist. Avoid a separate LINQ pipeline for every endpoint.
        var defaults = Array.ConvertAll(Roles, role => read(role));
        var devices = new AudioDevice[outputs.Count];
        for (int i = 0; i < outputs.Count; i++)
        {
            var output = outputs[i];
            List<AudioRole>? matches = null;
            for (int j = 0; j < Roles.Length; j++)
            {
                if (defaults[j] == output.Id)
                {
                    (matches ??= new List<AudioRole>(Roles.Length)).Add(Roles[j]);
                }
            }
            devices[i] = new AudioDevice(output.Id, output.Name, matches is null ? [] : matches);
        }
        return devices;
    }
}
