namespace desktop_pos.Models;

public sealed class CategoryLookupDto
{
    public int Id { get; set; }

    public string? Name { get; set; }

    public override string ToString()
    {
        return string.IsNullOrWhiteSpace(Name) ? $"Category #{Id}" : Name;
    }
}
