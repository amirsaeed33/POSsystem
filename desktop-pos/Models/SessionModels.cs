namespace desktop_pos.Models;

public sealed class LoginInformationsResult
{
    public SessionUserInfo? User { get; set; }

    public SessionTenantInfo? Tenant { get; set; }
}

public sealed class SessionUserInfo
{
    public long Id { get; set; }

    public string? Name { get; set; }

    public string? Surname { get; set; }

    public string? UserName { get; set; }

    public string? EmailAddress { get; set; }

    public int? BranchId { get; set; }

    public string? BranchName { get; set; }

    public int? BranchBusinessType { get; set; }
}

public sealed class SessionTenantInfo
{
    public int Id { get; set; }

    public string? TenancyName { get; set; }

    public string? Name { get; set; }
}
