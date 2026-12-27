using System.ComponentModel;
using AudioSwitch.Configuration;
using AudioSwitch.UI;
using System.Runtime.InteropServices;
using AudioSwitch.Audio;
using AudioSwitch.Hotkeys;
using AudioSwitch.Models;
using AudioSwitch.Platform.Windows;

namespace AudioSwitch.Tray;

internal sealed class TrayContext : ApplicationContext
{
    private readonly NotifyIcon icon = new();
    private readonly Icon artwork = TrayIcon.Create();
    private readonly ContextMenuStrip menu = new();
    private readonly ToolStripMenuItem current = new() { Enabled = false };
    private readonly ToolStripMenuItem[] outputs = [new(), new()];
    private readonly ToolStripMenuItem toggle = new("Toggle outputs");
    private readonly ToolStripMenuItem other = new("Other outputs");
    private readonly SettingsService store;
    private readonly StartupService startup = new();
    private bool? startupAtOpen;
    private readonly HotkeyService.Registration registration;
    private AppSettings? settings;
    private SettingsForm? editor;
    private bool IsEditing => editor is not null;
    private readonly HotkeyWindow window;
    private int pending;

    public TrayContext(SettingsService store, AppSettings? settings)
    {
        this.store = store;
        this.settings = settings;
        window = new HotkeyWindow(HandleShortcut);
        registration = new HotkeyService.Registration([], window.Handle);
        menu.Items.Add(current);
        menu.Items.Add(new ToolStripSeparator());
        for (int i = 0; i < outputs.Length; i++)
        {
            int index = i;
            outputs[i].Click += (_, _) => Activate(index);
            menu.Items.Add(outputs[i]);
        }
        toggle.Click += (_, _) => Activate(2);
        menu.Items.Add(toggle);
        menu.Items.Add(other);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Settings…", null, (_, _) => EditSettings());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        menu.Opening += (_, args) =>
        {
            args.Cancel = IsEditing;
            if (!IsEditing) RefreshOutputs();
        };
        icon.ContextMenuStrip = menu;
        icon.Icon = artwork;
    }

