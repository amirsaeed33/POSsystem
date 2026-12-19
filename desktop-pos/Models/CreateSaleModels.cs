namespace desktop_pos.Models;

public sealed class CreateSaleRequest
{
    public int? BranchId { get; set; }

    public int CustomerId { get; set; }

    public DateTime SaleDate { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal DiscountPercent { get; set; }

    public decimal TaxPercent { get; set; }

    public int PaymentType { get; set; }

    public decimal CashAmount { get; set; }

    public decimal CardAmount { get; set; }

    public decimal CreditAmount { get; set; }

    public List<CreateSaleLineRequest> Lines { get; set; } = new();
}

public sealed class CreateSaleLineRequest
{
    public int ProductId { get; set; }

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }
}

public sealed class CreatedSaleResult
{
    public int Id { get; set; }

    public string? InvoiceNo { get; set; }

    public string? CustomerName { get; set; }

    public decimal SubTotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxPercent { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal TotalAmount { get; set; }

    public int PaymentType { get; set; }

    public decimal CashAmount { get; set; }

    public decimal CardAmount { get; set; }

    public decimal CreditAmount { get; set; }
}
