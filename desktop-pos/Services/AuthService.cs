using desktop_pos.Models;

namespace desktop_pos.Services;

public sealed class AuthService
{
    private readonly AbpApiClient _apiClient;

    public AuthService(AbpApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<AuthenticateResult> LoginAsync(
        string userNameOrEmail,
        string password,
        bool rememberClient = false,
        CancellationToken cancellationToken = default)
    {
        var result = await _apiClient.PostAsync<AuthenticateResult>(
            "api/TokenAuth/Authenticate",
            new AuthenticateRequest
            {
                UserNameOrEmailAddress = userNameOrEmail.Trim(),
                Password = password,
                RememberClient = rememberClient
            },
            cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(result.AccessToken))
        {
            throw new ApiException("Login succeeded but no access token was returned.");
        }

        SessionContext.SetAuthenticated(
            result.AccessToken,
            result.TenantId,
            result.UserId,
            result.TenancyName,
            result.ExpireInSeconds);

        return result;
    }
}
