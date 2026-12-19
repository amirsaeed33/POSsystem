namespace desktop_pos.Models;

public sealed class AbpResponse<T>
{
    public T? Result { get; set; }

    public bool Success { get; set; }

    public AbpErrorInfo? Error { get; set; }

    public bool UnAuthorizedRequest { get; set; }
}
