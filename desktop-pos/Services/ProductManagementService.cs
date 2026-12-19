using desktop_pos.Models;

namespace desktop_pos.Services;

public sealed class ProductManagementService
{
    private readonly AbpApiClient _apiClient;

    public ProductManagementService(AbpApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public Task<AbpPagedResult<ProductDto>> GetAllAsync(
        string? keyword,
        int? categoryId,
        int? brandId,
        int? unitId,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>
        {
            $"SkipCount={skipCount}",
            $"MaxResultCount={maxResultCount}"
        };

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query.Add("Keyword=" + Uri.EscapeDataString(keyword.Trim()));
        }

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query.Add("CategoryId=" + categoryId.Value);
        }

        if (brandId.HasValue && brandId.Value > 0)
        {
            query.Add("BrandId=" + brandId.Value);
        }

        if (unitId.HasValue && unitId.Value > 0)
        {
            query.Add("UnitId=" + unitId.Value);
        }

        return _apiClient.GetPagedAsync<ProductDto>(
            "api/services/app/Product/GetAll?" + string.Join("&", query),
            cancellationToken);
    }

    public Task<ProductDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        return _apiClient.GetAsync<ProductDto>("api/services/app/Product/Get?Id=" + id, cancellationToken);
    }

    public Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        return _apiClient.PostAuthenticatedAsync<ProductDto>("api/services/app/Product/Create", request, cancellationToken);
    }

    public Task<ProductDto> UpdateAsync(UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        return _apiClient.PutAuthenticatedAsync<ProductDto>("api/services/app/Product/Update", request, cancellationToken);
    }

    public Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        return _apiClient.DeleteAuthenticatedAsync("api/services/app/Product/Delete?Id=" + id, cancellationToken);
    }

    public Task<List<CategoryLookupDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return _apiClient.GetListAsync<CategoryLookupDto>("api/services/app/Category/GetLookup", cancellationToken);
    }

    public Task<List<BrandLookupDto>> GetBrandsAsync(CancellationToken cancellationToken = default)
    {
        return _apiClient.GetListAsync<BrandLookupDto>("api/services/app/Brand/GetLookup", cancellationToken);
    }

    public Task<List<UnitLookupDto>> GetUnitsAsync(CancellationToken cancellationToken = default)
    {
        return _apiClient.GetListAsync<UnitLookupDto>("api/services/app/Unit/GetLookup", cancellationToken);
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
