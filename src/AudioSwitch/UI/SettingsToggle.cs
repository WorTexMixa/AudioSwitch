using System.Drawing.Drawing2D;

namespace AudioSwitch.UI;

internal sealed class SettingsToggle : CheckBox
{
    internal Appearance Palette = UI.Appearance.Resolve("Light");

    public SettingsToggle()
    {
        AutoSize = false;
        SetStyle(ControlStyles.Opaque, true);
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        UseMnemonic = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var p = Palette;
        // WinForms can reuse a buffer previously painted by a different control.
        g.Clear(p.Surface);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int S(int value) => LogicalToDeviceUnits(value);
        int x = Width - S(45);
        int y = (Height - S(20)) / 2;
        var color = Enabled ? p.Text : p.Muted;
        using var track = new GraphicsPath();
        track.AddRoundedRectangle(new Rectangle(x, y, S(40), S(20)), new Size(S(20), S(20)));
        using var fill = new SolidBrush(Checked ? p.Accent : p.Canvas);
        using var outline = new Pen(Checked ? p.Accent : p.Muted);
        using var thumb = new SolidBrush(Checked ? p.AccentText : p.Muted);
        g.FillPath(fill, track);
        g.DrawPath(outline, track);
        g.FillEllipse(thumb, x + S(Checked ? 24 : 4), y + S(4), S(12), S(12));
        const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        TextRenderer.DrawText(g, Text, Font, new Rectangle(S(3), 0, x - S(110), Height), color, flags);
        TextRenderer.DrawText(g, Enabled ? (Checked ? "On" : "Off") : "Unavailable", Font,
            new Rectangle(x - S(106), 0, S(94), Height), p.Muted, flags | TextFormatFlags.Right);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -1, -1), p.Text, p.Surface);
    }
}
