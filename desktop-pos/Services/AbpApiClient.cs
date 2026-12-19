using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using desktop_pos.Helpers;
using desktop_pos.Models;

namespace desktop_pos.Services;

public sealed class AbpApiClient : IDisposable
{
    private readonly HttpClient _httpClient;

    public AbpApiClient()
    {
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public Task<T> PostAsync<T>(string relativeUrl, object body, CancellationToken cancellationToken = default)
    {
        return SendAsync<T>(HttpMethod.Post, relativeUrl, body, authenticate: false, cancellationToken);
    }

    public Task<T> PostAuthenticatedAsync<T>(string relativeUrl, object body, CancellationToken cancellationToken = default)
    {
        return SendAsync<T>(HttpMethod.Post, relativeUrl, body, authenticate: true, cancellationToken);
    }

    public Task<T> GetAsync<T>(string relativeUrl, CancellationToken cancellationToken = default)
    {
        return SendAsync<T>(HttpMethod.Get, relativeUrl, null, authenticate: true, cancellationToken);
    }

    public Task<T> PutAuthenticatedAsync<T>(string relativeUrl, object body, CancellationToken cancellationToken = default)
    {
        return SendAsync<T>(HttpMethod.Put, relativeUrl, body, authenticate: true, cancellationToken);
    }

    public Task DeleteAuthenticatedAsync(string relativeUrl, CancellationToken cancellationToken = default)
    {
        return SendAsync<object>(HttpMethod.Delete, relativeUrl, null, authenticate: true, cancellationToken, allowNullResult: true);
    }

    public async Task<List<T>> GetListAsync<T>(string relativeUrl, CancellationToken cancellationToken = default)
    {
        var result = await GetAsync<AbpListResult<T>>(relativeUrl, cancellationToken).ConfigureAwait(false);
        return result.Items ?? new List<T>();
    }

    public async Task<AbpPagedResult<T>> GetPagedAsync<T>(string relativeUrl, CancellationToken cancellationToken = default)
    {
        var result = await GetAsync<AbpPagedResult<T>>(relativeUrl, cancellationToken).ConfigureAwait(false);
        result.Items ??= new List<T>();
        return result;
    }

    public async Task<string> GetAuthenticatedPayloadAsync(string relativeUrl, CancellationToken cancellationToken = default)
    {
        var payload = await SendPayloadAsync(HttpMethod.Get, relativeUrl, null, authenticate: true, cancellationToken).ConfigureAwait(false);
        using (payload.Response)
        {
            if (!payload.Response.IsSuccessStatusCode)
            {
                throw new ApiException($"Request failed ({(int)payload.Response.StatusCode}).");
            }

            return payload.Body;
        }
    }

    public async Task<byte[]?> GetBytesAsync(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            ApplyAuthHeaders(request);
            using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }

    private async Task<T> SendAsync<T>(
        HttpMethod method,
        string relativeUrl,
        object? body,
        bool authenticate,
        CancellationToken cancellationToken,
        bool allowNullResult = false)
    {
        var payload = await SendPayloadAsync(method, relativeUrl, body, authenticate, cancellationToken).ConfigureAwait(false);
        return ReadResult<T>(payload.Response, payload.Body, allowNullResult);
    }

    private async Task<(HttpResponseMessage Response, string Body)> SendPayloadAsync(
        HttpMethod method,
        string relativeUrl,
        object? body,
        bool authenticate,
        CancellationToken cancellationToken)
    {
        HttpRequestException? lastNetworkError = null;

        foreach (var baseUrl in OrderedBaseUrls())
        {
            using var request = new HttpRequestMessage(method, CombineUrl(baseUrl, relativeUrl));
            if (authenticate)
            {
                ApplyAuthHeaders(request);
            }

            if (body != null)
            {
                var json = JsonSerializer.Serialize(body, JsonDefaults.Options);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new ApiException("The request timed out. Check that the API is running.", ex);
            }
            catch (HttpRequestException ex)
            {
                lastNetworkError = ex;
                continue;
            }

            AppConfig.RememberActiveApiBaseUrl(baseUrl);
            var payload = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return (response, payload);
        }

        if (lastNetworkError != null)
        {
            throw new ApiException(BuildNetworkError(lastNetworkError), lastNetworkError);
        }

        throw new ApiException(BuildNetworkError(null));
    }

    private static IEnumerable<string> OrderedBaseUrls()
    {
        if (!string.IsNullOrWhiteSpace(AppConfig.ActiveApiBaseUrl))
        {
            yield return AppConfig.ActiveApiBaseUrl;
        }

        foreach (var url in AppConfig.ApiBaseUrls)
        {
            if (!string.Equals(url, AppConfig.ActiveApiBaseUrl, StringComparison.OrdinalIgnoreCase))
            {
                yield return url;
            }
        }
    }

    private static void ApplyAuthHeaders(HttpRequestMessage request)
    {
        if (!string.IsNullOrWhiteSpace(SessionContext.AccessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", SessionContext.AccessToken);
        }

        if (SessionContext.TenantId.HasValue)
        {
            request.Headers.TryAddWithoutValidation("Abp.TenantId", SessionContext.TenantId.Value.ToString());
        }

        if (SessionContext.BranchId.HasValue)
        {
            request.Headers.TryAddWithoutValidation("SmartPos.BranchId", SessionContext.BranchId.Value.ToString());
        }
    }

    private static T ReadResult<T>(HttpResponseMessage response, string payload, bool allowNullResult)
    {
        using (response)
        {
            AbpResponse<T>? envelope = null;
            if (!string.IsNullOrWhiteSpace(payload))
            {
                try
                {
                    envelope = JsonSerializer.Deserialize<AbpResponse<T>>(payload, JsonDefaults.Options);
                }
                catch (JsonException)
                {
                    envelope = null;
                }
            }

            if (!response.IsSuccessStatusCode)
            {
                var message = FirstNonEmpty(
                    envelope?.Error?.Details,
                    envelope?.Error?.Message,
                    $"Request failed ({(int)response.StatusCode}).");
                throw new ApiException(message!);
            }

            if (envelope == null)
            {
                throw new ApiException("The server returned an empty or invalid response.");
            }

            if (!envelope.Success || envelope.Error != null)
            {
                throw new ApiException(FirstNonEmpty(envelope.Error?.Details, envelope.Error?.Message, "The request failed.")!);
            }

            if (envelope.Result == null)
            {
                if (allowNullResult)
                {
                    return default!;
                }

                throw new ApiException("The server did not return a result.");
            }

            return envelope.Result;
        }
    }

    private static string CombineUrl(string baseUrl, string relativeUrl)
    {
        return $"{baseUrl.TrimEnd('/')}/{relativeUrl.TrimStart('/')}";
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return null;
    }

    private static string BuildNetworkError(HttpRequestException? exception)
    {
        var detail = exception?.InnerException?.Message ?? exception?.Message ?? string.Empty;
        if (detail.Contains("certificate", StringComparison.OrdinalIgnoreCase)
            || detail.Contains("SSL", StringComparison.OrdinalIgnoreCase)
            || detail.Contains("trust", StringComparison.OrdinalIgnoreCase))
        {
            return "Secure connection to the API failed. Check that the local HTTPS certificate is trusted.";
        }

        return "Unable to reach the POS API. Start the local API or check the network connection.";
    }
}
