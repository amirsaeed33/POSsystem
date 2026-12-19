using System.Text.Json;

namespace desktop_pos.Services;

public sealed class PermissionService
{
    public const string PagesProducts = "Pages.Products";
    public const string PagesProductsCreate = "Pages.Products.Create";
    public const string PagesProductsEdit = "Pages.Products.Edit";
    public const string PagesProductsDelete = "Pages.Products.Delete";
    public const string PagesPos = "Pages.Pos";
    public const string PagesDiningTables = "Pages.DiningTables";
    public const string PagesSales = "Pages.Sales";

    public static bool CanOpenPos()
    {
        return IsGranted(PagesPos) || IsGranted(PagesDiningTables) || IsGranted(PagesSales);
    }

    private static readonly HashSet<string> Granted = new(StringComparer.OrdinalIgnoreCase);
    private static bool _loaded;

    private readonly AbpApiClient _apiClient;

    public PermissionService(AbpApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public static bool IsGranted(string permissionName)
    {
        return Granted.Contains(permissionName);
    }

    public static void Clear()
    {
        Granted.Clear();
        _loaded = false;
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (_loaded)
        {
            return;
        }

        var payload = await _apiClient
            .GetAuthenticatedPayloadAsync("AbpUserConfiguration/GetAll", cancellationToken)
            .ConfigureAwait(false);

        Granted.Clear();
        foreach (var name in ReadGrantedPermissions(payload))
        {
            Granted.Add(name);
        }

        _loaded = true;
    }

    private static IEnumerable<string> ReadGrantedPermissions(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            yield break;
        }

        using var document = JsonDocument.Parse(payload);
        var root = document.RootElement;
        if (root.TryGetProperty("success", out var success) && success.ValueKind == JsonValueKind.False)
        {
            throw new ApiException("Unable to load user permissions.");
        }

        var result = root;
        if (root.TryGetProperty("result", out var wrapped) && wrapped.ValueKind == JsonValueKind.Object)
        {
            result = wrapped;
        }

        if (!TryGetProperty(result, "auth", out var auth) || auth.ValueKind != JsonValueKind.Object)
        {
            yield break;
        }

        if (!TryGetProperty(auth, "grantedPermissions", out var granted))
        {
            yield break;
        }

        if (granted.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in granted.EnumerateArray())
            {
                var name = item.GetString();
                if (!string.IsNullOrWhiteSpace(name))
                {
                    yield return name;
                }
            }

            yield break;
        }

        if (granted.ValueKind != JsonValueKind.Object)
        {
            yield break;
        }

        foreach (var property in granted.EnumerateObject())
        {
            if (IsGrantedValue(property.Value))
            {
                yield return property.Name;
            }
        }
    }

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        if (element.TryGetProperty(name, out value))
        {
            return true;
        }

        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static bool IsGrantedValue(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String => !string.Equals(value.GetString(), "false", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(value.GetString()),
            JsonValueKind.Null => false,
            _ => true
        };
    }
}
