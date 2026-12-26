using System.Runtime.InteropServices;
using AudioSwitch.Models;

namespace AudioSwitch.Platform.Windows;

// COM methods must follow the Windows SDK vtable order, including unused slots.
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
internal class MMDeviceEnumerator { }

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMDeviceEnumerator
{
    void EnumAudioEndpoints(int flow, uint states, out IMMDeviceCollection devices);
    void GetDefaultAudioEndpoint(int flow, AudioRole role, out IMMDevice device);
    void GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
    void RegisterEndpointNotificationCallback(IMMNotificationClient callback);
    void UnregisterEndpointNotificationCallback(IMMNotificationClient callback);
}

[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMDeviceCollection
{
    void GetCount(out uint count);
    void Item(uint index, out IMMDevice device);
}

[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMDevice
{
    void Activate(in Guid interfaceId, uint context, nint parameters, out nint instance);
    void OpenPropertyStore(uint access, out IPropertyStore store);
    void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
}

[ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPropertyStore
{
    void GetCount(out uint count);
    void GetAt(uint index, out PropertyKey key);
    void GetValue(in PropertyKey key, out PropVariant value);
}

[StructLayout(LayoutKind.Sequential)]
internal struct PropertyKey
{
    public Guid Format;
    public uint Id;
}

// PROPVARIANT has an 8-byte header and a union large enough for two pointers.
[StructLayout(LayoutKind.Explicit)]
internal struct PropVariant
{
    [FieldOffset(0)] public ushort Type;
    [FieldOffset(8)] public nint StringPointer;
    [FieldOffset(8)] private Blob storage;

    [StructLayout(LayoutKind.Sequential)]
    private struct Blob
    {
        public uint Size;
        public nint Data;
    }

    [DllImport("ole32.dll")]
    internal static extern int PropVariantClear(ref PropVariant value);
}
