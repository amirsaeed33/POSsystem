using desktop_pos.Helpers;

namespace desktop_pos.Controls;

public sealed class ModernButton : Button
{
    private bool _hover;
    private bool _pressed;
    private bool _showTrailingArrow;
    private bool _showLeadingCheck;
    private bool _showLeadingPlus;
    private Color _fillColor = Theme.GreenButton;
    private Color _hoverColor = Theme.GreenButtonHover;
    private Color _pressedColor = Theme.GreenButtonPressed;
    private int _cornerRadius = 12;

    public ModernButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        FlatAppearance.MouseDownBackColor = Color.Transparent;
        FlatAppearance.MouseOverBackColor = Color.Transparent;
        BackColor = Theme.GreenButton;
        ForeColor = Theme.White;
        Font = Theme.ButtonFont;
        Cursor = Cursors.Hand;
        Height = 48;
        TabStop = true;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ShowTrailingArrow
    {
        get => _showTrailingArrow;
        set
        {
            _showTrailingArrow = value;
            Invalidate();
        }
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ShowLeadingCheck
    {
        get => _showLeadingCheck;
        set
        {
            _showLeadingCheck = value;
            Invalidate();
        }
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ShowLeadingPlus
    {
        get => _showLeadingPlus;
        set
        {
            _showLeadingPlus = value;
            Invalidate();
        }
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color FillColor
    {
        get => _fillColor;
        set
        {
            _fillColor = value;
            Invalidate();
        }
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color HoverColor
    {
        get => _hoverColor;
        set
        {
            _hoverColor = value;
            Invalidate();
        }
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color PressedColor
    {
        get => _pressedColor;
        set
        {
            _pressedColor = value;
            Invalidate();
        }
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int CornerRadius
    {
        get => _cornerRadius;
        set
        {
            _cornerRadius = Math.Max(4, value);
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
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        _pressed = true;
        Invalidate();
        base.OnMouseDown(mevent);
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(mevent);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        pevent.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        pevent.Graphics.Clear(Parent?.BackColor ?? Theme.White);

        var fillColor = !Enabled
            ? Color.FromArgb(156, 184, 168)
            : _pressed
                ? _pressedColor
                : _hover
                    ? _hoverColor
                    : _fillColor;

        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        using var brush = new SolidBrush(fillColor);
        GraphicsHelper.FillRoundedRectangle(pevent.Graphics, brush, bounds, _cornerRadius);

        if (_showLeadingPlus)
        {
            var plusTextSize = TextRenderer.MeasureText(Text, Font);
            var plusSize = Math.Max(12, Height / 4);
            var plusContentWidth = plusTextSize.Width + plusSize + 8;
            var plusLeft = Math.Max(8, (Width - plusContentWidth) / 2);
            var plusColor = Enabled ? Theme.White : Color.FromArgb(230, 240, 234);
            GraphicsHelper.DrawPlusIcon(
                pevent.Graphics,
                new Rectangle(plusLeft, (Height - plusSize) / 2, plusSize, plusSize),
                plusColor);
            TextRenderer.DrawText(
                pevent.Graphics,
                Text,
                Font,
                new Rectangle(plusLeft + plusSize + 6, 0, plusTextSize.Width + 4, Height),
                plusColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            return;
        }

        if (_showLeadingCheck && Enabled)
        {
            var checkTextSize = TextRenderer.MeasureText(Text, Font);
            var iconSize = Math.Max(14, Height / 3);
            var checkContentWidth = checkTextSize.Width + iconSize + 8;
            var checkLeft = Math.Max(8, (Width - checkContentWidth) / 2);
            GraphicsHelper.DrawCheckIcon(
                pevent.Graphics,
                new Rectangle(checkLeft, (Height - iconSize) / 2, iconSize, iconSize),
                Theme.White);
            TextRenderer.DrawText(
                pevent.Graphics,
                Text,
                Font,
                new Rectangle(checkLeft + iconSize + 6, 0, checkTextSize.Width + 4, Height),
                Theme.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            return;
        }

        if (!_showTrailingArrow || !Enabled)
        {
            TextRenderer.DrawText(
                pevent.Graphics,
                Text,
                Font,
                ClientRectangle,
                Theme.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            return;
        }

        var textSize = TextRenderer.MeasureText(Text, Font);
        var contentWidth = textSize.Width + 22;
        var textLeft = Math.Max(8, (Width - contentWidth) / 2);
        TextRenderer.DrawText(
            pevent.Graphics,
            Text,
            Font,
            new Rectangle(textLeft, 0, textSize.Width + 4, Height),
            Theme.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        using var arrowPen = new Pen(Theme.White, 1.8f)
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round
        };
        var arrowX = textLeft + textSize.Width + 8;
        var arrowY = Height / 2;
        pevent.Graphics.DrawLine(arrowPen, arrowX, arrowY, arrowX + 12, arrowY);
        pevent.Graphics.DrawLine(arrowPen, arrowX + 7, arrowY - 5, arrowX + 12, arrowY);
        pevent.Graphics.DrawLine(arrowPen, arrowX + 7, arrowY + 5, arrowX + 12, arrowY);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }
}
