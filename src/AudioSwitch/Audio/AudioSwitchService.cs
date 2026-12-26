using System.Runtime.InteropServices;
using AudioSwitch.Models;
using AudioSwitch.Platform.Windows;

namespace AudioSwitch.Audio;

internal sealed record SwitchResult(bool ConsoleMatches, bool MultimediaMatches,
    bool CommunicationsUnchanged, int? WriteError)
{
    public bool Success => ConsoleMatches && MultimediaMatches && CommunicationsUnchanged && WriteError is null;
}

internal static class AudioSwitchService
{
    public static AudioDevice? GetToggleTarget(AudioDevice first, AudioDevice second)
    {
        using var audio = new CoreAudioReader();
        var currentId = audio.GetDefaultId(AudioRole.Multimedia);
        if (currentId == first.Id)
        {
            return second;
        }
        return currentId == second.Id ? first : null;
    }

    public static SwitchResult? SwitchTo(string id)
    {
        using var audio = new CoreAudioReader();
        // The list may have changed while the user was choosing a number.
        if (!audio.ReadActiveOutputs().Any(output => output.Id == id))
        {
            return null;
        }

        var communications = audio.GetDefaultId(AudioRole.Communications);
        int? writeError = null;
        try
        {
            using var policy = new PolicyConfigClient();
            foreach (var role in new[] { AudioRole.Console, AudioRole.Multimedia })
            {
                if (audio.GetDefaultId(role) != id)
                {
                    policy.SetDefault(id, role);
                }
            }
        }
        catch (COMException error)
        {
            // The first write may have succeeded. Read back both roles even on failure.
            writeError = error.HResult;
        }

        return new SwitchResult(
            audio.GetDefaultId(AudioRole.Console) == id,
            audio.GetDefaultId(AudioRole.Multimedia) == id,
            audio.GetDefaultId(AudioRole.Communications) == communications,
            writeError);
    }
}
