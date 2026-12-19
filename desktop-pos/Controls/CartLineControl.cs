using desktop_pos.Helpers;

namespace desktop_pos.Controls;

public sealed class CartLineControl : Panel
{
    private readonly Label _nameLabel;
    private readonly Label _metaLabel;
    private readonly Label _qtyLabel;
    private readonly Label _minusButton;
    private readonly Label _plusButton;
    private readonly Button _removeButton;

    public CartLineControl(int productId, string name, decimal quantity, decimal unitPrice)
    {
        ProductId = productId;
        Height = 104;
        BackColor = Theme.White;
        Margin = new Padding(0, 0, 0, 8);
        Padding = new Padding(10);

        _nameLabel = new Label
        {
            Text = name,
            Font = Theme.LabelFont,
            ForeColor = Theme.TextPrimary,
            AutoSize = false,
            AutoEllipsis = false,
            UseMnemonic = false
        };

        _metaLabel = new Label
        {
            Text = $"{unitPrice:0.00} x {quantity:0.##} = {(unitPrice * quantity):0.00}",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Theme.TextMuted,
            AutoSize = false,
            UseMnemonic = false
        };

        _qtyLabel = new Label
        {
            Text = quantity.ToString("0.##"),
            Font = Theme.LabelFont,
            ForeColor = Theme.TextPrimary,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false
        };

        _minusButton = CreateQtyButton("-");
        _plusButton = CreateQtyButton("+");
        _removeButton = new Button
        {
            Text = "Remove",
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.DangerSoft,
            ForeColor = Theme.Danger,
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            TextAlign = ContentAlignment.MiddleCenter,
            Padding = new Padding(0)
        };
        _removeButton.FlatAppearance.BorderSize = 0;

        _minusButton.Click += (_, _) => DecreaseClicked?.Invoke(this, ProductId);
        _plusButton.Click += (_, _) => IncreaseClicked?.Invoke(this, ProductId);
        _removeButton.Click += (_, _) => RemoveClicked?.Invoke(this, ProductId);

        Controls.Add(_nameLabel);
        Controls.Add(_metaLabel);
        Controls.Add(_minusButton);
        Controls.Add(_qtyLabel);
        Controls.Add(_plusButton);
        Controls.Add(_removeButton);
        Resize += (_, _) => LayoutLine();
        LayoutLine();
    }

    public int ProductId { get; }

    public event EventHandler<int>? IncreaseClicked;

    public event EventHandler<int>? DecreaseClicked;

    public event EventHandler<int>? RemoveClicked;

    public void UpdateValues(decimal quantity, decimal unitPrice)
    {
        _qtyLabel.Text = quantity.ToString("0.##");
        _metaLabel.Text = $"{unitPrice:0.00} x {quantity:0.##} = {(unitPrice * quantity):0.00}";
    }

    private void LayoutLine()
    {
        var width = Math.Max(240, ClientSize.Width);
        var nameHeight = MeasureWrapped(_nameLabel, width - 20);
        _nameLabel.SetBounds(10, 8, width - 20, nameHeight);
        _metaLabel.SetBounds(10, 10 + nameHeight, width - 20, 20);
        var buttonTop = 34 + nameHeight;
        Height = Math.Max(112, buttonTop + 38);
        _minusButton.SetBounds(10, buttonTop, 36, 28);
        _qtyLabel.SetBounds(48, buttonTop, 36, 28);
        _plusButton.SetBounds(86, buttonTop, 36, 28);
        _removeButton.SetBounds(Math.Max(130, width - 108), buttonTop, 96, 28);
    }

    private static int MeasureWrapped(Label label, int width)
    {
        var size = TextRenderer.MeasureText(
            label.Text,
            label.Font,
            new Size(Math.Max(40, width), int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding);
        return Math.Max(label.Font.Height + 4, size.Height + 4);
    }

    private static Label CreateQtyButton(string text)
    {
        return new Label
        {
            Text = text,
            BackColor = Theme.GreenSoft,
            ForeColor = Theme.GreenDeep,
            Font = new Font("Segoe UI Semibold", 14f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false,
            UseMnemonic = false
        };
    }
}
