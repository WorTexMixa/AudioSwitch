using System.Runtime.InteropServices;

namespace AudioSwitch.Platform.Windows;

[ComVisible(true), Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMNotificationClient
{
    void OnDeviceStateChanged(nint id, uint state);
    void OnDeviceAdded(nint id);
    void OnDeviceRemoved(nint id);
    void OnDefaultDeviceChanged(int flow, int role, nint id);
    void OnPropertyValueChanged(nint id, PropertyKey key);
}

[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
internal sealed class AudioNotifications : IMMNotificationClient, IDisposable
{
    private readonly IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
    private readonly Action changed;

    public AudioNotifications(Action changed)
    {
        this.changed = changed;
        try
        {
            enumerator.RegisterEndpointNotificationCallback(this);
        }
        catch
        {
            Marshal.ReleaseComObject(enumerator);
            throw;
        }
    }

    public void OnDeviceStateChanged(nint id, uint state) => changed();
    public void OnDeviceAdded(nint id) => changed();
    public void OnDeviceRemoved(nint id) => changed();
    public void OnDefaultDeviceChanged(int flow, int role, nint id)
    {
        if (flow == 0)
        {
            changed();
        }
    }
    public void OnPropertyValueChanged(nint id, PropertyKey key)
    {
        // Only names are displayed. State and default changes have dedicated callbacks.
        if (IsDisplayProperty(key)) changed();
    }

    internal static bool IsDisplayProperty(PropertyKey key)
    {
        var name = CoreAudioReader.FriendlyName;
        return key.Id == name.Id && key.Format == name.Format;
    }

    public void Dispose()
    {
        try
        {
            enumerator.UnregisterEndpointNotificationCallback(this);
        }
        finally
        {
            Marshal.ReleaseComObject(enumerator);
        }
    }
}
