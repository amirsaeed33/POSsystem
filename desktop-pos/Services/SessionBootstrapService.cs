using desktop_pos.Models;

namespace desktop_pos.Services;

public sealed class SessionBootstrapService
{
    private readonly AbpApiClient _apiClient;

    public SessionBootstrapService(AbpApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<LoginInformationsResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        var session = await _apiClient
            .GetAsync<LoginInformationsResult>("api/services/app/Session/GetCurrentLoginInformations", cancellationToken)
            .ConfigureAwait(false);

        var user = session.User;
        var displayName = BuildDisplayName(user);
        SessionContext.SetProfile(
            displayName,
            user?.UserName,
            user?.BranchId,
            user?.BranchName,
            user?.BranchBusinessType);

        if (session.Tenant?.Id > 0)
        {
            SessionContext.SetAuthenticated(
                SessionContext.AccessToken!,
                session.Tenant.Id,
                SessionContext.UserId,
                session.Tenant.TenancyName ?? SessionContext.TenancyName,
                SessionContext.ExpireInSeconds);
        }

        return session;
    }

    public Task<List<BranchLookupDto>> GetBranchesAsync(CancellationToken cancellationToken = default)
    {
        return _apiClient.GetListAsync<BranchLookupDto>("api/services/app/Branch/GetLookup", cancellationToken);
    }

    public void ApplyBranch(BranchLookupDto branch)
    {
        SessionContext.SetBranch(
            branch.Id,
            branch.Name,
            branch.TenantId,
            branch.BusinessType,
            branch.TaxPercent,
            branch.DiscountPercent,
            branch.DiscountAmount);
    }

    public async Task ApplyAssignedBranchAsync(CancellationToken cancellationToken = default)
    {
        if (!SessionContext.BranchId.HasValue)
        {
            return;
        }

        var branches = await GetBranchesAsync(cancellationToken).ConfigureAwait(false);
        var match = branches.FirstOrDefault(x => x.Id == SessionContext.BranchId.Value);
        if (match != null)
        {
            ApplyBranch(match);
            return;
        }

        SessionContext.SetBranch(
            SessionContext.BranchId.Value,
            SessionContext.BranchName,
            SessionContext.TenantId,
            SessionContext.BranchBusinessType,
            0,
            0,
            0);
    }

    private static string BuildDisplayName(SessionUserInfo? user)
    {
        if (user == null)
        {
            return "Signed in";
        }

        var fullName = $"{user.Name} {user.Surname}".Trim();
        if (!string.IsNullOrWhiteSpace(fullName))
        {
            return fullName;
        }

        return string.IsNullOrWhiteSpace(user.UserName) ? "Signed in" : user.UserName;
    }
}
