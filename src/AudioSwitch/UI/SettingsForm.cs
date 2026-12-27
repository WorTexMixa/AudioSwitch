using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using AudioSwitch.Audio;
using AudioSwitch.Hotkeys;
using AudioSwitch.Models;
using Microsoft.Win32;

namespace AudioSwitch.UI;

internal sealed class SettingsForm : Form
{
    private readonly Action<AppSettings> apply;
    private readonly Shortcut[] shortcuts;
    private readonly DeviceBinding?[] selection = new DeviceBinding?[2];
    private readonly SettingsButton[] pickers = new SettingsButton[2];
    private readonly SettingsButton[] recorders = new SettingsButton[3];
    private readonly Label[] states = new Label[2];
    private readonly SettingsToggle startup = new();
    private readonly SettingsToggle notifications = new();
    private readonly SettingsToggle communications = new();
    private readonly AppSettings? original;
    private readonly Label current;
    private readonly Label status;
    private readonly SettingsButton theme;
    private readonly ToolTip tips = new();
    private readonly ContextMenuStrip choices = new();
    private readonly Font bodyFont = new("Segoe UI", 10);
    private readonly Font titleFont = new("Segoe UI Semibold", 18);
    private readonly Font strong = new("Segoe UI Semibold", 10);
    private readonly Font symbols = new("Segoe MDL2 Assets", 15);
    private Appearance palette;
    private string mode;
    private int recording = -1;
    private const string Hint = "Click a shortcut and press a new combination. Esc cancels recording.";

    public SettingsForm(AppSettings? settings, Action<AppSettings> apply, bool? startupEnabled)
    {
        this.apply = apply;
        original = settings;
        mode = settings?.Theme is "Light" or "Dark" ? settings.Theme : "System";
        palette = Appearance.Resolve(mode);
        shortcuts = settings?.Shortcuts() ?? Shortcut.ParseSet(["Ctrl+Alt+1", "Ctrl+Alt+2", "Ctrl+Alt+3"])!;
        SuspendLayout();
        Text = "AudioSwitch settings";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        DoubleBuffered = true;
        Font = bodyFont;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(706, 630);
        AutoScroll = true;

        Caption("Audio outputs", 24, 14, 385, 38, titleFont);
        current = Caption("", 25, 56, 654, 23);
        current.AutoEllipsis = true;
        var refresh = ButtonAt("Refresh", 430, 19, 108);
        refresh.Click += (_, _) => RefreshDevices();
        theme = ButtonAt("", 546, 19, 136, chevron: true);
        theme.Click += (_, _) => ChooseTheme();
        tips.SetToolTip(theme, "Appearance");
        Caption("Playback devices", 25, 95, 344, 24, strong);
        Caption("Global shortcuts", 473, 95, 190, 24, strong);

        for (int i = 0; i < 3; i++)
        {
            int slot = i;
            int y = 124 + 91 * i;
            Caption(i == 2 ? "\uE8AB" : "\uE767", 43, y + 27, 34, 29, symbols);
            if (i < 2)
            {
                selection[i] = settings?.Devices[i];
                Caption($"Output {i + 1}", 86, y + 9, 90, 23, strong);
                states[i] = Caption("", 181, y + 9, 247, 23);
                pickers[i] = ButtonAt("", 86, y + 35, 357, chevron: true);
                pickers[i].Click += (_, _) => ChooseDevice(slot);
            }
            else
            {
                Caption("Toggle outputs", 86, y + 15, 340, 24, strong);
                Caption("Switch between the two selected devices", 86, y + 40, 365, 25);
            }
            var key = ButtonAt("", 473, y + (i == 2 ? 23 : 35), 190, keycaps: true);
            recorders[i] = key;
            key.Click += (_, _) => BeginRecording(slot);
            key.Leave += (_, _) => EndRecording();
            DrawShortcut(i);
        }

        AddToggle(startup, "Start with Windows", 405, startupEnabled ?? settings?.StartWithWindows ?? false);
        startup.Enabled = startupEnabled.HasValue;
        AddToggle(notifications, "Show notifications after switching", 442, settings?.ShowNotifications ?? true);
        AddToggle(communications, "Also switch the default communications output", 479, settings?.SwitchCommunicationsDevice ?? false);
        tips.SetToolTip(startup, "Launch AudioSwitch in the tray when you sign in.");
        tips.SetToolTip(communications, "Applies on the next switch. Microphones and app-specific outputs are unchanged.");

        status = Caption(Hint, 25, 531, 655, 41);
        var cancel = ButtonAt("Cancel", 410, 575, 112);
        cancel.DialogResult = DialogResult.Cancel;
        var save = ButtonAt("Save changes", 530, 575, 152, primary: true);
        save.Click += (_, _) => Save();
        AcceptButton = save;
        CancelButton = cancel;
        Deactivate += (_, _) => EndRecording();
        ApplyTheme();
        RefreshDevices();
        ResumeLayout(true);
    }

