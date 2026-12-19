namespace desktop_pos.Models;

public sealed class ProductDto
{
    public int Id { get; set; }

    public string? Name { get; set; }

    public string? Description { get; set; }

    public string? Location { get; set; }

    public string? Barcode { get; set; }

    public decimal Price { get; set; }

    public decimal WholesalePrice { get; set; }

    public decimal CostPrice { get; set; }

    public decimal StockQuantity { get; set; }

    public decimal AlertQuantityLimit { get; set; }

    public int CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public int? BrandId { get; set; }

    public string? BrandName { get; set; }

    public int UnitId { get; set; }

    public string? UnitName { get; set; }

    public int BranchId { get; set; }

    public string? ImagePath { get; set; }

    public string? ImageBase64 { get; set; }

    public string? Specifications { get; set; }

    public List<int>? BranchIds { get; set; }

    public string? CardTag { get; set; }

    public bool IsVisibleOnline { get; set; } = true;

    public bool IsLockedGrocery =>
        (!string.IsNullOrWhiteSpace(Barcode) && Barcode.StartsWith("GROCERY-", StringComparison.OrdinalIgnoreCase))
        || string.Equals(Name?.Trim(), "Grocery", StringComparison.OrdinalIgnoreCase);

    public bool IsGroceryInventory =>
        IsLockedGrocery
        || string.Equals(CategoryName?.Trim(), "Permanent Grocery", StringComparison.OrdinalIgnoreCase);
}

public sealed class CreateProductRequest
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Location { get; set; }

    public string? Barcode { get; set; }

    public decimal Price { get; set; }

    public decimal WholesalePrice { get; set; }

    public decimal CostPrice { get; set; }

    public decimal AlertQuantityLimit { get; set; } = 10;

    public decimal StockQuantity { get; set; }

    public int CategoryId { get; set; }

    public int? BrandId { get; set; }

    public int UnitId { get; set; }

    public int BranchId { get; set; }

    public string? ImageBase64 { get; set; }

    public bool IsVisibleOnline { get; set; } = true;
}

public sealed class UpdateProductRequest
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Location { get; set; }

    public string? Barcode { get; set; }

    public decimal Price { get; set; }

    public decimal WholesalePrice { get; set; }

    public decimal CostPrice { get; set; }

    public decimal AlertQuantityLimit { get; set; }

    public int CategoryId { get; set; }

    public int? BrandId { get; set; }

    public int UnitId { get; set; }

    public int BranchId { get; set; }

    public string? ImagePath { get; set; }

    public string? ImageBase64 { get; set; }

    public string? Specifications { get; set; }

    public List<int>? BranchIds { get; set; }

    public string? CardTag { get; set; }

    public bool IsVisibleOnline { get; set; } = true;
}

public sealed class BrandLookupDto
{
    public int Id { get; set; }

    public string? Name { get; set; }

    public override string ToString()
    {
        return string.IsNullOrWhiteSpace(Name) ? $"Brand #{Id}" : Name;
    }
}

public sealed class UnitLookupDto
{
    public int Id { get; set; }

    public string? Name { get; set; }

    public override string ToString()
    {
        return string.IsNullOrWhiteSpace(Name) ? $"Unit #{Id}" : Name;
    }
}

public sealed class LookupItem
{
    public int? Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public override string ToString() => Name;
}
