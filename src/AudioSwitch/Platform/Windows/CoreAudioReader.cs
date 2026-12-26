using System.Runtime.InteropServices;
using AudioSwitch.Models;

namespace AudioSwitch.Platform.Windows;

internal sealed class CoreAudioReader : IDisposable
{
    private const int Render = 0;
    private const uint Active = 1;
    private const uint ReadOnly = 0;
    private const int NotFound = unchecked((int)0x80070490);
    private static readonly PropertyKey FriendlyName = new()
    {
        Format = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),
        Id = 14
    };

    private readonly IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();

    public List<(string Id, string Name)> ReadActiveOutputs()
    {
        var outputs = new List<(string Id, string Name)>();
        enumerator.EnumAudioEndpoints(Render, Active, out var devices);
        try
        {
            devices.GetCount(out var count);
            for (uint index = 0; index < count; index++)
            {
                devices.Item(index, out var device);
                try
                {
                    device.GetId(out var id);
                    outputs.Add((id, ReadName(device)));
                }
                finally
                {
                    Marshal.ReleaseComObject(device);
                }
            }
        }
        finally
        {
            Marshal.ReleaseComObject(devices);
        }

        return outputs;
    }

    public string? GetDefaultId(AudioRole role)
    {
        IMMDevice device;
        try
        {
            enumerator.GetDefaultAudioEndpoint(Render, role, out device);
        }
        catch (COMException error) when (error.HResult == NotFound)
        {
            return null;
        }

        try
        {
            device.GetId(out var id);
            return id;
        }
        finally
        {
            Marshal.ReleaseComObject(device);
        }
    }

    private static string ReadName(IMMDevice device)
    {
        device.OpenPropertyStore(ReadOnly, out var store);
        PropVariant value = default;
        try
        {
            store.GetValue(in FriendlyName, out value);
            var name = value.Type == (ushort)VarEnum.VT_LPWSTR
                ? Marshal.PtrToStringUni(value.StringPointer)
                : null;
            return string.IsNullOrWhiteSpace(name) ? "Unnamed output" : name;
        }
        finally
        {
            PropVariant.PropVariantClear(ref value);
            Marshal.ReleaseComObject(store);
        }
    }

    public void Dispose() => Marshal.ReleaseComObject(enumerator);
}