    private void AddToggle(SettingsToggle toggle, string label, int y, bool value)
    {
        toggle.Text = label;
        toggle.Checked = value;
        toggle.TabIndex = Controls.Count;
        toggle.SetBounds(40, y, 626, 34);
        Controls.Add(toggle);
    }

    private Label Caption(string text, int x, int y, int width, int height, Font? font = null)
    {
        var label = new Label { Text = text, Font = font ?? Font, UseMnemonic = false, BackColor = Color.Transparent };
        label.SetBounds(x, y, width, height);
        Controls.Add(label);
        return label;
    }

    private SettingsButton ButtonAt(string text, int x, int y, int width, bool primary = false,
        bool chevron = false, bool keycaps = false)
    {
        var button = new SettingsButton { Text = text, Primary = primary, Chevron = chevron,
            Keycaps = keycaps, Font = primary || keycaps ? strong : Font, TabIndex = Controls.Count };
        button.SetBounds(x, y, width, 36);
        Controls.Add(button);
        return button;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        base.OnPaintBackground(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var surface = new SolidBrush(palette.Surface);
        using var border = new Pen(palette.Border);
        int radius = LogicalToDeviceUnits(9);
        using var options = new GraphicsPath();
        var bounds = new Rectangle(LogicalToDeviceUnits(24), LogicalToDeviceUnits(397),
            LogicalToDeviceUnits(658), LogicalToDeviceUnits(123));
        bounds.Offset(AutoScrollPosition);
        options.AddRoundedRectangle(bounds, new Size(radius, radius));
        g.FillPath(surface, options);
        g.DrawPath(border, options);
        for (int i = 0; i < 3; i++)
        {
            using var card = new GraphicsPath();
            var rect = new Rectangle(LogicalToDeviceUnits(24), LogicalToDeviceUnits(124 + 91 * i),
                LogicalToDeviceUnits(658), LogicalToDeviceUnits(83));
            rect.Offset(AutoScrollPosition);
            card.AddRoundedRectangle(rect, new Size(radius, radius));
            g.FillPath(surface, card);
            g.DrawPath(border, card);
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ApplyTheme();
        RefreshDevices();
        SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
        var workArea = Screen.FromControl(this).WorkingArea;
        if (Height > workArea.Height || Width > workArea.Width)
        {
            Size = new Size(Math.Min(Width, workArea.Width), Math.Min(Height, workArea.Height));
            CenterToScreen();
        }
        pickers[0].Focus();
    }

    private void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired)
        {
            BeginInvoke(() => OnPreferenceChanged(sender, e));
            return;
        }
        ApplyTheme();
        RefreshDevices();
    }

