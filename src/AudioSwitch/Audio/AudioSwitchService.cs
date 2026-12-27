using System.Runtime.InteropServices;
using AudioSwitch.Models;
using AudioSwitch.Platform.Windows;

namespace AudioSwitch.Audio;

internal sealed record SwitchResult(string Name, bool ConsoleMatches, bool MultimediaMatches,
    bool CommunicationsMatches, bool Changed, int? WriteError)
{
    public bool Success => ConsoleMatches && MultimediaMatches && CommunicationsMatches && WriteError is null;
    public bool ShouldNotify(bool enabled) => enabled && Success && Changed;
}

internal static class AudioSwitchService
{
    public static string? GetToggleTargetId(string first, string second)
    {
        using var audio = new CoreAudioReader();
        var currentId = audio.GetDefaultId(AudioRole.Multimedia);
        if (currentId == first)
        {
            return second;
        }
        return currentId == second ? first : null;
    }

    public static SwitchResult? SwitchTo(string id, bool switchCommunications)
    {
        using var audio = new CoreAudioReader();
        var target = audio.ReadActiveOutputs().FirstOrDefault(output => output.Id == id);
        if (target.Id is null) return null;

        var communicationTarget = switchCommunications ? id : audio.GetDefaultId(AudioRole.Communications);
        int? writeError = null;
        bool changed = false;
        try
        {
            using var policy = new PolicyConfigClient();
            foreach (var role in Enum.GetValues<AudioRole>())
            {
                if (role == AudioRole.Communications && !switchCommunications) continue;
                if (audio.GetDefaultId(role) == id) continue;
                policy.SetDefault(id, role);
                changed = true;
            }
        }
        catch (COMException error)
        {
            // Some roles may have changed. Always verify all three.
            writeError = error.HResult;
        }

        return new SwitchResult(target.Name,
            audio.GetDefaultId(AudioRole.Console) == id,
            audio.GetDefaultId(AudioRole.Multimedia) == id,
            audio.GetDefaultId(AudioRole.Communications) == communicationTarget,
            changed, writeError);
    }
}
