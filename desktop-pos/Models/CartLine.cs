namespace desktop_pos.Models;

public sealed class CartLine
{
    public int ProductId { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public decimal RetailPrice { get; set; }

    public decimal WholesalePrice { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal StockQuantity { get; set; }
}
