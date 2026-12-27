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
        return GetToggleTargetId(first, second, audio.GetDefaultId(AudioRole.Multimedia));
    }

    internal static string? GetToggleTargetId(string first, string second, string? currentId)
    {
        if (currentId == first)
        {
            return second;
        }
        return currentId == second ? first : null;
    }

    public static SwitchResult? SwitchTo(string id, bool switchCommunications)
    {
        using var audio = new CoreAudioReader();
        PolicyConfigClient? policy = null;
        try
        {
            return SwitchTo(id, switchCommunications, audio.ReadActiveOutputs(), audio.GetDefaultId,
                role => (policy ??= new PolicyConfigClient()).SetDefault(id, role));
        }
        finally
        {
            policy?.Dispose();
        }
    }

    internal static SwitchResult? SwitchTo(string id, bool switchCommunications,
        IReadOnlyList<(string Id, string Name)> outputs, Func<AudioRole, string?> read, Action<AudioRole> assign)
    {
        var target = outputs.FirstOrDefault(output => output.Id == id);
        if (target.Id is null) return null;

        var communicationTarget = switchCommunications ? id : read(AudioRole.Communications);
        int? writeError = null;
        bool changed = false;
        try
        {
            foreach (var role in Enum.GetValues<AudioRole>())
            {
                if (role == AudioRole.Communications && !switchCommunications) continue;
                if (read(role) == id) continue;
                assign(role);
                changed = true;
            }
        }
        catch (COMException error)
        {
            // Some roles may have changed. Always verify all three.
            writeError = error.HResult;
        }

        return new SwitchResult(target.Name,
            read(AudioRole.Console) == id,
            read(AudioRole.Multimedia) == id,
            read(AudioRole.Communications) == communicationTarget,
            changed, writeError);
    }
}
