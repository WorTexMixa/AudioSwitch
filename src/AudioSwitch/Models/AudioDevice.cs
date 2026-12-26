namespace AudioSwitch.Models;

internal sealed record AudioDevice(string Id, string Name, IReadOnlyList<AudioRole> DefaultRoles);

internal enum AudioRole
{
    Console = 0,
    Multimedia = 1,
    Communications = 2
}
