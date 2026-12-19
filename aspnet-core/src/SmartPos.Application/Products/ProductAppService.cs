using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Abp.Extensions;
using Abp.Linq.Extensions;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SmartPos.Authorization;
using SmartPos.Branches;
using SmartPos.Caching;
using SmartPos.Inventory;
using SmartPos.Products.Dto;

namespace SmartPos.Products
{
    [AbpAuthorize(PermissionNames.Pages_Products)]
    public class ProductAppService : AsyncCrudAppService<Product, ProductDto, int, PagedProductResultRequestDto, CreateProductDto, ProductDto>, IProductAppService
    {
        private const string DuplicateBarcodeMessage =
            "Barcode already exists. Please enter a unique barcode.";

        private readonly IBranchAccessChecker _branchAccessChecker;
        private readonly IBranchStockManager _branchStockManager;
        private readonly IRepository<BranchStock> _branchStockRepository;
        private readonly IRepository<Branch> _branchRepository;
        private readonly IRepository<SmartPos.Categories.Category> _categoryRepository;
        private readonly IRepository<SmartPos.Brands.Brand> _brandRepository;
        private readonly IRepository<SmartPos.Units.Unit> _unitRepository;
        private readonly IPermissionChecker _permissionChecker;
        private readonly ISmartPosReadCacheInvalidator _readCacheInvalidator;
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private int? _effectiveBranchIdForQuery;
        private static int _sharedAssignmentRepairDone;

        public ProductAppService(
            IRepository<Product> repository,
            IBranchAccessChecker branchAccessChecker,
            IBranchStockManager branchStockManager,
            IRepository<BranchStock> branchStockRepository,
            IRepository<Branch> branchRepository,
            IRepository<SmartPos.Categories.Category> categoryRepository,
            IRepository<SmartPos.Brands.Brand> brandRepository,
            IRepository<SmartPos.Units.Unit> unitRepository,
            IPermissionChecker permissionChecker,
            ISmartPosReadCacheInvalidator readCacheInvalidator,
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory)
            : base(repository)
        {
            _branchAccessChecker = branchAccessChecker;
            _branchStockManager = branchStockManager;
            _branchStockRepository = branchStockRepository;
            _branchRepository = branchRepository;
            _categoryRepository = categoryRepository;
            _brandRepository = brandRepository;
            _unitRepository = unitRepository;
            _permissionChecker = permissionChecker;
            _readCacheInvalidator = readCacheInvalidator;
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
            CreatePermissionName = PermissionNames.Pages_Products_Create;
            UpdatePermissionName = PermissionNames.Pages_Products_Edit;
            DeletePermissionName = PermissionNames.Pages_Products_Delete;
            GetPermissionName = PermissionNames.Pages_Products;
            GetAllPermissionName = PermissionNames.Pages_Products;
        }

        public override async Task<ProductDto> CreateAsync(CreateProductDto input)
        {
            CheckCreatePermission();

            var effectiveBranchId = input.BranchId > 0
                ? input.BranchId
                : (await _branchAccessChecker.GetEffectiveBranchIdAsync() ?? 0);
            var branch = effectiveBranchId > 0 ? await _branchRepository.FirstOrDefaultAsync(effectiveBranchId) : null;
            var isRestaurant = branch != null && branch.BusinessType == BusinessType.Restaurant;

            if (string.IsNullOrWhiteSpace(input.Barcode))
            {
                input.Barcode = isRestaurant
                    ? $"REST-{Guid.NewGuid():N}".Substring(0, 16).ToUpper()
                    : $"PRD-{Guid.NewGuid():N}".Substring(0, 16).ToUpper();
            }

            if (isRestaurant)
            {
                if (!input.BrandId.HasValue || input.BrandId.Value <= 0)
                {
                    var defaultBrand = (branch != null ? await _brandRepository.FirstOrDefaultAsync(b => b.BranchId == branch.Id) : null)
                                       ?? await _brandRepository.FirstOrDefaultAsync(b => true);
                    if (defaultBrand == null)
                    {
                        using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant))
                        {
                            defaultBrand = await _brandRepository.FirstOrDefaultAsync(b => true);
                        }
                    }

                    if (defaultBrand != null && defaultBrand.Id > 0)
                    {
                        input.BrandId = defaultBrand.Id;
                    }
                    else
                    {
                        input.BrandId = await _brandRepository.InsertAndGetIdAsync(new SmartPos.Brands.Brand
                        {
                            TenantId = branch?.TenantId ?? AbpSession.TenantId,
                            BranchId = branch?.Id ?? 0,
                            Name = "General",
                            IsActive = true
                        });
                    }
                }
                input.CostPrice = Math.Max(0, input.CostPrice);
                input.WholesalePrice = Math.Max(0, input.WholesalePrice);
                input.AlertQuantityLimit = Math.Max(0, input.AlertQuantityLimit);
            }

            var createCategory = input.CategoryId > 0
                ? await _categoryRepository.FirstOrDefaultAsync(input.CategoryId)
                : null;
            var isGroceryInventory = PermanentGrocery.IsInventoryProduct(
                input.Barcode, input.Name, createCategory?.Name);

            if (isRestaurant && !isGroceryInventory)
            {
                input.StockQuantity = 0;
            }

