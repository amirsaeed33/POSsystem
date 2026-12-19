namespace desktop_pos.Services;

public static class SessionContext
{
    public static string? AccessToken { get; private set; }

    public static int? TenantId { get; private set; }

    public static long UserId { get; private set; }

    public static string? TenancyName { get; private set; }

    public static int ExpireInSeconds { get; private set; }

    public static bool IsAuthenticated => !string.IsNullOrWhiteSpace(AccessToken);

    public static void SetAuthenticated(
        string accessToken,
        int? tenantId,
        long userId,
        string? tenancyName,
        int expireInSeconds)
    {
        AccessToken = accessToken;
        TenantId = tenantId;
        UserId = userId;
        TenancyName = tenancyName;
        ExpireInSeconds = expireInSeconds;
    }

    public static void Clear()
    {
        AccessToken = null;
        TenantId = null;
        UserId = 0;
        TenancyName = null;
        ExpireInSeconds = 0;
    }
}
