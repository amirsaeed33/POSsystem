using desktop_pos.Helpers;

namespace desktop_pos.Controls;

public sealed class ModernTextField : Panel
{
    private readonly TextBox _textBox;
    private readonly Panel _togglePanel;
    private bool _focused;
    private bool _passwordVisible;
    private bool _usePasswordChar;
    private FieldIcon _leadingIcon;

    public ModernTextField()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.White;
        Cursor = Cursors.IBeam;
        Height = 46;

        _textBox = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Font = Theme.BodyFont,
            ForeColor = Theme.LoginSlate900,
            BackColor = Theme.White
        };
        _textBox.GotFocus += (_, _) => SetFocused(true);
        _textBox.LostFocus += (_, _) => SetFocused(false);
        _textBox.TextChanged += (_, _) => TextChanged?.Invoke(this, EventArgs.Empty);

        _togglePanel = new Panel
        {
            Width = 74,
            Height = 36,
            BackColor = Theme.White,
            Cursor = Cursors.Hand,
            Visible = false
        };
        _togglePanel.Paint += TogglePanel_Paint;
        _togglePanel.Click += (_, _) => TogglePasswordVisibility();

        Controls.Add(_textBox);
        Controls.Add(_togglePanel);
        Click += (_, _) => _textBox.Focus();
        LayoutInner();
    }

    public new event EventHandler? TextChanged;

    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => _textBox.Text;
        set => _textBox.Text = value ?? string.Empty;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool UsePasswordChar
    {
        get => _usePasswordChar;
        set
        {
            _usePasswordChar = value;
            _textBox.UseSystemPasswordChar = value && !_passwordVisible;
            _togglePanel.Visible = value;
            LayoutInner();
        }
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string PlaceholderText
    {
        get => _textBox.PlaceholderText;
        set => _textBox.PlaceholderText = value;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public FieldIcon LeadingIcon
    {
        get => _leadingIcon;
        set
        {
            _leadingIcon = value;
            LayoutInner();
            Invalidate();
        }
    }

    public void FocusInput()
    {
        _textBox.Focus();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _textBox.Enabled = Enabled;
        _togglePanel.Enabled = Enabled;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        using var fill = new SolidBrush(Theme.White);
        using var pen = new Pen(_focused ? Theme.LoginEmerald700 : Theme.LoginSlate200, _focused ? 1.8f : 1.2f);
        GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, bounds, 10);
        GraphicsHelper.DrawRoundedRectangle(e.Graphics, pen, bounds, 10);

        if (_leadingIcon == FieldIcon.None)
        {
            return;
        }

        var iconBounds = new Rectangle(S(14), (Height - S(18)) / 2, S(18), S(18));
        var iconColor = _focused ? Theme.LoginEmerald700 : Theme.LoginSlate400;
        if (_leadingIcon == FieldIcon.User)
        {
            GraphicsHelper.DrawUserIcon(e.Graphics, iconBounds, iconColor);
            return;
        }

        GraphicsHelper.DrawLockIcon(e.Graphics, iconBounds, iconColor);
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        LayoutInner();
        Invalidate();
    }

    private void LayoutInner()
    {
        if (_textBox == null || _togglePanel == null)
        {
            return;
        }

        var left = _leadingIcon == FieldIcon.None ? S(14) : S(40);
        _togglePanel.Width = S(78);
        var right = _togglePanel.Visible ? _togglePanel.Width + S(8) : S(14);
        _togglePanel.SetBounds(Math.Max(0, Width - _togglePanel.Width - S(6)), S(4), _togglePanel.Width, Math.Max(S(20), Height - S(8)));
        _textBox.SetBounds(left, Math.Max(S(8), (Height - _textBox.PreferredHeight) / 2), Math.Max(S(40), Width - left - right), _textBox.PreferredHeight);
        _togglePanel.Invalidate();
    }

    private void SetFocused(bool focused)
    {
        _focused = focused;
        Invalidate();
    }

    private void TogglePasswordVisibility()
    {
        _passwordVisible = !_passwordVisible;
        _textBox.UseSystemPasswordChar = _usePasswordChar && !_passwordVisible;
        _togglePanel.Invalidate();
        _textBox.Focus();
        _textBox.SelectionStart = _textBox.Text.Length;
    }

    private void TogglePanel_Paint(object? sender, PaintEventArgs e)
    {
        if (_togglePanel == null)
        {
            return;
        }

        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.Clear(Theme.White);
        var color = Theme.LoginEmerald700;
        GraphicsHelper.DrawEyeIcon(e.Graphics, new Rectangle(S(4), (_togglePanel.Height - S(16)) / 2, S(16), S(16)), color, _passwordVisible);
        using var font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        TextRenderer.DrawText(
            e.Graphics,
            _passwordVisible ? "Hide" : "Show",
            font,
            new Rectangle(S(24), 0, S(50), _togglePanel.Height),
            color,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private int S(int value)
    {
        return DpiScale.Px(this, value);
    }

    public enum FieldIcon
    {
        None,
        User,
        Lock
    }
}