            EnsureRequiredFields(
                input.Name,
                input.Barcode,
                input.Price,
                input.WholesalePrice,
                input.CostPrice,
                input.AlertQuantityLimit,
                input.CategoryId,
                input.BrandId.GetValueOrDefault(),
                input.UnitId,
                isRestaurant,
                isGroceryInventory);
            EnsureValidPricing(input.Price, input.WholesalePrice, input.CostPrice, isRestaurant || isGroceryInventory);
            await EnsureProductLookupsExistAsync(
                input.CategoryId,
                input.BrandId.GetValueOrDefault(),
                input.UnitId,
                isRestaurant);

            var barcode = NormalizeBarcode(input.Barcode);
            await EnsureBarcodeIsUniqueAsync(barcode, excludeProductId: null);

            var canManageBranches = await CanManageBranchesAsync();
            var selectedBranchIds = (input.BranchIds ?? new List<int>())
                .Where(x => x > 0)
                .Distinct()
                .ToList();
            // Empty branch selection = current branch only (products stay branch-scoped).
            var targetBranchIds = await ResolveTargetBranchIdsForCreateAsync(
                canManageBranches,
                selectedBranchIds);

            var initialStock = input.StockQuantity > 0 ? input.StockQuantity : 0;
            var product = ObjectMapper.Map<Product>(input);
            product.BrandId = input.BrandId.GetValueOrDefault();
            product.TenantId = AbpSession.TenantId;
            product.Barcode = barcode;
            product.ImagePath = ProductImageStore.SaveBase64Image(input.ImageBase64);
            product.Specifications = input.Specifications;
            product.CardTag = string.IsNullOrWhiteSpace(input.CardTag)
                ? null
                : input.CardTag.Trim();
            product.IsVisibleOnline = input.IsVisibleOnline;

            int resolvedBranchId = input.BranchId;
            if (resolvedBranchId <= 0)
            {
                if (effectiveBranchId > 0)
                {
                    resolvedBranchId = effectiveBranchId;
                }
                else if (targetBranchIds != null && targetBranchIds.Any())
                {
                    resolvedBranchId = targetBranchIds.First();
                }
                else
                {
                    var defaultBranch = await _branchRepository.FirstOrDefaultAsync(b => b.IsActive);
                    resolvedBranchId = defaultBranch?.Id ?? (await _branchRepository.GetAll().Select(b => b.Id).FirstOrDefaultAsync());
                }
            }

            if (resolvedBranchId <= 0)
            {
                throw new UserFriendlyException("Please select or create a valid store branch before creating products.");
            }

            product.BranchId = resolvedBranchId;
            if (!targetBranchIds.Contains(resolvedBranchId))
            {
                targetBranchIds.Add(resolvedBranchId);
            }

            try
            {
                await Repository.InsertAsync(product);
                await CurrentUnitOfWork.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsDuplicateBarcodeViolation(ex))
            {
                throw new UserFriendlyException(DuplicateBarcodeMessage);
            }

            foreach (var branchId in targetBranchIds)
            {
                await _branchStockManager.UpsertStockAndPricesAsync(
                    branchId,
                    product.Id,
                    initialStock,
                    product.Price,
                    product.WholesalePrice,
                    product.CostPrice);
            }

