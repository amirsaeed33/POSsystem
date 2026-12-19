using desktop_pos.Helpers;

namespace desktop_pos.Controls;

public sealed class WindowCaptionButton : Control
{
    private bool _hover;

    public WindowCaptionButton(CaptionKind kind)
    {
        Kind = kind;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Size = new Size(36, 28);
        Cursor = Cursors.Hand;
        TabStop = false;
    }

    public CaptionKind Kind { get; }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool RestoreMode { get; set; }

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

        var hoverFill = Kind == CaptionKind.Close ? Theme.LoginRose500 : Theme.LoginSlate100;
        var iconColor = Kind == CaptionKind.Close && _hover ? Theme.White : Theme.LoginSlate500;
        if (_hover)
        {
            using var fill = new SolidBrush(hoverFill);
            GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, new Rectangle(0, 0, Width - 1, Height - 1), 6);
            if (Kind != CaptionKind.Close)
            {
                iconColor = Theme.LoginSlate900;
            }
        }

        using var pen = new Pen(iconColor, 1.5f)
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round
        };

        var midX = Width / 2;
        var midY = Height / 2;
        switch (Kind)
        {
            case CaptionKind.Minimize:
                e.Graphics.DrawLine(pen, midX - 6, midY, midX + 6, midY);
                break;
            case CaptionKind.Maximize when RestoreMode:
                e.Graphics.DrawRectangle(pen, midX - 3, midY - 6, 8, 8);
                e.Graphics.DrawRectangle(pen, midX - 6, midY - 3, 8, 8);
                break;
            case CaptionKind.Maximize:
                e.Graphics.DrawRectangle(pen, midX - 5, midY - 5, 10, 10);
                break;
            default:
                e.Graphics.DrawLine(pen, midX - 5, midY - 5, midX + 5, midY + 5);
                e.Graphics.DrawLine(pen, midX + 5, midY - 5, midX - 5, midY + 5);
                break;
        }
    }

    public enum CaptionKind
    {
        Minimize,
        Maximize,
        Close
    }
}
