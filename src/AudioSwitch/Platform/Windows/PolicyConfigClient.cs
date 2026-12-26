using System.Runtime.InteropServices;
using AudioSwitch.Models;

namespace AudioSwitch.Platform.Windows;

internal sealed class PolicyConfigClient : IDisposable
{
    private readonly IPolicyConfig policy = (IPolicyConfig)new PolicyConfig();

    public void SetDefault(string id, AudioRole role) => policy.SetDefaultEndpoint(id, role);

    public void Dispose() => Marshal.ReleaseComObject(policy);

    [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
    private class PolicyConfig { }

    [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        // Undocumented ABI. Reserve the ten slots before SetDefaultEndpoint.
        // These placeholders have no callable signatures and must never be invoked.
        void Slot01();
        void Slot02();
        void Slot03();
        void Slot04();
        void Slot05();
        void Slot06();
        void Slot07();
        void Slot08();
        void Slot09();
        void Slot10();
        void SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, AudioRole role);
    }
}
