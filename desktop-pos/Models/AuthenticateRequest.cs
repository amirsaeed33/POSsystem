namespace desktop_pos.Models;

public sealed class AuthenticateRequest
{
    public string UserNameOrEmailAddress { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public bool RememberClient { get; set; }

    public string? TenancyName { get; set; }
}
