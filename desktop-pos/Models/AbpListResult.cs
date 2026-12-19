namespace desktop_pos.Models;

public sealed class AbpListResult<T>
{
    public List<T> Items { get; set; } = new();
}
