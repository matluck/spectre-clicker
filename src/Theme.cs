using System.Drawing.Drawing2D;

namespace MouseRecorder;

/// <summary>Dark colour palette and drawing helpers shared by the custom controls.</summary>
internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(13, 17, 23);
    public static readonly Color Surface = Color.FromArgb(22, 27, 34);
    public static readonly Color SurfaceHover = Color.FromArgb(32, 39, 49);
    public static readonly Color SurfacePressed = Color.FromArgb(42, 50, 62);
    public static readonly Color SurfaceDisabled = Color.FromArgb(17, 21, 27);
    public static readonly Color Border = Color.FromArgb(42, 50, 61);
    public static readonly Color Text = Color.FromArgb(230, 237, 243);
    public static readonly Color TextMuted = Color.FromArgb(139, 148, 158);
    public static readonly Color TextDisabled = Color.FromArgb(72, 80, 90);
    public static readonly Color Accent = Color.FromArgb(230, 255, 26); // neon yellow, as in the icon
    public static readonly Color Record = Color.FromArgb(255, 77, 94);

    public static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>COLORREF (0x00BBGGRR) for DWM attributes.</summary>
    public static int ToColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);
}