    public void Run()
    {
        using var events = new AudioNotifications(QueueRefresh);
        if (settings is not null)
        {
            try
            {
                Apply(settings, false);
            }
            catch (Win32Exception error)
            {
                MessageBox.Show(error.Message, "AudioSwitch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                if (!EditSettings()) return;
            }
        }
        else if (!EditSettings())
        {
            return;
        }

        RefreshOutputs();
        icon.Visible = true;
        Application.Run(this);
    }

    private void HandleShortcut(int id)
    {
        int index = registration.IndexOf(id);
        if (index >= 0)
        {
            if (editor is not null && settings is not null) editor.CaptureShortcut(settings.Shortcuts()[index]);
            else Activate(index);
        }
    }

    private void Apply(AppSettings next, bool persist)
    {
        var shortcuts = next.Shortcuts();
        registration.Replace(shortcuts, () =>
        {
            if (persist)
            {
                if (startupAtOpen is bool original && original != next.StartWithWindows)
                    startup.Save(next.StartWithWindows, () => store.Save(next, false));
                else
                    store.Save(next, false);
            }
        });
        settings = next;
        outputs[0].ShortcutKeyDisplayString = shortcuts[0].ToString();
        outputs[1].ShortcutKeyDisplayString = shortcuts[1].ToString();
        toggle.ShortcutKeyDisplayString = shortcuts[2].ToString();
    }

    private bool EditSettings()
    {
        if (IsEditing) return false;
        try
        {
            try
            {
                startupAtOpen = startup.IsEnabled();
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                startupAtOpen = null;
            }
            using var form = new SettingsForm(settings, next => Apply(next, true), startupAtOpen) { Icon = artwork };
            editor = form;
            if (form.ShowDialog() != DialogResult.OK) return false;
            RefreshOutputs();
            return true;
        }
        finally
        {
            editor = null;
        }
    }

    // Core Audio callbacks can arrive on worker threads and in bursts.
    private void QueueRefresh()
    {
        if (Interlocked.Exchange(ref pending, 1) != 0)
        {
            return;
        }
        try
        {
            window.BeginInvoke(() =>
            {
                Interlocked.Exchange(ref pending, 0);
                RefreshOutputs();
            });
        }
        catch (InvalidOperationException)
        {
            // The window was destroyed while a notification was in flight.
        }
    }

    private void RefreshOutputs()
    {
        if (settings is null)
        {
            editor?.RefreshDevices();
            return;
        }
        try
        {
            var devices = AudioDeviceService.GetActiveOutputs();
            editor?.RefreshDevices(devices);
            if (!other.DropDown.Visible) UpdateOtherOutputs(devices, settings);
            var active = devices.FirstOrDefault(d => d.DefaultRoles.Contains(AudioRole.Multimedia));
            string name = active?.Name ?? "Unavailable";
            current.Text = $"Current: {Escape(name)}";
            string tooltip = $"AudioSwitch — {name}";
            icon.Text = tooltip.Length > 63 ? tooltip[..62] + "…" : tooltip;
            for (int i = 0; i < outputs.Length; i++)
            {
                var binding = settings.Devices[i];
                var device = devices.FirstOrDefault(d => d.Id == binding.Id);
                outputs[i].Enabled = device is not null;
                outputs[i].Checked = active?.Id == binding.Id;
                outputs[i].Text = device is null ? $"{Escape(binding.Name)} (offline)" : Escape(device.Name);
            }
            toggle.Enabled = outputs.All(item => item.Enabled) && outputs.Any(item => item.Checked);
        }
        catch (Exception error) when (IsAudioError(error))
        {
            editor?.ShowAudioUnavailable();
            icon.Text = "AudioSwitch — Audio unavailable";
            current.Text = "Audio unavailable";
            foreach (var item in outputs)
            {
                item.Enabled = item.Checked = false;
            }
            other.Enabled = toggle.Enabled = false;
        }
    }

    private void UpdateOtherOutputs(IReadOnlyList<AudioDevice> devices, AppSettings assigned)
    {
        var items = other.DropDownItems;
        int index = 0;
        foreach (var device in devices)
        {
            if (device.Id == assigned.Devices[0].Id || device.Id == assigned.Devices[1].Id) continue;
            if (index == items.Count)
            {
                var added = new ToolStripMenuItem();
                added.Click += SelectOtherOutput;
                items.Add(added);
            }
            var item = (ToolStripMenuItem)items[index++];
            item.Tag = device.Id;
            item.Text = Escape(device.Name);
            item.Checked = device.DefaultRoles.Contains(AudioRole.Multimedia);
        }
        while (items.Count > index) items[items.Count - 1].Dispose();
        other.Enabled = index > 0;
    }

    private void SelectOtherOutput(object? sender, EventArgs args)
    {
        if (sender is ToolStripMenuItem { Tag: string id }) Activate(0, id);
    }

    private void Activate(int index, string? explicitId = null)
    {
        if (settings is null || IsEditing) return;
        try
        {
            var first = settings.Devices[0];
            var second = settings.Devices[1];
            string? id = explicitId ?? (index == 2
                ? AudioSwitchService.GetToggleTargetId(first.Id, second.Id)
                : settings.Devices[index].Id);
            if (id is null)
            {
                Warn("Choose one of the assigned outputs before toggling.");
                return;
            }
            var result = AudioSwitchService.SwitchTo(id, settings.SwitchCommunicationsDevice);
            if (result is null)
            {
                Warn("Output unavailable. Reconnect it or choose another device in Settings.");
            }
            else if (!result.Success)
            {
                Warn("Switch incomplete. Check the Windows output settings.");
            }
            else if (result.ShouldNotify(settings.ShowNotifications))
            {
                string title = settings.SwitchCommunicationsDevice ? "Playback and calls" : "Playback output";
                icon.ShowBalloonTip(2500, title, result.Name, ToolTipIcon.Info);
            }
        }
        catch (Exception error) when (IsAudioError(error))
        {
            Warn($"Windows audio error 0x{error.HResult:X8}.");
        }
        finally
        {
            RefreshOutputs();
        }
    }

    private static bool IsAudioError(Exception error) =>
        error is COMException or InvalidCastException or UnauthorizedAccessException;

    private static string Escape(string name) => name.Replace("&", "&&");

    private void Warn(string text) => icon.ShowBalloonTip(3000, "AudioSwitch", text, ToolTipIcon.Warning);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            icon.Visible = false;
            icon.Dispose();
            artwork.Dispose();
            menu.Dispose();
            registration.Dispose();
            window.Dispose();
        }
        base.Dispose(disposing);
    }

    private sealed class HotkeyWindow(Action<int> onPressed) : Control
    {
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == HotkeyNative.Hotkey && message.WParam >= 1 && message.WParam <= 0xBFFF)
            {
                onPressed((int)message.WParam);
                return;
            }
            base.WndProc(ref message);
        }
    }
}
