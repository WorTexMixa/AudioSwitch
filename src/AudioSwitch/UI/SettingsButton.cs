using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace AudioSwitch.UI;

// Keep native button semantics for Tab, Space, Enter and accessibility.
internal sealed class SettingsButton : Button
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Appearance Palette { get; set; } = Appearance.Resolve("Light");
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool Primary { get; init; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool Chevron { get; init; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool Recording { get; set; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool Keycaps { get; init; }

    public SettingsButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        SetStyle(ControlStyles.Opaque, true);
        UseMnemonic = false;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var p = Palette;
        var g = e.Graphics;
        // Paint the entire buffer, including pixels outside the rounded border.
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int ScaleValue(int value) => LogicalToDeviceUnits(value);
        bool hover = ClientRectangle.Contains(PointToClient(MousePosition));
        var fill = Primary ? p.Accent : hover || Recording ? p.Hover : Keycaps ? p.Canvas : p.Surface;
        if (Primary && hover) fill = ControlPaint.Light(fill, 0.12f);
        var text = Primary ? p.AccentText : p.Text;
        using var path = new GraphicsPath();
        path.AddRoundedRectangle(new Rectangle(1, 1, Width - 3, Height - 3), new Size(ScaleValue(6), ScaleValue(6)));
        using var brush = new SolidBrush(fill);
        using var edge = new Pen(Recording || Focused ? p.Accent : Primary ? fill : p.Border,
            ScaleValue(Recording || Focused ? 2 : 1));
        g.FillPath(brush, path);
        g.DrawPath(edge, path);

        const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        if (Chevron)
        {
            int x = Width - ScaleValue(18);
            int y = Height / 2;
            using var pen = new Pen(p.Muted, ScaleValue(1) * 1.4f);
            int d = ScaleValue(4);
            g.DrawLines(pen, new Point[] { new(x-d, y-2), new(x, y+2), new(x+d, y-2) });
            TextRenderer.DrawText(g, Text, Font, new Rectangle(ScaleValue(10), 0, Width - ScaleValue(42), Height),
                text, flags | TextFormatFlags.Left);
        }
        else
        {
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, text, flags | TextFormatFlags.HorizontalCenter);
        }
        if (Focused && ShowFocusCues && Primary)
        {
            ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -5, -5), text, fill);
        }
    }
}
