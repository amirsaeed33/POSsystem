using desktop_pos.Helpers;

namespace desktop_pos.Controls;

public sealed class CartLineControl : Panel
{
    private readonly Label _nameLabel;
    private readonly Label _metaLabel;
    private readonly Label _qtyLabel;
    private readonly Label _minusButton;
    private readonly Label _plusButton;

    public CartLineControl(int productId, string name, decimal quantity, decimal unitPrice)
    {
        ProductId = productId;
        Height = S(64);
        BackColor = Theme.LoginSlate100;
        Margin = new Padding(0, 0, 0, S(8));
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

        _nameLabel = new Label
        {
            Text = name,
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold),
            ForeColor = Theme.LoginSlate900,
            AutoSize = false,
            AutoEllipsis = true,
            UseMnemonic = false,
            BackColor = Color.Transparent
        };

        _metaLabel = new Label
        {
            Text = $"{unitPrice:0.00} × {quantity:0.##} = {(unitPrice * quantity):0.00}",
            Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
            ForeColor = Theme.LoginEmerald700,
            AutoSize = false,
            UseMnemonic = false,
            BackColor = Color.Transparent
        };

        _qtyLabel = new Label
        {
            Text = quantity.ToString("0.##"),
            Font = Theme.LabelFont,
            ForeColor = Theme.LoginSlate900,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false,
            BackColor = Color.Transparent
        };

        _minusButton = CreateQtyButton("−", false);
        _plusButton = CreateQtyButton("+", true);
        _minusButton.Click += (_, _) => DecreaseClicked?.Invoke(this, ProductId);
        _plusButton.Click += (_, _) => IncreaseClicked?.Invoke(this, ProductId);

        Controls.Add(_nameLabel);
        Controls.Add(_metaLabel);
        Controls.Add(_minusButton);
        Controls.Add(_qtyLabel);
        Controls.Add(_plusButton);
        Resize += (_, _) => LayoutLine();
        LayoutLine();
    }

    public int ProductId { get; }

    public event EventHandler<int>? IncreaseClicked;

    public event EventHandler<int>? DecreaseClicked;

    public void UpdateValues(decimal quantity, decimal unitPrice)
    {
        _qtyLabel.Text = quantity.ToString("0.##");
        _metaLabel.Text = $"{unitPrice:0.00} × {quantity:0.##} = {(unitPrice * quantity):0.00}";
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var fill = new SolidBrush(Theme.LoginSlate100);
        using var pen = new Pen(Theme.LoginSlate200);
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, bounds, S(12));
        GraphicsHelper.DrawRoundedRectangle(e.Graphics, pen, bounds, S(12));
    }

    private void LayoutLine()
    {
        Height = S(64);
        var width = Math.Max(S(220), ClientSize.Width);
        var button = S(28);
        var top = S(18);
        _plusButton.SetBounds(width - S(38), top, button, button);
        _qtyLabel.SetBounds(width - S(66), top, S(26), button);
        _minusButton.SetBounds(width - S(96), top, button, button);
        var textWidth = Math.Max(S(80), width - S(112));
        _nameLabel.SetBounds(S(12), S(10), textWidth, S(22));
        _metaLabel.SetBounds(S(12), S(32), textWidth, S(20));
    }

    private int S(int value)
    {
        return DpiScale.Px(this, value);
    }

    private static Label CreateQtyButton(string text, bool primary)
    {
        return new Label
        {
            Text = text,
            BackColor = primary ? Theme.LoginEmerald700 : Theme.White,
            ForeColor = primary ? Theme.White : Theme.LoginSlate600,
            Font = new Font("Segoe UI Semibold", 12f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false,
            UseMnemonic = false
        };
    }
}
