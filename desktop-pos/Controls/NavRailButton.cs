using desktop_pos.Helpers;

namespace desktop_pos.Controls;

public sealed class NavRailButton : Control
{
    private bool _hover;
    private bool _selected;

    public NavRailButton(string text, NavIcon icon)
    {
        Text = text;
        Icon = icon;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        TabStop = false;
        Size = new Size(156, 42);
    }

    public NavIcon Icon { get; }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Selected
    {
        get => _selected;
        set
        {
            _selected = value;
            Invalidate();
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Theme.White);

        var fill = _selected
            ? Theme.EmeraldTint
            : _hover
                ? Theme.LoginSlate100
                : Theme.White;
        var fore = _selected ? Theme.LoginEmerald800 : Theme.LoginSlate600;
        using var brush = new SolidBrush(fill);
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        GraphicsHelper.FillRoundedRectangle(e.Graphics, brush, bounds, S(10));

        if (_selected)
        {
            using var bar = new SolidBrush(Theme.LoginEmerald700);
            var barHeight = S(18);
            GraphicsHelper.FillRoundedRectangle(
                e.Graphics,
                bar,
                new Rectangle(S(4), (Height - barHeight) / 2, S(3), barHeight),
                S(2));
        }

        var iconSize = S(18);
        var iconBounds = new Rectangle(S(14), (Height - iconSize) / 2, iconSize, iconSize);
        switch (Icon)
        {
            case NavIcon.Menu:
                GraphicsHelper.DrawMenuIcon(e.Graphics, iconBounds, fore);
                break;
            case NavIcon.Hub:
                GraphicsHelper.DrawGridIcon(e.Graphics, iconBounds, fore);
                break;
            default:
                GraphicsHelper.DrawBoxIcon(e.Graphics, iconBounds, fore);
                break;
        }

        using var font = new Font("Segoe UI Semibold", 9.5f, _selected ? FontStyle.Bold : FontStyle.Regular);
        TextRenderer.DrawText(
            e.Graphics,
            Text,
            font,
            new Rectangle(S(40), 0, Math.Max(S(40), Width - S(48)), Height),
            fore,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    private int S(int value)
    {
        return DpiScale.Px(this, value);
    }

    public enum NavIcon
    {
        Menu,
        Hub,
        Products
    }
}
