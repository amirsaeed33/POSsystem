namespace desktop_pos.Models;

public sealed class BranchLookupDto
{
    public int Id { get; set; }

    public string? Name { get; set; }

    public string? Code { get; set; }

    public int? TenantId { get; set; }

    public string? TenancyName { get; set; }

    public bool IsActive { get; set; }

    public decimal TaxPercent { get; set; }

    public decimal DiscountPercent { get; set; }

    public decimal DiscountAmount { get; set; }

    public int BusinessType { get; set; }

    public override string ToString()
    {
        var name = string.IsNullOrWhiteSpace(Name) ? $"Branch #{Id}" : Name;
        return string.IsNullOrWhiteSpace(TenancyName) ? name : $"{name} ({TenancyName})";
    }
}
