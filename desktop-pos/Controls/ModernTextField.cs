using desktop_pos.Helpers;

namespace desktop_pos.Controls;

public sealed class ModernTextField : Panel
{
    private readonly TextBox _textBox;
    private readonly Label _toggleLabel;
    private bool _focused;
    private bool _passwordVisible;
    private bool _usePasswordChar;

    public ModernTextField()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Height = 48;
        Padding = new Padding(14, 12, 14, 10);
        BackColor = Theme.White;
        Cursor = Cursors.IBeam;

        _textBox = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Font = Theme.BodyFont,
            ForeColor = Theme.TextPrimary,
            BackColor = Theme.White,
            Dock = DockStyle.Fill
        };
        _textBox.GotFocus += (_, _) => SetFocused(true);
        _textBox.LostFocus += (_, _) => SetFocused(false);
        _textBox.TextChanged += (_, _) => TextChanged?.Invoke(this, EventArgs.Empty);

        _toggleLabel = new Label
        {
            AutoSize = false,
            Width = 72,
            Dock = DockStyle.Right,
            Text = "Show",
            TextAlign = ContentAlignment.MiddleCenter,
            Font = Theme.LabelFont,
            ForeColor = Theme.GreenButton,
            BackColor = Theme.White,
            Cursor = Cursors.Hand,
            Visible = false,
            AutoEllipsis = false,
            UseMnemonic = false
        };
        _toggleLabel.Click += (_, _) => TogglePasswordVisibility();

        Controls.Add(_textBox);
        Controls.Add(_toggleLabel);
        Click += (_, _) => _textBox.Focus();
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
            _toggleLabel.Visible = value;
            Padding = value ? new Padding(14, 12, 6, 10) : new Padding(14, 12, 14, 10);
            PerformLayout();
        }
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string PlaceholderText
    {
        get => _textBox.PlaceholderText;
        set => _textBox.PlaceholderText = value;
    }

    public void FocusInput()
    {
        _textBox.Focus();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        using var fill = new SolidBrush(Theme.White);
        using var pen = new Pen(_focused ? Theme.InputFocus : Theme.InputBorder, _focused ? 1.8f : 1.2f);
        GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, bounds, 10);
        GraphicsHelper.DrawRoundedRectangle(e.Graphics, pen, bounds, 10);
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        Invalidate();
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
        _toggleLabel.Text = _passwordVisible ? "Hide" : "Show";
        _textBox.Focus();
        _textBox.SelectionStart = _textBox.Text.Length;
    }
}
