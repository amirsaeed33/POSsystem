namespace desktop_pos.Models;

public sealed class AuthenticateResult
{
    public string? AccessToken { get; set; }

    public string? EncryptedAccessToken { get; set; }

    public int ExpireInSeconds { get; set; }

    public long UserId { get; set; }

    public int? TenantId { get; set; }

    public string? TenancyName { get; set; }

    public bool AttendanceAutoCheckedIn { get; set; }
}
