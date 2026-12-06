using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace MouseRecorder;

internal enum ButtonGlyph
{
    None,
    Record,
    Stop,
    Play,
    Minus,
    Plus,
}

/// <summary>
/// Flat, rounded dark button with a drawn symbol. Derives from <see cref="Button"/> so keyboard,
/// focus and accessibility behave like a normal button; only the painting is custom.
/// </summary>
internal sealed class ModernButton : Button
{
    private bool _hover;
    private bool _pressed;

    public ModernButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        Cursor = Cursors.Hand;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ButtonGlyph Glyph { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color GlyphColor { get; set; } = Theme.Text;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 10;

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }

        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        _hover = false;
        _pressed = false;
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Background);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float scale = DeviceDpi / 96f;
        Color fill = !Enabled ? Theme.SurfaceDisabled
            : _pressed ? Theme.SurfacePressed
            : _hover ? Theme.SurfaceHover
            : Theme.Surface;
        Color border = Enabled && Focused && ShowFocusCues ? Theme.Accent : Theme.Border;

        var bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using (var path = Theme.RoundedRect(bounds, CornerRadius * scale))
        using (var brush = new SolidBrush(fill))
        using (var pen = new Pen(border, Math.Max(1f, scale)))
        {
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }

        Color glyphColor = Enabled ? GlyphColor : Theme.TextDisabled;
        Color textColor = Enabled ? ForeColor : Theme.TextDisabled;

        float glyphSize = Glyph == ButtonGlyph.None ? 0 : Font.Height * 0.62f;
        float gap = Glyph != ButtonGlyph.None && Text.Length > 0 ? 8 * scale : 0;
        Size textSize = Text.Length > 0
            ? TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPadding)
            : Size.Empty;

        float contentWidth = glyphSize + gap + textSize.Width;
        float x = (Width - contentWidth) / 2f;
        float centerY = Height / 2f;

        if (Glyph != ButtonGlyph.None)
        {
            DrawGlyph(g, Glyph, new RectangleF(x, centerY - glyphSize / 2f, glyphSize, glyphSize), glyphColor, scale);
        }

        if (Text.Length > 0)
        {
            var textRect = new Rectangle((int)(x + glyphSize + gap), 0, textSize.Width + 2, Height);
            TextRenderer.DrawText(g, Text, Font, textRect, textColor, fill,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
        }
    }

    private static void DrawGlyph(Graphics g, ButtonGlyph glyph, RectangleF r, Color color, float scale)
    {
        using var brush = new SolidBrush(color);
        switch (glyph)
        {
            case ButtonGlyph.Record:
                g.FillEllipse(brush, r);
                break;
            case ButtonGlyph.Stop:
            {
                var square = RectangleF.Inflate(r, -r.Width * 0.06f, -r.Height * 0.06f);
                using var path = Theme.RoundedRect(square, 2.5f * scale);
                g.FillPath(brush, path);
                break;
            }

            case ButtonGlyph.Play:
            {
                var path = new[]
                {
                    new PointF(r.Left + r.Width * 0.12f, r.Top),
                    new PointF(r.Right, r.Top + r.Height / 2f),
                    new PointF(r.Left + r.Width * 0.12f, r.Bottom),
                };
                g.FillPolygon(brush, path);
                break;
            }

            case ButtonGlyph.Minus:
            case ButtonGlyph.Plus:
            {
                using var pen = new Pen(color, 2f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                float inset = r.Width * 0.12f;
                float cy = r.Top + r.Height / 2f;
                float cx = r.Left + r.Width / 2f;
                g.DrawLine(pen, r.Left + inset, cy, r.Right - inset, cy);
                if (glyph == ButtonGlyph.Plus)
                {
                    g.DrawLine(pen, cx, r.Top + inset, cx, r.Bottom - inset);
                }

                break;
            }
        }
    }
}
