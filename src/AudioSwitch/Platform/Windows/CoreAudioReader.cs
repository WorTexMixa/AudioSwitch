using System.Runtime.InteropServices;
using AudioSwitch.Models;

namespace AudioSwitch.Platform.Windows;

internal sealed class CoreAudioReader : IDisposable
{
    private const int Render = 0;
    private const uint Active = 1;
    private const uint ReadOnly = 0;
    private const int NotFound = unchecked((int)0x80070490);
    internal static readonly PropertyKey FriendlyName = new()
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
                try
                {
                    ReadEndpoint(devices, index, outputs);
                }
                catch (COMException error) when (IsDisconnected(error.HResult))
                {
                    // A device can disappear after enumeration. Keep the other outputs.
                }
            }
        }
        finally
        {
            Marshal.ReleaseComObject(devices);
        }

        return outputs;
    }

    internal static bool IsDisconnected(int code) =>
        code is NotFound or unchecked((int)0x88890004); // AUDCLNT_E_DEVICE_INVALIDATED

    private static void ReadEndpoint(IMMDeviceCollection devices, uint index, List<(string Id, string Name)> outputs)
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
