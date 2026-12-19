using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using desktop_pos.Helpers;

namespace desktop_pos.Controls;

public sealed class RoundedFilterCombo : Panel
{
    private readonly FlatSelectCombo _combo;
    private bool _focused;
    private bool _hover;

    public RoundedFilterCombo()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.White;
        Cursor = Cursors.Hand;

        _combo = new FlatSelectCombo
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            DrawMode = DrawMode.OwnerDrawFixed,
            Font = new Font("Segoe UI", 9.5f),
            BackColor = Theme.Canvas,
            ForeColor = Theme.LoginSlate700,
            IntegralHeight = false,
            MaxDropDownItems = 12
        };
        _combo.GotFocus += (_, _) => SetFocused(true);
        _combo.LostFocus += (_, _) => SetFocused(false);
        _combo.DrawItem += Combo_DrawItem;
        _combo.SelectedIndexChanged += (_, _) => _combo.Invalidate();
        _combo.DropDown += (_, _) => Invalidate();
        _combo.DropDownClosed += (_, _) => Invalidate();
        _combo.HandleCreated += (_, _) => FlattenNativeBorder(_combo);

        Controls.Add(_combo);
        Height = 40;
        MouseEnter += (_, _) => SetHover(true);
        MouseLeave += (_, _) => SetHover(false);
        _combo.MouseEnter += (_, _) => SetHover(true);
        _combo.MouseLeave += (_, _) => SetHover(false);
        Click += (_, _) => OpenDropDown();
    }

    public ComboBox Combo => _combo;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyItemHeight();
        LayoutCombo();
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        LayoutCombo();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Theme.White);
        if (_combo == null)
        {
            return;
        }

        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        var fillColor = Theme.Canvas;
        var borderColor = _focused || _combo.DroppedDown
            ? Theme.LoginEmerald700
            : _hover ? Theme.LoginSlate400 : Theme.LoginSlate200;
        using var fill = new SolidBrush(fillColor);
        using var pen = new Pen(borderColor, _focused || _combo.DroppedDown ? 1.6f : 1.2f);
        var radius = Math.Max(8, DpiScale.Px(this, 12));
        GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, bounds, radius);
        GraphicsHelper.DrawRoundedRectangle(e.Graphics, pen, bounds, radius);
        _combo.BackColor = fillColor;
        _combo.SurfaceColor = fillColor;
    }

    private void LayoutCombo()
    {
        if (_combo == null || Width <= 0 || Height <= 0)
        {
            return;
        }

        ApplyItemHeight();
        var padX = DpiScale.Px(this, 12);
        var comboHeight = Math.Min(Height - DpiScale.Px(this, 8), Math.Max(_combo.PreferredHeight, DpiScale.Px(this, 24)));
        _combo.SetBounds(padX, (Height - comboHeight) / 2, Math.Max(DpiScale.Px(this, 40), Width - (padX * 2)), comboHeight);
    }

    private void ApplyItemHeight()
    {
        if (_combo == null)
        {
            return;
        }

        _combo.ItemHeight = Math.Max(18, DpiScale.Px(this, 24));
    }

    private void Combo_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0)
        {
            return;
        }

        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var fillColor = selected ? Theme.EmeraldTint : Theme.White;
        var textColor = selected ? Theme.LoginEmerald800 : Theme.LoginSlate700;
        using var fill = new SolidBrush(fillColor);
        e.Graphics.FillRectangle(fill, e.Bounds);
        var text = _combo.Items[e.Index]?.ToString() ?? string.Empty;
        var textBounds = Rectangle.Inflate(e.Bounds, -DpiScale.Px(this, 8), 0);
        TextRenderer.DrawText(
            e.Graphics,
            text,
            _combo.Font,
            textBounds,
            textColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }

    private void OpenDropDown()
    {
        _combo.Focus();
        _combo.DroppedDown = true;
    }

    private void SetFocused(bool focused)
    {
        if (_focused == focused)
        {
            return;
        }

        _focused = focused;
        Invalidate();
    }

    private void SetHover(bool hover)
    {
        if (_hover == hover)
        {
            return;
        }

        _hover = hover;
        Invalidate();
    }

    private static void FlattenNativeBorder(ComboBox combo)
    {
        if (!combo.IsHandleCreated)
        {
            return;
        }

        SetWindowTheme(combo.Handle, string.Empty, string.Empty);
    }

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

    private sealed class FlatSelectCombo : ComboBox
    {
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Color SurfaceColor { get; set; } = Theme.Canvas;

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            const int wmPaint = 0x000F;
            if (m.Msg != wmPaint || !IsHandleCreated || DroppedDown)
            {
                return;
            }

            using var graphics = Graphics.FromHwnd(Handle);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var fill = new SolidBrush(SurfaceColor);
            graphics.FillRectangle(fill, ClientRectangle);

            var text = SelectedItem?.ToString() ?? Text;
            var textBounds = new Rectangle(0, 0, Math.Max(0, Width - DpiScale.Px(this, 18)), Height);
            TextRenderer.DrawText(
                graphics,
                text,
                Font,
                textBounds,
                ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            var chevronSize = DpiScale.Px(this, 8);
            var cx = Width - DpiScale.Px(this, 10);
            var cy = Height / 2;
            using var pen = new Pen(Theme.LoginSlate500, 1.6f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
            graphics.DrawLines(pen, new[]
            {
                new Point(cx - chevronSize / 2, cy - 2),
                new Point(cx, cy + 3),
                new Point(cx + chevronSize / 2, cy - 2)
            });
        }
    }
}
