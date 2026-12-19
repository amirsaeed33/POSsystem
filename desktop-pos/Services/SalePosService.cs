using desktop_pos.Models;

namespace desktop_pos.Services;

public sealed class SalePosService
{
    private readonly AbpApiClient _apiClient;

    public SalePosService(AbpApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public Task<List<PosProductDto>> GetProductsAsync(int? categoryId = null, CancellationToken cancellationToken = default)
    {
        var url = "api/services/app/Sale/GetPosProducts";
        if (categoryId.HasValue && categoryId.Value > 0)
        {
            url += $"?categoryId={categoryId.Value}";
        }

        return _apiClient.GetListAsync<PosProductDto>(url, cancellationToken);
    }

    public Task<PosProductDto> GetProductAsync(string keyword, CancellationToken cancellationToken = default)
    {
        var url = "api/services/app/Sale/GetPosProduct?keyword=" + Uri.EscapeDataString(keyword.Trim());
        return _apiClient.GetAsync<PosProductDto>(url, cancellationToken);
    }

    public Task<List<PosProductDto>> GetSuggestionsAsync(string keyword, int? categoryId = null, CancellationToken cancellationToken = default)
    {
        var url = "api/services/app/Sale/GetPosProductSuggestions?keyword=" + Uri.EscapeDataString(keyword.Trim());
        if (categoryId.HasValue && categoryId.Value > 0)
        {
            url += $"&categoryId={categoryId.Value}";
        }

        return _apiClient.GetListAsync<PosProductDto>(url, cancellationToken);
    }

    public Task<List<PosCustomerDto>> GetCustomersAsync(CancellationToken cancellationToken = default)
    {
        return _apiClient.GetListAsync<PosCustomerDto>("api/services/app/Sale/GetPosCustomers", cancellationToken);
    }

    public Task<List<CategoryLookupDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return _apiClient.GetListAsync<CategoryLookupDto>("api/services/app/Category/GetLookup", cancellationToken);
    }

    public Task<CreatedSaleResult> CreateSaleAsync(CreateSaleRequest request, CancellationToken cancellationToken = default)
    {
        return _apiClient.PostAuthenticatedAsync<CreatedSaleResult>("api/services/app/Sale/Create", request, cancellationToken);
    }

    public Task<byte[]?> GetImageAsync(string? imagePath, CancellationToken cancellationToken = default)
    {
        var url = AppConfig.ResolveMediaUrl(imagePath);
        if (string.IsNullOrWhiteSpace(url))
        {
            return Task.FromResult<byte[]?>(null);
        }

        return _apiClient.GetBytesAsync(url, cancellationToken);
    }
}
