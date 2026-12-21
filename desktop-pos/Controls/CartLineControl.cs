using desktop_pos.Helpers;

namespace desktop_pos.Controls;

public sealed class CartLineControl : Panel
{
    private readonly Label _nameLabel;
    private readonly Label _metaLabel;
    private readonly TextBox _qtyBox;
    private readonly Label _minusButton;
    private readonly Label _plusButton;
    private readonly bool _allowDecimalQty;
    private decimal _quantity;
    private decimal _unitPrice;
    private bool _committingQty;

    public CartLineControl(int productId, string name, decimal quantity, decimal unitPrice, bool allowDecimalQty)
    {
        ProductId = productId;
        _allowDecimalQty = allowDecimalQty;
        _quantity = quantity;
        _unitPrice = unitPrice;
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
            Text = FormatMeta(unitPrice, quantity),
            Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
            ForeColor = Theme.LoginEmerald700,
            AutoSize = false,
            UseMnemonic = false,
            BackColor = Color.Transparent
        };

        _qtyBox = new TextBox
        {
            Text = FormatQty(quantity),
            Font = Theme.LabelFont,
            ForeColor = Theme.LoginSlate900,
            TextAlign = HorizontalAlignment.Center,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Theme.White
        };
        _qtyBox.KeyPress += QtyBox_KeyPress;
        _qtyBox.Leave += (_, _) => CommitTypedQuantity();
        _qtyBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                CommitTypedQuantity();
            }
        };

        _minusButton = CreateQtyButton("−", false);
        _plusButton = CreateQtyButton("+", true);
        _minusButton.Click += (_, _) => DecreaseClicked?.Invoke(this, ProductId);
        _plusButton.Click += (_, _) => IncreaseClicked?.Invoke(this, ProductId);

        Controls.Add(_nameLabel);
        Controls.Add(_metaLabel);
        Controls.Add(_minusButton);
        Controls.Add(_qtyBox);
        Controls.Add(_plusButton);
        Resize += (_, _) => LayoutLine();
        LayoutLine();
    }

    public int ProductId { get; }

    public event EventHandler<int>? IncreaseClicked;

    public event EventHandler<int>? DecreaseClicked;

    public event EventHandler<decimal>? QuantityCommitted;

    public void UpdateValues(decimal quantity, decimal unitPrice)
    {
        _quantity = quantity;
        _unitPrice = unitPrice;
        _qtyBox.Text = FormatQty(quantity);
        _metaLabel.Text = FormatMeta(unitPrice, quantity);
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
        var qtyWidth = S(46);
        _plusButton.SetBounds(width - S(38), top, button, button);
        _qtyBox.SetBounds(width - S(38) - qtyWidth - S(4), top, qtyWidth, button);
        _minusButton.SetBounds(width - S(38) - qtyWidth - button - S(8), top, button, button);
        var textWidth = Math.Max(S(80), width - S(38) - qtyWidth - button - S(20));
        _nameLabel.SetBounds(S(12), S(10), textWidth, S(22));
        _metaLabel.SetBounds(S(12), S(32), textWidth, S(20));
    }

    private void QtyBox_KeyPress(object? sender, KeyPressEventArgs e)
    {
        if (char.IsControl(e.KeyChar) || char.IsDigit(e.KeyChar))
        {
            return;
        }

        var decimalSeparator = System.Globalization.CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
        var typed = e.KeyChar.ToString();
        if (_allowDecimalQty && (typed == decimalSeparator || e.KeyChar == '.' || e.KeyChar == ','))
        {
            if (_qtyBox.Text.Contains(decimalSeparator) || _qtyBox.Text.Contains('.') || _qtyBox.Text.Contains(','))
            {
                e.Handled = true;
            }

            return;
        }

        e.Handled = true;
    }

    private void CommitTypedQuantity()
    {
        if (_committingQty)
        {
            return;
        }

        _committingQty = true;
        try
        {
            var raw = (_qtyBox.Text ?? string.Empty).Trim().Replace(',', '.');
            if (!decimal.TryParse(raw, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
            {
                _qtyBox.Text = FormatQty(_quantity);
                return;
            }

            var next = SaleQuantityRules.Round(parsed, _allowDecimalQty);
            if (next == _quantity)
            {
                _qtyBox.Text = FormatQty(_quantity);
                return;
            }

            QuantityCommitted?.Invoke(this, next);
        }
        finally
        {
            _committingQty = false;
        }
    }

    private int S(int value)
    {
        return DpiScale.Px(this, value);
    }

    private static string FormatQty(decimal quantity)
    {
        return quantity.ToString("0.##");
    }

    private static string FormatMeta(decimal unitPrice, decimal quantity)
    {
        return $"{unitPrice:0.00} × {quantity:0.##} = {(unitPrice * quantity):0.00}";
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
