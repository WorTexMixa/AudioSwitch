using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace AudioSwitch.Tray;

internal static class TrayIcon
{
    public static Icon Create()
    {
        using var bitmap = new Bitmap(32, 32);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var background = new SolidBrush(Color.FromArgb(22, 50, 91));
        graphics.FillEllipse(background, 0, 0, 31, 31);
        using var pen = new Pen(Color.FromArgb(93, 242, 214), 3)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        int[] heights = [3, 7, 11, 6, 3];
        for (int i = 0; i < heights.Length; i++)
        {
            int x = 6 + 5 * i;
            graphics.DrawLine(pen, x, 16 - heights[i], x, 16 + heights[i]);
        }

        var handle = bitmap.GetHicon();
        try
        {
            using var borrowed = Icon.FromHandle(handle);
            return (Icon)borrowed.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(nint handle);
}