    private void ApplyTheme()
    {
        palette = Appearance.Resolve(mode);
        BackColor = palette.Canvas;
        ForeColor = palette.Text;
        theme.Text = mode;
        theme.AccessibleName = $"Theme: {mode}";
        foreach (var toggle in Controls.OfType<SettingsToggle>())
        {
            toggle.Palette = palette;
        }
        foreach (var button in Controls.OfType<SettingsButton>())
        {
            button.Palette = palette;
            button.BackColor = pickers.Contains(button) || recorders.Contains(button)
                ? palette.Surface : palette.Canvas;
        }
        foreach (var label in Controls.OfType<Label>())
        {
            label.ForeColor = label.Font == symbols ? palette.Accent : label.Font == Font ? palette.Muted : palette.Text;
        }
        choices.BackColor = palette.Surface;
        choices.ForeColor = palette.Text;
        choices.Renderer = new MenuRenderer(palette);
        if (IsHandleCreated && OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            int dark = palette.Dark ? 1 : 0;
            DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int));
        }
        Invalidate(true);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

    private sealed class MenuRenderer(Appearance colors) : ToolStripSystemRenderer
    {
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            using var brush = new SolidBrush(e.Item.Selected ? colors.Hover : colors.Surface);
            e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = colors.Text;
            base.OnRenderItemText(e);
        }
    }

    private void ClearChoices()
    {
        while (choices.Items.Count > 0) choices.Items[0].Dispose();
    }

    private void ChooseTheme()
    {
        ClearChoices();
        foreach (var option in new[] { "System", "Light", "Dark" })
        {
            var item = new ToolStripMenuItem(option) { Checked = mode == option };
            item.Click += (_, _) => { mode = option; ApplyTheme(); RefreshDevices(); };
            choices.Items.Add(item);
        }
        choices.Show(theme, new Point(0, theme.Height));
    }

    private void ChooseDevice(int index)
    {
        var devices = RefreshDevices();
        if (devices.Count == 0) return;
        ClearChoices();
        foreach (var output in devices)
        {
            var item = new ToolStripMenuItem(output.Name.Replace("&", "&&"))
            {
                Checked = output.Id == selection[index]?.Id
            };
            item.Click += (_, _) =>
            {
                selection[index] = new DeviceBinding(output.Id, output.Name, shortcuts[index].ToString());
                RefreshDevices();
            };
            choices.Items.Add(item);
        }
        choices.Show(pickers[index], new Point(0, pickers[index].Height));
    }

    public IReadOnlyList<AudioDevice> RefreshDevices(IReadOnlyList<AudioDevice>? snapshot = null)
    {
        IReadOnlyList<AudioDevice> devices;
        try
        {
            devices = snapshot ?? AudioDeviceService.GetActiveOutputs();
        }
        catch (Exception error) when (error is COMException or InvalidCastException or UnauthorizedAccessException)
        {
            ShowAudioUnavailable();
            return [];
        }
        DisplayDevices(devices);
        return devices;
    }

    private void DisplayDevices(IReadOnlyList<AudioDevice> devices)
    {
        var active = devices.FirstOrDefault(d => d.DefaultRoles.Contains(AudioRole.Multimedia));
        current.Text = $"Current output: {active?.Name ?? "Unavailable"}";
        for (int i = 0; i < 2; i++)
        {
            var selected = selection[i];
            var device = devices.FirstOrDefault(d => d.Id == selected?.Id);
            pickers[i].Text = device?.Name ?? selected?.Name ?? "Choose an output";
            pickers[i].AccessibleName = $"Output {i + 1}: {pickers[i].Text}";
            tips.SetToolTip(pickers[i], pickers[i].Text);
            bool isActive = device is not null && device.Id == active?.Id;
            states[i].Text = selected is null ? "" : device is null ? "Offline" : isActive ? "●  Current" : "Connected";
            states[i].ForeColor = device is null ? palette.Error : isActive ? palette.Active : palette.Muted;
        }
        if (recording < 0)
        {
            if (devices.Count < 2) Report("Connect two outputs and refresh the list.");
            else Report(Hint, false);
        }
    }

    public void ShowAudioUnavailable()
    {
        DisplayDevices([]);
        Report("Cannot read audio devices. Check Windows Audio and try again.");
    }

    private void Report(string text, bool error = true)
    {
        status.Text = text;
        status.ForeColor = error ? palette.Error : palette.Muted;
    }

    private void DrawShortcut(int index)
    {
        var button = recorders[index];
        button.Recording = recording == index;
        button.Text = button.Recording ? "Press keys…" : shortcuts[index].ToString().Replace("+", " + ");
        button.AccessibleName = $"{(index == 2 ? "Toggle" : $"Output {index + 1}")} shortcut: {button.Text}";
    }

    private void BeginRecording(int index)
    {
        recording = index;
        DrawShortcut(index);
        Report("Press Ctrl or Alt with a letter or digit. Shift is optional. Esc cancels.", false);
    }

    private void EndRecording()
    {
        if (recording < 0) return;
        int index = recording;
        recording = -1;
        DrawShortcut(index);
        Report(Hint, false);
    }

    public void CaptureShortcut(Shortcut shortcut)
    {
        if (recording < 0 || !ContainsFocus) return;
        if (shortcut == new Shortcut(Hotkeys.Modifiers.Ctrl, 'C'))
        {
            Report("Ctrl+C is reserved. Choose another shortcut.");
            return;
        }
        shortcuts[recording] = shortcut;
        EndRecording();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (recording < 0) return base.ProcessCmdKey(ref msg, keyData);
        var code = keyData & Keys.KeyCode;
        if (code == Keys.Escape)
        {
            EndRecording();
            return true;
        }
        if (code == Keys.Tab || keyData == (Keys.Alt | Keys.F4)) return base.ProcessCmdKey(ref msg, keyData);
        if (code is Keys.ControlKey or Keys.Menu or Keys.ShiftKey) return true;
        if ((keyData & (Keys.Control | Keys.Alt)) != 0 &&
            code is >= Keys.A and <= Keys.Z or >= Keys.D0 and <= Keys.D9)
        {
            var flags = (keyData.HasFlag(Keys.Control) ? Hotkeys.Modifiers.Ctrl : 0)
                | (keyData.HasFlag(Keys.Alt) ? Hotkeys.Modifiers.Alt : 0)
                | (keyData.HasFlag(Keys.Shift) ? Hotkeys.Modifiers.Shift : 0);
            CaptureShortcut(new Shortcut(flags, (char)code));
        }
        else Report("Use Ctrl or Alt with A–Z or a top-row digit.");
        return true;
    }

    private void Save()
    {
        var active = RefreshDevices();
        // Allow preference changes even when an existing device is temporarily disconnected.
        bool samePair = original is not null && selection[0]?.Id == original.Devices[0].Id
            && selection[1]?.Id == original.Devices[1].Id;
        var first = active.FirstOrDefault(d => d.Id == selection[0]?.Id);
        var second = active.FirstOrDefault(d => d.Id == selection[1]?.Id);
        if (!samePair && (first is null || second is null || first.Id == second.Id))
        {
            Report("Select two different connected outputs.");
            return;
        }
        if (shortcuts.Distinct().Count() != 3)
        {
            Report("Choose three different shortcuts.");
            return;
        }
        try
        {
            apply(new AppSettings(1, [
                selection[0]! with { Name = first?.Name ?? selection[0]!.Name, Hotkey = shortcuts[0].ToString() },
                selection[1]! with { Name = second?.Name ?? selection[1]!.Name, Hotkey = shortcuts[1].ToString() }
            ], shortcuts[2].ToString())
            {
                Theme = mode,
                StartWithWindows = startup.Checked,
                ShowNotifications = notifications.Checked,
                SwitchCommunicationsDevice = communications.Checked
            });
            DialogResult = DialogResult.OK;
        }
        catch (Win32Exception error)
        {
            Report(error.Message);
        }
        catch (InvalidDataException error)
        {
            Report(error.Message);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            Report("Cannot save settings. Previous assignments are still active.");
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
            choices.Dispose();
            tips.Dispose();
            bodyFont.Dispose();
            strong.Dispose();
            symbols.Dispose();
            titleFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
