namespace desktop_pos.Models;

public sealed class PosCustomerDto
{
    public int Id { get; set; }

    public string? Name { get; set; }

    public int CustomerType { get; set; }

    public string? Phone { get; set; }

    public override string ToString()
    {
        return string.IsNullOrWhiteSpace(Name) ? $"Customer #{Id}" : Name;
    }
}
