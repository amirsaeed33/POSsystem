namespace desktop_pos.Models;

public sealed class PosProductDto
{
    public int Id { get; set; }

    public string? Name { get; set; }

    public string? Barcode { get; set; }

    public decimal Price { get; set; }

    public decimal WholesalePrice { get; set; }

    public decimal StockQuantity { get; set; }

    public int CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public string? UnitName { get; set; }

    public string? ImagePath { get; set; }

    public bool IsDeal { get; set; }
}
