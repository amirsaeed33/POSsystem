namespace desktop_pos.Services;

public static class SessionContext
{
    public static string? AccessToken { get; private set; }

    public static int? TenantId { get; private set; }

    public static long UserId { get; private set; }

    public static string? TenancyName { get; private set; }

    public static int ExpireInSeconds { get; private set; }

    public static string? DisplayName { get; private set; }

    public static string? UserName { get; private set; }

    public static int? BranchId { get; private set; }

    public static string? BranchName { get; private set; }

    public static int? BranchBusinessType { get; private set; }

    public static decimal TaxPercent { get; private set; }

    public static decimal DiscountPercent { get; private set; }

    public static decimal DiscountAmount { get; private set; }

    public static bool IsAuthenticated => !string.IsNullOrWhiteSpace(AccessToken);

    public static bool IsRestaurant => BranchBusinessType == 2;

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

    public static void SetProfile(string? displayName, string? userName, int? branchId, string? branchName, int? branchBusinessType)
    {
        DisplayName = displayName;
        UserName = userName;
        BranchId = branchId;
        BranchName = branchName;
        BranchBusinessType = branchBusinessType;
    }

    public static void SetBranch(
        int branchId,
        string? branchName,
        int? tenantId,
        int? businessType,
        decimal taxPercent,
        decimal discountPercent,
        decimal discountAmount)
    {
        BranchId = branchId;
        BranchName = branchName;
        BranchBusinessType = businessType;
        TaxPercent = Math.Max(0, taxPercent);
        DiscountPercent = Math.Max(0, discountPercent);
        DiscountAmount = Math.Max(0, discountAmount);
        if (tenantId.HasValue)
        {
            TenantId = tenantId;
        }
    }

    public static void Clear()
    {
        AccessToken = null;
        TenantId = null;
        UserId = 0;
        TenancyName = null;
        ExpireInSeconds = 0;
        DisplayName = null;
        UserName = null;
        BranchId = null;
        BranchName = null;
        BranchBusinessType = null;
        TaxPercent = 0;
        DiscountPercent = 0;
        DiscountAmount = 0;
        PermissionService.Clear();
    }
}
