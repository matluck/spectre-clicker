using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace MouseRecorder;

/// <summary>Rounded dark card used for the status area.</summary>
internal sealed class RoundedPanel : Panel
{
    public RoundedPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = Theme.Surface;

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Background);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float scale = DeviceDpi / 96f;
        using var path = Theme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 12 * scale);
        using var brush = new SolidBrush(FillColor);
        using var pen = new Pen(Theme.Border, Math.Max(1f, scale));
        g.FillPath(brush, path);
        g.DrawPath(pen, path);
    }
}
