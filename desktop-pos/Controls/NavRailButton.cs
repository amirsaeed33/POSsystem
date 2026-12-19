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
        Size = new Size(68, 58);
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
        var fore = _selected ? Theme.LoginEmerald800 : Theme.LoginSlate500;
        using var brush = new SolidBrush(fill);
        GraphicsHelper.FillRoundedRectangle(e.Graphics, brush, new Rectangle(0, 0, Width - 1, Height - 1), 12);

        if (_selected)
        {
            using var bar = new SolidBrush(Theme.LoginEmerald700);
            GraphicsHelper.FillRoundedRectangle(e.Graphics, bar, new Rectangle(0, Height / 2 - 14, 4, 28), 2);
        }

        var iconBounds = new Rectangle((Width - 20) / 2, 8, 20, 20);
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

        using var font = new Font("Segoe UI Semibold", 8f, _selected ? FontStyle.Bold : FontStyle.Regular);
        TextRenderer.DrawText(
            e.Graphics,
            Text,
            font,
            new Rectangle(2, 30, Width - 4, 22),
            fore,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    public enum NavIcon
    {
        Menu,
        Hub,
        Products
    }
}
