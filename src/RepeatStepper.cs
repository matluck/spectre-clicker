using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace MouseRecorder;

/// <summary>Dark number stepper (− value +). 0 is shown as ∞ and means endless.</summary>
internal sealed class RepeatStepper : Control
{
    public const int MaxValue = 9999;

    private readonly ModernButton _minus;
    private readonly ModernButton _plus;
    private int _value = 1;

    public RepeatStepper()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        AccessibleName = "Wiederholungen";
        AccessibleRole = AccessibleRole.SpinButton;

        _minus = new ModernButton { Glyph = ButtonGlyph.Minus, AccessibleName = "Weniger Wiederholungen", CornerRadius = 8 };
        _plus = new ModernButton { Glyph = ButtonGlyph.Plus, AccessibleName = "Mehr Wiederholungen", CornerRadius = 8 };
        _minus.Click += (_, _) => Step(-StepSize());
        _plus.Click += (_, _) => Step(StepSize());
        Controls.Add(_minus);
        Controls.Add(_plus);
    }

    public event EventHandler? ValueChanged;

    /// <summary>Number of runs; 0 = endless.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Value
    {
        get => _value;
        set
        {
            int clamped = Math.Clamp(value, 0, MaxValue);
            if (clamped == _value)
            {
                return;
            }

            _value = clamped;
            AccessibleDescription = DisplayText;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private string DisplayText => _value == 0 ? "∞" : _value.ToString();

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        int side = Height;
        _minus.SetBounds(0, 0, side, side);
        _plus.SetBounds(Width - side, 0, side, side);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (Enabled)
        {
            Step(e.Delta > 0 ? 1 : -1);
        }

        base.OnMouseWheel(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Invalidate();
        _minus.Invalidate();
        _plus.Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Background);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float scale = DeviceDpi / 96f;
        int side = Height;
        var field = new RectangleF(side + 4 * scale, 0.5f, Width - 2 * side - 8 * scale, Height - 1f);
        using (var path = Theme.RoundedRect(field, 8 * scale))
        using (var brush = new SolidBrush(Theme.Surface))
        using (var pen = new Pen(Theme.Border, Math.Max(1f, scale)))
        {
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }

        Color color = !Enabled ? Theme.TextDisabled : _value == 0 ? Theme.Accent : ForeColor;
        TextRenderer.DrawText(g, DisplayText, Font, Rectangle.Round(field), color, Theme.Surface,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private static int StepSize() => (ModifierKeys & Keys.Shift) != 0 ? 10 : 1;

    private void Step(int delta) => Value = _value + delta;
}
