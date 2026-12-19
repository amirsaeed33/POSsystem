namespace desktop_pos.Models;

public sealed class AbpPagedResult<T>
{
    public List<T> Items { get; set; } = new();

    public int TotalCount { get; set; }
}
