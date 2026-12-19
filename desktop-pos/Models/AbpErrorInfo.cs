namespace desktop_pos.Models;

public sealed class AbpErrorInfo
{
    public int Code { get; set; }

    public string? Message { get; set; }

    public string? Details { get; set; }
}
