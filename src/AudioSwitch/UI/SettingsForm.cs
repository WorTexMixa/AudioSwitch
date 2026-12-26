using System.ComponentModel;
using System.Runtime.InteropServices;
using AudioSwitch.Audio;
using AudioSwitch.Models;

namespace AudioSwitch.UI;

internal sealed class SettingsForm : Form
{
    private sealed record Output(string Id, string Name, bool Online)
    {
        public override string ToString() => Online ? Name : $"{Name} (offline)";
    }

    private readonly ComboBox[] devices = [new(), new()];
    private readonly ComboBox[] modifiers = [new(), new(), new()];
    private readonly ComboBox[] keys = [new(), new(), new()];
    private readonly Label status = new();
    private readonly Action<AppSettings> apply;

    public SettingsForm(AppSettings? settings, Action<AppSettings> apply)
    {
        this.apply = apply;
        Text = "AudioSwitch settings";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(656, 360);
        BackColor = SystemColors.Window;
        ForeColor = SystemColors.WindowText;

        AddLabel("Playback devices", 24, 22, 350);
        AddLabel("Global shortcuts", 414, 22, 220);
        var shortcuts = settings?.Shortcuts() ?? Shortcut.ParseSet(["Ctrl+Alt+1", "Ctrl+Alt+2", "Ctrl+Alt+3"])!;
        for (int i = 0; i < 3; i++)
        {
            int y = 54 + i * 50;
            if (i < 2)
            {
                SetPicker(devices[i], $"Output {i + 1}", 24, y, 374);
                devices[i].DropDownWidth = 540;
                if (settings is not null)
                {
                    var saved = settings.Devices[i];
                    devices[i].Items.Add(new Output(saved.Id, saved.Name, false));
                    devices[i].SelectedIndex = 0;
                }
            }
            else
            {
                AddLabel("Toggle between these outputs", 24, y + 4, 374);
            }

            SetPicker(modifiers[i], $"Shortcut {i + 1} modifiers", 414, y, 138);
            SetPicker(keys[i], $"Shortcut {i + 1} key", 562, y, 70);
            modifiers[i].Items.AddRange(["Ctrl+Alt", "Ctrl+Shift", "Alt+Shift", "Ctrl+Alt+Shift", "Ctrl", "Alt"]);
            foreach (char key in "1234567890ABCDEFGHIJKLMNOPQRSTUVWXYZ")
            {
                keys[i].Items.Add(key.ToString());
            }
            string shortcut = shortcuts[i].ToString();
            modifiers[i].SelectedItem = shortcut[..^2];
            keys[i].SelectedItem = shortcut[^1..];
        }

        AddLabel("Saving updates your shortcuts immediately and leaves the current output unchanged.", 24, 201, 608);
        status.SetBounds(24, 231, 608, 52);
        status.ForeColor = SystemColors.HotTrack;
        status.UseMnemonic = false;
        Controls.Add(status);

        var refresh = new Button { Text = "Refresh devices" };
        refresh.SetBounds(24, 299, 148, 36);
        refresh.Click += (_, _) => RefreshDevices();
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        cancel.SetBounds(406, 299, 108, 36);
        var save = new Button { Text = "Save" };
        save.SetBounds(524, 299, 108, 36);
        save.Click += (_, _) => Save();
        Controls.AddRange([refresh, cancel, save]);
        AcceptButton = save;
        CancelButton = cancel;
        RefreshDevices();
    }

    private void AddLabel(string text, int x, int y, int width)
    {
        var label = new Label { Text = text };
        label.SetBounds(x, y, width, 25);
        Controls.Add(label);
    }

    private void SetPicker(ComboBox picker, string label, int x, int y, int width)
    {
        picker.AccessibleName = label;
        picker.DropDownStyle = ComboBoxStyle.DropDownList;
        picker.SetBounds(x, y, width, 28);
        Controls.Add(picker);
    }

    private void RefreshDevices()
    {
        try
        {
            var active = AudioDeviceService.GetActiveOutputs();
            foreach (var picker in devices)
            {
                var previous = picker.SelectedItem as Output;
                picker.Items.Clear();
                foreach (var device in active)
                {
                    int index = picker.Items.Add(new Output(device.Id, device.Name, true));
                    if (device.Id == previous?.Id)
                    {
                        picker.SelectedIndex = index;
                    }
                }
                if (previous is not null && picker.SelectedIndex < 0)
                {
                    picker.SelectedIndex = picker.Items.Add(previous with { Online = false });
                }
            }
            status.Text = active.Count < 2 ? "Connect two outputs, then refresh the device list." : "";
        }
        catch (Exception error) when (error is COMException or InvalidCastException or UnauthorizedAccessException)
        {
            status.Text = "Cannot read audio devices. Check Windows Audio and try again.";
        }
    }

    private void Save()
    {
        RefreshDevices();
        if (status.Text.Length > 0)
        {
            return;
        }
        if (devices[0].SelectedItem is not Output { Online: true } first ||
            devices[1].SelectedItem is not Output { Online: true } second || first.Id == second.Id)
        {
            status.Text = "Select two different connected outputs.";
            return;
        }

        var bindings = modifiers.Zip(keys, (modifier, key) => $"{modifier.Text}+{key.Text}").ToArray();
        if (Shortcut.ParseSet(bindings) is null)
        {
            status.Text = "Choose three different shortcuts. Ctrl+C is reserved.";
            return;
        }

        try
        {
            apply(new AppSettings(1, [
                new DeviceBinding(first.Id, first.Name, bindings[0]),
                new DeviceBinding(second.Id, second.Name, bindings[1])
            ], bindings[2]));
            DialogResult = DialogResult.OK;
        }
        catch (Win32Exception error)
        {
            status.Text = error.Message;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            status.Text = "Cannot save settings. Previous assignments are still active.";
        }
    }
}
