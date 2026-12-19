using desktop_pos.Helpers;
using desktop_pos.Models;

namespace desktop_pos.Controls;

public sealed class ProductCard : Panel
{
    private readonly PictureBox _imageBox;
    private readonly Label _nameLabel;
    private readonly Label _priceLabel;
    private readonly Label _stockLabel;
    private readonly PosProductDto _product;

    public ProductCard(PosProductDto product, decimal displayPrice)
    {
        _product = product;
        Width = 196;
        Height = 256;
        Margin = new Padding(8);
        BackColor = Theme.White;
        Cursor = Cursors.Hand;
        Padding = new Padding(10);

        _imageBox = new PictureBox
        {
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Theme.GreenSoft
        };
        _imageBox.SetBounds(10, 10, 176, 108);

        _nameLabel = new Label
        {
            Text = product.Name ?? "Product",
            Font = Theme.LabelFont,
            ForeColor = Theme.TextPrimary,
            AutoSize = false,
            AutoEllipsis = false,
            UseMnemonic = false
        };
        _nameLabel.SetBounds(10, 124, 176, 64);

        _priceLabel = new Label
        {
            Text = displayPrice.ToString("0.00"),
            Font = Theme.LabelFont,
            ForeColor = Theme.GreenButton,
            AutoSize = false,
            UseMnemonic = false
        };
        _priceLabel.SetBounds(10, 192, 176, 24);

        _stockLabel = new Label
        {
            Text = $"Stock {product.StockQuantity:0.##}",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = product.StockQuantity <= 0 ? Theme.Danger : Theme.TextMuted,
            AutoSize = false,
            UseMnemonic = false
        };
        _stockLabel.SetBounds(10, 218, 176, 24);

        Controls.Add(_imageBox);
        Controls.Add(_nameLabel);
        Controls.Add(_priceLabel);
        Controls.Add(_stockLabel);

        Click += (_, _) => Selected?.Invoke(this, _product);
        foreach (Control child in Controls)
        {
            child.Click += (_, _) => Selected?.Invoke(this, _product);
            child.Cursor = Cursors.Hand;
        }

        Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.CardBorder);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        };
    }

    public event EventHandler<PosProductDto>? Selected;

    public PosProductDto Product => _product;

    public void SetImage(Image? image)
    {
        _imageBox.Image?.Dispose();
        _imageBox.Image = image;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _imageBox.Image?.Dispose();
        }

        base.Dispose(disposing);
    }
}