            await _readCacheInvalidator.ClearCatalogAsync();
            // Map the tracked entity — avoid re-query with Includes (tenant INNER JOINs can
            // falsely report "Product not found" right after insert).
            return await MapProductDtoAsync(product);
        }

        public override async Task<ProductDto> UpdateAsync(ProductDto input)
        {
            CheckUpdatePermission();

            var product = await GetEntityByIdAsync(input.Id);
            await EnsureProductVisibleAsync(product);

            if (IsLegacyLockedGrocery(product))
            {
                throw new UserFriendlyException("The default Grocery entry cannot be edited.");
            }

            var branch = product.BranchId > 0 ? await _branchRepository.FirstOrDefaultAsync(product.BranchId) : null;
            var isRestaurant = branch != null && branch.BusinessType == BusinessType.Restaurant;
            if (string.IsNullOrWhiteSpace(input.Barcode))
            {
                input.Barcode = !string.IsNullOrWhiteSpace(product.Barcode)
                    ? product.Barcode
                    : (isRestaurant
                        ? $"REST-{Guid.NewGuid():N}".Substring(0, 16).ToUpper()
                        : $"PRD-{Guid.NewGuid():N}".Substring(0, 16).ToUpper());
            }

            if (isRestaurant)
            {
                if (!input.BrandId.HasValue || input.BrandId.Value <= 0)
                {
                    input.BrandId = product.BrandId;
                }
                input.CostPrice = Math.Max(0, input.CostPrice);
                input.WholesalePrice = Math.Max(0, input.WholesalePrice);
                input.AlertQuantityLimit = Math.Max(0, input.AlertQuantityLimit);
            }

            var updateCategory = input.CategoryId > 0
                ? await _categoryRepository.FirstOrDefaultAsync(input.CategoryId)
                : product.Category;
            var isGroceryInventory = PermanentGrocery.IsInventoryProduct(
                input.Barcode, input.Name, updateCategory?.Name);

            EnsureRequiredFields(
                input.Name,
                input.Barcode,
                input.Price,
                input.WholesalePrice,
                input.CostPrice,
                input.AlertQuantityLimit,
                input.CategoryId,
                input.BrandId.GetValueOrDefault(),
                input.UnitId,
                isRestaurant,
                isGroceryInventory);
            EnsureValidPricing(input.Price, input.WholesalePrice, input.CostPrice, isRestaurant || isGroceryInventory);

            var barcode = NormalizeBarcode(input.Barcode);
            await EnsureBarcodeIsUniqueAsync(barcode, excludeProductId: product.Id);

            product.Name = input.Name;
            product.Description = input.Description;
            product.Location = input.Location;
            product.Barcode = barcode;
            product.Price = input.Price;
            product.WholesalePrice = input.WholesalePrice;
            product.CostPrice = input.CostPrice;
            product.AlertQuantityLimit = input.AlertQuantityLimit;
            product.CategoryId = input.CategoryId;
            product.BrandId = input.BrandId.GetValueOrDefault();
            product.UnitId = input.UnitId;
            product.Specifications = input.Specifications;
            product.CardTag = string.IsNullOrWhiteSpace(input.CardTag)
                ? null
                : input.CardTag.Trim();
            product.IsVisibleOnline = input.IsVisibleOnline;

            if (input.BranchId > 0)
            {
                product.BranchId = input.BranchId;
            }
            else if (product.BranchId <= 0)
            {
                var effectiveBranchId = await _branchAccessChecker.GetEffectiveBranchIdAsync();
                if (effectiveBranchId.HasValue && effectiveBranchId.Value > 0)
                {
                    product.BranchId = effectiveBranchId.Value;
                }
            }

            if (ProductImageStore.IsNewImagePayload(input.ImageBase64))
            {
                ProductImageStore.DeleteIfExists(product.ImagePath);
                product.ImagePath = ProductImageStore.SaveBase64Image(input.ImageBase64);
            }

            var canManageBranches = await CanManageBranchesAsync();
            if (canManageBranches)
            {
                await SyncAssignmentsOnUpdateAsync(product, input.BranchIds);
            }

            try
            {
                await CurrentUnitOfWork.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsDuplicateBarcodeViolation(ex))
            {
                throw new UserFriendlyException(DuplicateBarcodeMessage);
            }

            var branchId = await _branchAccessChecker.RequireEffectiveBranchIdAsync();
            var assignedBranchIds = await _branchStockManager.GetAssignedBranchIdsAsync(product.Id);
            if (assignedBranchIds.Contains(branchId)
                || (!assignedBranchIds.Any() && product.BranchId == branchId))
            {
                await _branchStockManager.SetPricesAsync(
                    branchId,
                    product.Id,
                    input.Price,
                    input.WholesalePrice,
                    input.CostPrice);
            }

            await _readCacheInvalidator.ClearCatalogAsync();
            return await MapProductDtoAsync(product);
        }

        [AbpAuthorize(PermissionNames.Pages_Products_Edit)]
        public async Task SetVisibleOnlineAsync(SetProductVisibleOnlineInput input)
        {
            var product = await Repository.GetAsync(input.Id);
            await EnsureProductVisibleAsync(product);

            if (IsLegacyLockedGrocery(product))
            {
                throw new UserFriendlyException("The default Grocery entry cannot be edited.");
            }

            product.IsVisibleOnline = input.IsVisibleOnline;
            await CurrentUnitOfWork.SaveChangesAsync();
            await _readCacheInvalidator.ClearCatalogAsync();
        }

        public override async Task DeleteAsync(EntityDto<int> input)
        {
            CheckDeletePermission();

            var product = await Repository.GetAsync(input.Id);
            await EnsureProductVisibleAsync(product);

            if (IsLegacyLockedGrocery(product))
            {
                throw new UserFriendlyException("The default Grocery entry cannot be deleted.");
            }

            ProductImageStore.DeleteIfExists(product.ImagePath);
            await Repository.DeleteAsync(product);
            await _readCacheInvalidator.ClearCatalogAsync();
            await _readCacheInvalidator.ClearModifiersAsync();
        }

        public override async Task<ProductDto> GetAsync(EntityDto<int> input)
        {
            var product = await GetEntityByIdAsync(input.Id);
            if (product == null)
            {
                throw new UserFriendlyException("Product not found.");
            }

            await EnsureProductVisibleAsync(product);
            return await MapProductDtoAsync(product);
        }

        private async Task<ProductDto> MapProductDtoByIdAsync(int id)
        {
            var product = await GetEntityByIdAsync(id);
            if (product == null)
            {
                throw new UserFriendlyException("Product not found.");
            }

            return await MapProductDtoAsync(product);
        }

        private async Task<ProductDto> MapProductDtoAsync(Product product)
        {
            var dto = MapToEntityDto(product);
            await OverlayBranchStockAsync(new[] { dto });
            await PopulateBranchIdsAsync(new[] { dto });
            return dto;
        }

        public override async Task<PagedResultDto<ProductDto>> GetAllAsync(PagedProductResultRequestDto input)
        {
            if (Interlocked.Exchange(ref _sharedAssignmentRepairDone, 1) == 0)
            {
                await RepairFullySharedProductAssignmentsAsync();
            }

            _effectiveBranchIdForQuery = await _branchAccessChecker.GetEffectiveBranchIdAsync();
            try
            {
                var result = await base.GetAllAsync(input);
                await OverlayBranchStockAsync(result.Items);
                await PopulateBranchIdsAsync(result.Items);
                return result;
            }
            finally
            {
                _effectiveBranchIdForQuery = null;
            }
        }

        protected override IQueryable<Product> CreateFilteredQuery(PagedProductResultRequestDto input)
        {
            var query = Repository.GetAllIncluding(x => x.Category, x => x.Brand, x => x.Unit)
                .AsNoTracking()
                .WhereIf(!input.Keyword.IsNullOrWhiteSpace(),
                    x => x.Name.Contains(input.Keyword)
                         || (x.Description != null && x.Description.Contains(input.Keyword))
                         || (x.Location != null && x.Location.Contains(input.Keyword))
                         || (x.Barcode != null && x.Barcode.Contains(input.Keyword)))
                .WhereIf(input.CategoryId.HasValue, x => x.CategoryId == input.CategoryId.Value)
                .WhereIf(input.BrandId.HasValue, x => x.BrandId == input.BrandId.Value)
                .WhereIf(input.UnitId.HasValue, x => x.UnitId == input.UnitId.Value);

            if (!_effectiveBranchIdForQuery.HasValue)
            {
                return query;
            }

            var currentBranch = _branchRepository.FirstOrDefault(_effectiveBranchIdForQuery.Value);
            if (currentBranch != null && currentBranch.BusinessType != BusinessType.Restaurant)
            {
                query = query.Where(p => (p.Barcode == null || !p.Barcode.StartsWith("GROCERY-")) && p.Name != "Grocery");
            }

            return query.WhereVisibleToBranch(
                _branchStockRepository.GetAll(),
                _effectiveBranchIdForQuery.Value);
        }

        private static bool IsLegacyLockedGrocery(Product product)
        {
            if (product == null) return false;
            return PermanentGrocery.IsLegacyLockedProduct(product.Barcode, product.Name);
        }

        protected override async Task<Product> GetEntityByIdAsync(int id)
        {
            // Load product without required navigations. GetAllIncluding(Category/Brand/Unit)
            // becomes INNER JOINs; with ABP MayHaveTenant filters those joins can drop the
            // product row and surface a false "Product not found" (common right after Create).
            var product = await AsyncQueryableExecuter.FirstOrDefaultAsync(
                Repository.GetAll().Where(x => x.Id == id));
            if (product == null)
            {
                return null;
            }

            product.Category = await _categoryRepository.FirstOrDefaultAsync(product.CategoryId);
            product.Brand = product.BrandId > 0
                ? await _brandRepository.FirstOrDefaultAsync(product.BrandId)
                : null;
            product.Unit = await _unitRepository.FirstOrDefaultAsync(product.UnitId);
            return product;
        }

        private async Task EnsureProductVisibleAsync(Product product)
        {
            var branchId = await _branchAccessChecker.GetEffectiveBranchIdAsync();
            if (!branchId.HasValue)
            {
                throw new UserFriendlyException("No branch is assigned. Please contact your administrator.");
            }

            var assignedBranchIds = await _branchStockManager.GetAssignedBranchIdsAsync(product.Id);
            if (assignedBranchIds.Contains(branchId.Value)
                || (!assignedBranchIds.Any() && product.BranchId == branchId.Value))
            {
                return;
            }

            throw new UserFriendlyException("Product is not available for this branch.");
        }

        private async Task<bool> CanManageBranchesAsync()
        {
            return await _permissionChecker.IsGrantedAsync(PermissionNames.Pages_Branches);
        }

        private async Task<List<int>> ResolveTargetBranchIdsForCreateAsync(
            bool canManageBranches,
            List<int> branchIds)
        {
            if (!canManageBranches)
            {
                var ownBranchId = await _branchAccessChecker.RequireEffectiveBranchIdAsync();
                return new List<int> { ownBranchId };
            }

            var selected = (branchIds ?? new List<int>()).Where(x => x > 0).Distinct().ToList();
            if (!selected.Any())
            {
                var currentBranchId = await _branchAccessChecker.GetEffectiveBranchIdAsync();
                if (currentBranchId.HasValue)
                {
                    selected.Add(currentBranchId.Value);
                }
            }

            if (selected.Any())
            {
                await EnsureBranchesExistAndAccessibleAsync(selected);
            }

            return selected;
        }

        private async Task SyncAssignmentsOnUpdateAsync(
            Product product,
            List<int> branchIds)
        {
            var selected = (branchIds ?? new List<int>()).Where(x => x > 0).Distinct().ToList();
            var current = await _branchStockManager.GetAssignedBranchIdsAsync(product.Id);

            // Empty selection = keep product on its owning / current branch only.
            if (!selected.Any())
            {
                var ownBranchId = product.BranchId > 0
                    ? product.BranchId
                    : (await _branchAccessChecker.GetEffectiveBranchIdAsync() ?? 0);
                if (ownBranchId <= 0)
                {
                    return;
                }

                selected = new List<int> { ownBranchId };
            }

            await EnsureBranchesExistAndAccessibleAsync(selected);

            var toAdd = selected.Except(current).ToList();
            var toRemove = current.Except(selected).ToList();

            foreach (var branchId in toAdd)
            {
                await _branchStockManager.UpsertStockAndPricesAsync(
                    branchId,
                    product.Id,
                    0,
                    product.Price,
                    product.WholesalePrice,
                    product.CostPrice);
            }

            foreach (var branchId in toRemove)
            {
                await _branchStockManager.RemoveAssignmentAsync(branchId, product.Id);
            }
        }

        private async Task<List<int>> GetActiveBranchIdsAsync()
        {
            var query = _branchRepository.GetAll().Where(x => x.IsActive && x.TenantId != null);
            if (AbpSession.TenantId.HasValue)
            {
                query = query.Where(x => x.TenantId == AbpSession.TenantId.Value);
            }

            return await query.Select(x => x.Id).ToListAsync();
        }

        private async Task EnsureBranchesExistAndAccessibleAsync(IReadOnlyList<int> branchIds)
        {
            var activeIds = await GetActiveBranchIdsAsync();
            foreach (var branchId in branchIds)
            {
                if (!activeIds.Contains(branchId))
                {
                    throw new UserFriendlyException($"Branch id {branchId} was not found or is inactive.");
                }

                await _branchAccessChecker.EnsureCanAccessBranchAsync(branchId);
            }
        }

        private async Task EnsureProductLookupsExistAsync(
            int categoryId,
            int brandId,
            int unitId,
            bool isRestaurant)
        {
            if (categoryId > 0)
            {
                var category = await _categoryRepository.FirstOrDefaultAsync(categoryId);
                if (category == null)
                {
                    throw new UserFriendlyException(
                        "Category not found for this company. Create a category first, then add the product.");
                }
            }

            if (brandId > 0)
            {
                var brand = await _brandRepository.FirstOrDefaultAsync(brandId);
                if (brand == null)
                {
                    throw new UserFriendlyException(
                        "Brand not found for this company. Create a brand first, then add the product.");
                }
            }
            else if (!isRestaurant)
            {
                throw new UserFriendlyException("Brand is required.");
            }

            if (unitId > 0)
            {
                var unit = await _unitRepository.FirstOrDefaultAsync(unitId);
                if (unit == null)
                {
                    throw new UserFriendlyException(
                        "Unit not found for this company. Create a unit first, then add the product.");
                }
            }
        }

        private async Task PopulateBranchIdsAsync(IReadOnlyList<ProductDto> items)
        {
            if (items == null || items.Count == 0)
            {
                return;
            }

            var productIds = items.Select(x => x.Id).ToList();
            var assignments = await _branchStockRepository.GetAll()
                .Where(x => productIds.Contains(x.ProductId))
                .Select(x => new { x.ProductId, x.BranchId })
                .ToListAsync();

            var map = assignments
                .GroupBy(x => x.ProductId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.BranchId).Distinct().ToList());

            foreach (var item in items)
            {
                var assigned = map.TryGetValue(item.Id, out var branchIds)
                    ? branchIds
                    : new List<int>();

                if (!assigned.Any() && item.BranchId > 0)
                {
                    assigned = new List<int> { item.BranchId };
                }

                // Shared only when explicitly assigned to more than one branch.
                item.IsShared = assigned.Count > 1;
                item.BranchIds = assigned;
            }
        }

        /// <summary>
        /// One-time repair: products previously auto-shared to every active branch
        /// are reduced back to their owning BranchId only.
        /// </summary>
        private async Task RepairFullySharedProductAssignmentsAsync()
        {
            var activeBranchIds = await GetActiveBranchIdsAsync();
            if (activeBranchIds.Count <= 1)
            {
                return;
            }

            var products = await Repository.GetAll()
                .Where(x => x.BranchId > 0)
                .Select(x => new { x.Id, x.BranchId })
                .ToListAsync();

            var repaired = false;
            foreach (var product in products)
            {
                var assigned = await _branchStockManager.GetAssignedBranchIdsAsync(product.Id);
                if (assigned.Count <= 1 || !activeBranchIds.All(id => assigned.Contains(id)))
                {
                    continue;
                }

                foreach (var extraBranchId in assigned.Where(id => id != product.BranchId))
                {
                    await _branchStockManager.RemoveAssignmentAsync(extraBranchId, product.Id);
                    repaired = true;
                }
            }

            if (repaired)
            {
                await CurrentUnitOfWork.SaveChangesAsync();
                await _readCacheInvalidator.ClearCatalogAsync();
            }
        }

        private async Task OverlayBranchStockAsync(IReadOnlyList<ProductDto> items)
        {
            if (items == null || items.Count == 0)
            {
                return;
            }

            var branchId = await _branchAccessChecker.GetEffectiveBranchIdAsync();
            if (!branchId.HasValue)
            {
                return;
            }

            var infoMap = await _branchStockManager.GetBranchProductInfoAsync(
                branchId.Value,
                items.Select(x => x.Id));

            foreach (var item in items)
            {
                if (infoMap.TryGetValue(item.Id, out var info))
                {
                    item.StockQuantity = info.Quantity;
                    item.Price = info.Price;
                    item.WholesalePrice = info.WholesalePrice;
                    item.CostPrice = info.CostPrice;
                }
                else
                {
                    item.StockQuantity = 0;
                }

                item.StockProfit = ProductPricing.StockProfit(item.Price, item.CostPrice, item.StockQuantity);
            }
        }

        private static void EnsureRequiredFields(
            string name,
            string barcode,
            decimal price,
            decimal wholesalePrice,
            decimal costPrice,
            decimal alertQuantityLimit,
            int categoryId,
            int brandId,
            int unitId,
            bool isRestaurant = false,
            bool isGroceryInventory = false)
        {
            if (name.IsNullOrWhiteSpace())
            {
                throw new UserFriendlyException("Name is required.");
            }

            // Barcode is optional in the UI; callers auto-generate when blank.

            // Menu items need a selling price; grocery ingredients can be cost-only (price 0).
            if (isGroceryInventory)
            {
                if (price < 0)
                {
                    throw new UserFriendlyException("Price cannot be negative.");
                }
            }
            else if (price <= 0)
            {
                throw new UserFriendlyException("Price is required.");
            }

            if (!isRestaurant && wholesalePrice < 0)
            {
                throw new UserFriendlyException("Wholesale price is required.");
            }

            if ((!isRestaurant || isGroceryInventory) && costPrice < 0)
            {
                throw new UserFriendlyException("Cost price is required.");
            }

            if (!isRestaurant && alertQuantityLimit < 0)
            {
                throw new UserFriendlyException("Alert quantity limit is required.");
            }

            if (categoryId <= 0)
            {
                throw new UserFriendlyException("Category is required.");
            }

            if (!isRestaurant && brandId <= 0)
            {
                throw new UserFriendlyException("Brand is required.");
            }

            if (unitId <= 0)
            {
                throw new UserFriendlyException("Unit is required.");
            }
        }

        private static void EnsureValidPricing(decimal price, decimal wholesalePrice, decimal costPrice, bool isRestaurant = false)
        {
            if (isRestaurant)
            {
                return;
            }

            if (price < costPrice)
            {
                throw new UserFriendlyException(
                    "Selling price cannot be lower than the cost price.");
            }

            if (price < wholesalePrice)
            {
                throw new UserFriendlyException(
                    "Selling price cannot be lower than the wholesale price.");
            }
        }

        private async Task EnsureBarcodeIsUniqueAsync(string barcode, int? excludeProductId)
        {
            if (barcode.IsNullOrWhiteSpace())
            {
                return;
            }

            var query = Repository.GetAll().Where(x => x.Barcode == barcode);
            if (excludeProductId.HasValue)
            {
                query = query.Where(x => x.Id != excludeProductId.Value);
            }

            if (await AsyncQueryableExecuter.AnyAsync(query))
            {
                throw new UserFriendlyException(DuplicateBarcodeMessage);
            }
        }

        private static bool IsDuplicateBarcodeViolation(DbUpdateException ex)
        {
            var message = ex.InnerException?.Message ?? ex.Message ?? string.Empty;
            return message.IndexOf("IX_AppProducts_TenantId_Barcode", StringComparison.OrdinalIgnoreCase) >= 0
                   || message.IndexOf("duplicate key", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string NormalizeBarcode(string barcode)
        {
            return barcode.IsNullOrWhiteSpace() ? null : barcode.Trim();
        }

        public async Task<ProductImportResultDto> ImportProductsAsync(List<ImportProductRowDto> inputs)
        {
            CheckCreatePermission();

            var result = new ProductImportResultDto();
            if (inputs == null || inputs.Count == 0)
            {
                result.ErrorMessages.Add("No product rows found in the uploaded file.");
                return result;
            }

            var activeBranchId = await _branchAccessChecker.RequireEffectiveBranchIdAsync();
            Branch branch;
            using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant, AbpDataFilters.MustHaveTenant))
            {
                branch = await _branchRepository.FirstOrDefaultAsync(activeBranchId);
            }
            var isRestaurant = branch != null && branch.BusinessType == BusinessType.Restaurant;

            // Cache or find Categories, Brands, Units
            var categories = await _categoryRepository.GetAllListAsync();
            var brands = await _brandRepository.GetAllListAsync();
            var units = await _unitRepository.GetAllListAsync();

            // Default fallback or matching category
            var defaultCategory = categories.FirstOrDefault() ?? await _categoryRepository.InsertAsync(new SmartPos.Categories.Category { Name = isRestaurant ? "Food" : "General", BranchId = activeBranchId });
            var defaultBrand = brands.FirstOrDefault() ?? await _brandRepository.InsertAsync(new SmartPos.Brands.Brand { Name = isRestaurant ? "Kitchen" : "General", BranchId = activeBranchId });
            var defaultUnit = units.FirstOrDefault() ?? await _unitRepository.InsertAsync(new SmartPos.Units.Unit { Name = isRestaurant ? "Serving" : "Pcs", Symbol = isRestaurant ? "srv" : "pcs", BranchId = activeBranchId });

            int rowIndex = 1;
            foreach (var row in inputs)
            {
                rowIndex++;
                try
                {
                    if (row.Name.IsNullOrWhiteSpace())
                    {
                        result.ErrorCount++;
                        result.ErrorMessages.Add($"Row {rowIndex}: Product name is required.");
                        continue;
                    }

                    var cleanBarcode = !row.Barcode.IsNullOrWhiteSpace()
                        ? row.Barcode.Trim()
                        : (isRestaurant ? $"REST-{Guid.NewGuid():N}".Substring(0, 16).ToUpper() : null);

                    if (cleanBarcode.IsNullOrWhiteSpace())
                    {
                        result.ErrorCount++;
                        result.ErrorMessages.Add($"Row {rowIndex}: Barcode is required for product '{row.Name}'.");
                        continue;
                    }

                    var existingWithBarcode = await Repository.FirstOrDefaultAsync(x => x.Barcode == cleanBarcode);
                    if (existingWithBarcode != null)
                    {
                        result.ErrorCount++;
                        result.ErrorMessages.Add($"Row {rowIndex}: Barcode '{cleanBarcode}' already exists for product '{existingWithBarcode.Name}'.");
                        continue;
                    }

                    // Resolve Category
                    var categoryId = defaultCategory.Id;
                    if (!row.CategoryName.IsNullOrWhiteSpace())
                    {
                        var cat = categories.FirstOrDefault(c => c.Name.Equals(row.CategoryName.Trim(), StringComparison.OrdinalIgnoreCase));
                        if (cat != null)
                        {
                            categoryId = cat.Id;
                        }
                        else
                        {
                            var newCat = await _categoryRepository.InsertAsync(new SmartPos.Categories.Category { Name = row.CategoryName.Trim(), BranchId = activeBranchId });
                            await CurrentUnitOfWork.SaveChangesAsync();
                            categories.Add(newCat);
                            categoryId = newCat.Id;
                        }
                    }

                    // Resolve Brand
                    var brandId = defaultBrand.Id;
                    if (!row.BrandName.IsNullOrWhiteSpace())
                    {
                        var bnd = brands.FirstOrDefault(b => b.Name.Equals(row.BrandName.Trim(), StringComparison.OrdinalIgnoreCase));
                        if (bnd != null)
                        {
                            brandId = bnd.Id;
                        }
                        else
                        {
                            var newBnd = await _brandRepository.InsertAsync(new SmartPos.Brands.Brand { Name = row.BrandName.Trim(), BranchId = activeBranchId });
                            await CurrentUnitOfWork.SaveChangesAsync();
                            brands.Add(newBnd);
                            brandId = newBnd.Id;
                        }
                    }

                    // Resolve Unit
                    var unitId = defaultUnit.Id;
                    if (!row.UnitName.IsNullOrWhiteSpace())
                    {
                        var u = units.FirstOrDefault(uItem => uItem.Name.Equals(row.UnitName.Trim(), StringComparison.OrdinalIgnoreCase));
                        if (u != null)
                        {
                            unitId = u.Id;
                        }
                        else
                        {
                            var newU = await _unitRepository.InsertAsync(new SmartPos.Units.Unit { Name = row.UnitName.Trim(), Symbol = row.UnitName.Trim(), BranchId = activeBranchId });
                            await CurrentUnitOfWork.SaveChangesAsync();
                            units.Add(newU);
                            unitId = newU.Id;
                        }
                    }

                    var createDto = new CreateProductDto
                    {
                        Name = row.Name.Trim(),
                        Barcode = cleanBarcode,
                        Price = row.Price > 0 ? row.Price : 1,
                        WholesalePrice = isRestaurant ? 0 : (row.WholesalePrice >= 0 ? row.WholesalePrice : 0),
                        CostPrice = isRestaurant ? 0 : (row.CostPrice >= 0 ? row.CostPrice : 0),
                        StockQuantity = isRestaurant ? 0 : (row.StockQuantity >= 0 ? row.StockQuantity : 0),
                        AlertQuantityLimit = isRestaurant ? 0 : (row.AlertQuantityLimit >= 0 ? row.AlertQuantityLimit : 10),
                        CategoryId = categoryId,
                        BrandId = brandId,
                        UnitId = unitId,
                        BranchId = activeBranchId,
                        Location = isRestaurant ? null : row.Location?.Trim(),
                        Description = row.Description?.Trim()
                    };

                    await CreateAsync(createDto);
                    result.SuccessCount++;
                }
                catch (Exception ex)
                {
                    result.ErrorCount++;
                    result.ErrorMessages.Add($"Row {rowIndex} ({row.Name}): {ex.Message}");
                }
            }

            return result;
        }

        [AbpAuthorize(PermissionNames.Pages_Products)]
        public async Task<GenerateProductDescriptionResultDto> GenerateDescriptionAsync(
            GenerateProductDescriptionInput input)
        {
            var name = (input?.Name ?? string.Empty).Trim();
            if (name.IsNullOrWhiteSpace())
            {
                throw new UserFriendlyException("Enter a product name first.");
            }

            var categoryName = (input?.CategoryName ?? string.Empty).Trim();
            var isRestaurant = input?.IsRestaurant == true;
            var price = input?.Price;

            // Prefer Gemini when configured; then OpenAI; otherwise local template.
            var geminiKey = (_configuration["Ai:GeminiApiKey"] ?? string.Empty).Trim();
            if (!geminiKey.IsNullOrWhiteSpace())
            {
                try
                {
                    var aiText = await GenerateWithGeminiAsync(
                        geminiKey,
                        name,
                        categoryName,
                        isRestaurant,
                        price);
                    if (!aiText.IsNullOrWhiteSpace())
                    {
                        return new GenerateProductDescriptionResultDto
                        {
                            Description = TruncateDescription(aiText),
                        };
                    }
                }
                catch
                {
                    // Fall through to OpenAI / local when Gemini is unavailable.
                }
            }

            var openAiKey = (_configuration["Ai:OpenAiApiKey"] ?? string.Empty).Trim();
            if (!openAiKey.IsNullOrWhiteSpace())
            {
                try
                {
                    var aiText = await GenerateWithOpenAiAsync(
                        openAiKey,
                        name,
                        categoryName,
                        isRestaurant,
                        price);
                    if (!aiText.IsNullOrWhiteSpace())
                    {
                        return new GenerateProductDescriptionResultDto
                        {
                            Description = TruncateDescription(aiText),
                        };
                    }
                }
                catch
                {
                    // Fall through to local generator when OpenAI is unavailable.
                }
            }

            return new GenerateProductDescriptionResultDto
            {
                Description = BuildLocalDescription(name, categoryName, isRestaurant, price),
            };
        }

        private string BuildProductDescriptionPrompt(
            string name,
            string categoryName,
            bool isRestaurant,
            decimal? price)
        {
            var context = isRestaurant
                ? "restaurant menu item for an online food ordering storefront"
                : "retail product for an online store catalog";
            var categoryPart = categoryName.IsNullOrWhiteSpace()
                ? string.Empty
                : $" Category: {categoryName}.";
            var pricePart = price.HasValue && price.Value > 0
                ? $" Sale price: {price.Value:0.##}."
                : string.Empty;

            return
                $"Write a short, appetizing product description (1-2 sentences, max 220 characters) for this {context}. " +
                $"Product name: {name}.{categoryPart}{pricePart} " +
                "No hashtags, no emojis, no quotes, no markdown.";
        }

        private async Task<string> GenerateWithGeminiAsync(
            string apiKey,
            string name,
            string categoryName,
            bool isRestaurant,
            decimal? price)
        {
            // Flash-Lite + MINIMAL thinking keeps product blurbs fast (~2s).
            // gemini-3.8-flash defaults to heavier thinking and often hangs/empties with low token caps.
            var model = (_configuration["Ai:GeminiModel"] ?? "gemini-3.5-flash-lite").Trim();
            if (model.IsNullOrWhiteSpace())
            {
                model = "gemini-3.5-flash-lite";
            }

            var thinkingLevel = (_configuration["Ai:GeminiThinkingLevel"] ?? "MINIMAL").Trim();
            if (thinkingLevel.IsNullOrWhiteSpace())
            {
                thinkingLevel = "MINIMAL";
            }

            var prompt = BuildProductDescriptionPrompt(name, categoryName, isRestaurant, price);
            var payload = new
            {
                contents = new object[]
                {
                    new
                    {
                        role = "user",
                        parts = new object[]
                        {
                            new { text = prompt },
                        },
                    },
                },
                generationConfig = new
                {
                    temperature = 0.4,
                    maxOutputTokens = 512,
                    thinkingConfig = new
                    {
                        thinkingLevel,
                    },
                },
            };

            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(25);
            var url =
                $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent";
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey);
            request.Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            using var response = await client.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new UserFriendlyException("Gemini AI request failed.");
            }

            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.GetArrayLength() == 0)
            {
                return string.Empty;
            }

            var candidate = candidates[0];
            if (!candidate.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts))
            {
                return string.Empty;
            }

            var sb = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                // Skip model "thought" parts when present; keep visible description text only.
                if (part.TryGetProperty("thought", out var thoughtFlag) &&
                    thoughtFlag.ValueKind == JsonValueKind.True)
                {
                    continue;
                }

                if (part.TryGetProperty("text", out var textEl))
                {
                    sb.Append(textEl.GetString());
                }
            }

            return sb.ToString().Trim().Trim('"');
        }

        private async Task<string> GenerateWithOpenAiAsync(
            string apiKey,
            string name,
            string categoryName,
            bool isRestaurant,
            decimal? price)
        {
            var model = (_configuration["Ai:OpenAiModel"] ?? "gpt-4o-mini").Trim();
            if (model.IsNullOrWhiteSpace())
            {
                model = "gpt-4o-mini";
            }

            var prompt = BuildProductDescriptionPrompt(name, categoryName, isRestaurant, price);

            var payload = new
            {
                model,
                temperature = 0.7,
                max_tokens = 120,
                messages = new object[]
                {
                    new
                    {
                        role = "system",
                        content = "You write concise product descriptions for POS and online menus.",
                    },
                    new { role = "user", content = prompt },
                },
            };

            var client = _httpClientFactory.CreateClient();
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.openai.com/v1/chat/completions");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            request.Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            using var response = await client.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new UserFriendlyException("AI provider request failed.");
            }

            using var doc = JsonDocument.Parse(body);
            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return (content ?? string.Empty).Trim().Trim('"');
        }

        private static string BuildLocalDescription(
            string name,
            string categoryName,
            bool isRestaurant,
            decimal? price)
        {
            var category = categoryName.IsNullOrWhiteSpace() ? null : categoryName.Trim();
            var priceText = price.HasValue && price.Value > 0
                ? $" Available from {price.Value:0.##}."
                : string.Empty;

            if (isRestaurant)
            {
                var openings = new[]
                {
                    $"Enjoy our signature {name}",
                    $"Savor {name}",
                    $"Freshly prepared {name}",
                    $"A customer favorite: {name}",
                };
                var endings = new[]
                {
                    "made with quality ingredients and served hot.",
                    "crafted for rich flavor in every bite.",
                    "perfect for dine-in, takeaway, or delivery.",
                    "prepared fresh to order for maximum taste.",
                };
                var idx = Math.Abs(name.GetHashCode()) % openings.Length;
                var categoryBit = category == null ? string.Empty : $" from our {category} menu";
                return TruncateDescription($"{openings[idx]}{categoryBit}, {endings[idx]}{priceText}");
            }

            var productOpenings = new[]
            {
                $"{name} — quality you can trust",
                $"Discover {name}",
                $"Shop {name}",
                $"{name} for everyday value",
            };
            var productEndings = new[]
            {
                "selected for reliability and clear value.",
                "ready for your store shelf and online catalog.",
                "a practical pick for customers shopping online.",
                "backed by dependable quality and fair pricing.",
            };
            var pIdx = Math.Abs(name.GetHashCode()) % productOpenings.Length;
            var catBit = category == null ? string.Empty : $" in {category}";
            return TruncateDescription($"{productOpenings[pIdx]}{catBit}. {productEndings[pIdx]}{priceText}");
        }

        private static string TruncateDescription(string text)
        {
            var cleaned = (text ?? string.Empty).Trim();
            if (cleaned.Length <= 1024)
            {
                return cleaned;
            }

            return cleaned.Substring(0, 1021).TrimEnd() + "...";
        }
    }
}
