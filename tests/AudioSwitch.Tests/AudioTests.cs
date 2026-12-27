using System.Runtime.InteropServices;
using AudioSwitch.Audio;
using AudioSwitch.Models;
using AudioSwitch.Platform.Windows;

namespace AudioSwitch.Tests;

public class AudioTests
{
    private static readonly (string Id, string Name)[] Outputs = [("a", "Speakers"), ("b", "Speakers")];

    [Fact]
    public void EmptyListDoesNotQueryDefaults() =>
        Assert.Empty(AudioDeviceService.MatchDefaults([], _ => throw new InvalidOperationException()));

    [Fact]
    public void MatchesByIdWithSplitAndMissingDefaults()
    {
        int reads = 0;
        var devices = AudioDeviceService.MatchDefaults(Outputs, role =>
        {
            reads++;
            return role switch { AudioRole.Console => "b", AudioRole.Multimedia => "a", _ => null };
        });
        Assert.Equal(3, reads);
        Assert.Equal(AudioRole.Multimedia, Assert.Single(devices[0].DefaultRoles));
        Assert.Equal(AudioRole.Console, Assert.Single(devices[1].DefaultRoles));
    }

    [Fact]
    public void AllRolesMayUseTheSameDevice()
    {
        var devices = AudioDeviceService.MatchDefaults(Outputs, _ => "b");
        Assert.Empty(devices[0].DefaultRoles);
        Assert.Equal(Enum.GetValues<AudioRole>(), devices[1].DefaultRoles);
    }

    [Theory]
    [InlineData("a", "b")]
    [InlineData("b", "a")]
    [InlineData("outside", null)]
    [InlineData(null, null)]
    public void ToggleOnlyWithinAssignedPair(string? current, string? expected) =>
        Assert.Equal(expected, AudioSwitchService.GetToggleTargetId("a", "b", current));

    [Fact]
    public void DisconnectedEndpointDoesNotTriggerFallback()
    {
        var result = AudioSwitchService.SwitchTo("offline", true, Outputs,
            _ => throw new InvalidOperationException(), _ => throw new InvalidOperationException());
        Assert.Null(result);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WritesOnlyRequestedRolesAndVerifiesThem(bool calls)
    {
        var assigned = new HashSet<AudioRole>();
        var result = AudioSwitchService.SwitchTo("b", calls, Outputs,
            role => assigned.Contains(role) ? "b" : "a", role => Assert.True(assigned.Add(role)));
        Assert.NotNull(result);
        Assert.Equal(calls, assigned.Contains(AudioRole.Communications));
        Assert.True(result.Success);
        Assert.True(result.ShouldNotify(true));
        Assert.False(result.ShouldNotify(false));
    }

    [Fact]
    public void AlreadySelectedOutputNeedsNoWriteOrNotification()
    {
        var result = AudioSwitchService.SwitchTo("a", true, Outputs, _ => "a",
            _ => throw new InvalidOperationException());
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.False(result.ShouldNotify(true));
    }

    [Fact]
    public void PartialFailureIsVerifiedAndNeverAnnouncedAsSuccess()
    {
        var assigned = new HashSet<AudioRole>();
        var result = AudioSwitchService.SwitchTo("b", true, Outputs,
            role => assigned.Contains(role) ? "b" : "a", role =>
            {
                if (role == AudioRole.Multimedia) throw new COMException("Disconnected");
                assigned.Add(role);
            });
        Assert.NotNull(result);
        Assert.True(result.ConsoleMatches);
        Assert.False(result.MultimediaMatches);
        Assert.NotNull(result.WriteError);
        Assert.False(result.ShouldNotify(true));
    }

    [Fact]
    public void SilentPolicyFailureIsDetectedByReadback()
    {
        var result = AudioSwitchService.SwitchTo("b", false, Outputs, _ => "a", _ => { });
        Assert.NotNull(result);
        Assert.Null(result.WriteError);
        Assert.False(result.Success);
        Assert.False(result.ShouldNotify(true));
    }

    [Theory]
    [InlineData(unchecked((int)0x80070490), true)]
    [InlineData(unchecked((int)0x88890004), true)]
    [InlineData(unchecked((int)0x80070005), false)]
    public void OnlySkipEndpointRemovalErrors(int code, bool disconnected) =>
        Assert.Equal(disconnected, CoreAudioReader.IsDisconnected(code));

    [Fact]
    public void PropertyNotificationsFilterUnrelatedChanges()
    {
        var name = CoreAudioReader.FriendlyName;
        Assert.True(AudioNotifications.IsDisplayProperty(name));
        Assert.False(AudioNotifications.IsDisplayProperty(new PropertyKey { Id = name.Id }));
        Assert.False(AudioNotifications.IsDisplayProperty(new PropertyKey { Format = name.Format }));
    }
}
