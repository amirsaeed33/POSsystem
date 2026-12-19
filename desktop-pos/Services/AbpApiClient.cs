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

    public async Task<T> PostAsync<T>(string relativeUrl, object body, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(body, JsonDefaults.Options);
        HttpRequestException? lastNetworkError = null;

        foreach (var baseUrl in AppConfig.ApiBaseUrls)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, CombineUrl(baseUrl, relativeUrl));
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new ApiException("The login request timed out. Check that the API is running.", ex);
            }
            catch (HttpRequestException ex)
            {
                lastNetworkError = ex;
                continue;
            }

            using (response)
            {
                var payload = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                return ReadResult<T>(response, payload);
            }
        }

        if (lastNetworkError != null)
        {
            throw new ApiException(BuildNetworkError(lastNetworkError), lastNetworkError);
        }

        throw new ApiException(BuildNetworkError(null));
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }

    private static T ReadResult<T>(HttpResponseMessage response, string payload)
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
                $"Login failed ({(int)response.StatusCode}).");
            throw new ApiException(message!);
        }

        if (envelope == null)
        {
            throw new ApiException("The server returned an empty or invalid response.");
        }

        if (!envelope.Success || envelope.Error != null)
        {
            throw new ApiException(FirstNonEmpty(envelope.Error?.Details, envelope.Error?.Message, "Authentication failed.")!);
        }

        if (envelope.Result == null)
        {
            throw new ApiException("The server did not return a login result.");
        }

        return envelope.Result;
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
