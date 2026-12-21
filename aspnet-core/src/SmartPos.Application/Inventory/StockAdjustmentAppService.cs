using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Extensions;
using Abp.Linq.Extensions;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using SmartPos.Authorization;
using SmartPos.Authorization.Users;
using SmartPos.Branches;
using SmartPos.Inventory.Dto;
using SmartPos.Products;

namespace SmartPos.Inventory
{
    [AbpAuthorize(PermissionNames.Pages_StockAdjustments)]
    public class StockAdjustmentAppService : ApplicationService, IStockAdjustmentAppService
    {
        private readonly IRepository<StockAdjustment> _adjustmentRepository;
        private readonly IRepository<StockAdjustmentLine> _lineRepository;
        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<User, long> _userRepository;
        private readonly IRepository<Branch> _branchRepository;
        private readonly IRepository<BranchStock> _branchStockRepository;
        private readonly IBranchAccessChecker _branchAccessChecker;
        private readonly IBranchContext _branchContext;
        private readonly IBranchStockManager _branchStockManager;

        public StockAdjustmentAppService(
            IRepository<StockAdjustment> adjustmentRepository,
            IRepository<StockAdjustmentLine> lineRepository,
            IRepository<Product> productRepository,
            IRepository<User, long> userRepository,
            IRepository<Branch> branchRepository,
            IRepository<BranchStock> branchStockRepository,
            IBranchAccessChecker branchAccessChecker,
            IBranchContext branchContext,
            IBranchStockManager branchStockManager)
        {
            _adjustmentRepository = adjustmentRepository;
            _lineRepository = lineRepository;
            _productRepository = productRepository;
            _userRepository = userRepository;
            _branchRepository = branchRepository;
            _branchStockRepository = branchStockRepository;
            _branchAccessChecker = branchAccessChecker;
            _branchContext = branchContext;
            _branchStockManager = branchStockManager;
        }

        public async Task<StockAdjustmentDto> CreateAsync(CreateStockAdjustmentDto input)
        {
            if (input.Lines == null || !input.Lines.Any())
            {
                throw new UserFriendlyException("Add at least one product line.");
            }

            if (input.AdjustmentDate == default)
            {
                input.AdjustmentDate = Abp.Timing.Clock.Now;
            }

            var branchId = await _branchAccessChecker.RequireEffectiveBranchIdAsync();

            var adjustment = new StockAdjustment
            {
                TenantId = AbpSession.TenantId,
                BranchId = branchId,
                AdjustmentDate = input.AdjustmentDate,
                Reason = input.Reason,
                Notes = input.Notes,
                Lines = new List<StockAdjustmentLine>()
            };

            foreach (var lineInput in input.Lines)
            {
                if (lineInput.QuantityChange == 0)
                {
                    throw new UserFriendlyException("Quantity change cannot be zero.");
                }

                var product = await _productRepository.GetAsync(lineInput.ProductId);
                await _branchStockManager.EnsureCanUseProductAtBranchAsync(branchId, lineInput.ProductId);
                var currentQty = await _branchStockManager.GetQuantityAsync(branchId, lineInput.ProductId);
                var newQty = currentQty + lineInput.QuantityChange;
                if (newQty < 0)
                {
                    throw new UserFriendlyException(
                        $"Adjustment would make stock negative for '{product.Name}'. Available: {currentQty}.");
                }

                await _branchStockManager.SetAsync(branchId, lineInput.ProductId, newQty);
                adjustment.Lines.Add(new StockAdjustmentLine
                {
                    ProductId = lineInput.ProductId,
                    QuantityChange = lineInput.QuantityChange
                });
            }

            await _adjustmentRepository.InsertAsync(adjustment);
            await CurrentUnitOfWork.SaveChangesAsync();
            adjustment.ReferenceNo = "ADJ-" + adjustment.Id.ToString("D6");
            await CurrentUnitOfWork.SaveChangesAsync();

            return await MapAsync(adjustment);
        }

        public async Task<StockAdjustmentDto> GetAsync(EntityDto<int> input)
        {
            var entity = await _adjustmentRepository.GetAllIncluding(x => x.Lines)
                .FirstOrDefaultAsync(x => x.Id == input.Id);
            if (entity == null)
            {
                throw new UserFriendlyException("Stock adjustment not found.");
            }

            return await MapAsync(entity);
        }

        public async Task<PagedResultDto<StockAdjustmentDto>> GetAllAsync(PagedStockAdjustmentResultRequestDto input)
        {
            var branchId = BranchQueryHelper.ResolveBranchIdForFilter(_branchContext, _userRepository, AbpSession, PermissionChecker);

            var query = _adjustmentRepository.GetAllIncluding(x => x.Lines)
                .WhereIf(branchId.HasValue, x => x.BranchId == branchId.Value)
                .WhereIf(!input.Keyword.IsNullOrWhiteSpace(),
                    x => (x.ReferenceNo != null && x.ReferenceNo.Contains(input.Keyword))
                         || (x.Notes != null && x.Notes.Contains(input.Keyword)));

            var total = await query.CountAsync();
            var items = await query.OrderByDescending(x => x.Id)
                .PageBy(input)
                .ToListAsync();

            var dtos = new List<StockAdjustmentDto>();
            foreach (var item in items)
            {
                dtos.Add(await MapAsync(item));
            }

            return new PagedResultDto<StockAdjustmentDto>(total, dtos);
        }

        public async Task DeleteAsync(EntityDto<int> input)
        {
            var entity = await _adjustmentRepository.GetAllIncluding(x => x.Lines)
                .FirstOrDefaultAsync(x => x.Id == input.Id);
            if (entity == null)
            {
                throw new UserFriendlyException("Stock adjustment not found.");
            }

            await _branchAccessChecker.EnsureCanAccessBranchAsync(entity.BranchId);

            foreach (var line in entity.Lines.ToList())
            {
                var product = await _productRepository.GetAsync(line.ProductId);
                var currentQty = await _branchStockManager.GetQuantityAsync(entity.BranchId, line.ProductId);
                var reversed = currentQty - line.QuantityChange;
                if (reversed < 0)
                {
                    throw new UserFriendlyException(
                        $"Cannot delete adjustment; reversing would make stock negative for '{product.Name}'.");
                }

                await _branchStockManager.SetAsync(entity.BranchId, line.ProductId, reversed);
                await _lineRepository.DeleteAsync(line);
            }

            await _adjustmentRepository.DeleteAsync(entity);
        }

        public async Task<List<StockCountSheetItemDto>> GetCountSheetAsync()
        {
            var branchId = await _branchAccessChecker.RequireEffectiveBranchIdAsync();
            return await LoadCountSheetAsync(branchId);
        }

        public async Task<StockAdjustmentDto> ApplyCountAsync(ApplyStockCountDto input)
        {
            if (input?.Lines == null || !input.Lines.Any())
            {
                throw new UserFriendlyException("Add at least one product line.");
            }

            var branchId = await _branchAccessChecker.RequireEffectiveBranchIdAsync();
            var sheet = await LoadCountSheetAsync(branchId);
            var sheetMap = sheet.ToDictionary(x => x.ProductId);
            var seenProductIds = new HashSet<int>();
            var adjustmentLines = new List<CreateStockAdjustmentLineDto>();

            foreach (var lineInput in input.Lines)
            {
                if (!seenProductIds.Add(lineInput.ProductId))
                {
                    throw new UserFriendlyException("Each product can appear only once on the count sheet.");
                }

                if (lineInput.CountedQuantity < 0)
                {
                    throw new UserFriendlyException("Counted quantity cannot be negative.");
                }

                if (!sheetMap.ContainsKey(lineInput.ProductId))
                {
                    throw new UserFriendlyException("One or more products are not available for stock count at this branch.");
                }

                var currentQty = await _branchStockManager.GetQuantityAsync(branchId, lineInput.ProductId);
                var quantityChange = lineInput.CountedQuantity - currentQty;
                if (quantityChange == 0)
                {
                    continue;
                }

                adjustmentLines.Add(new CreateStockAdjustmentLineDto
                {
                    ProductId = lineInput.ProductId,
                    QuantityChange = quantityChange
                });
            }

            if (!adjustmentLines.Any())
            {
                throw new UserFriendlyException("No quantity changes to save.");
            }

            return await CreateAsync(new CreateStockAdjustmentDto
            {
                AdjustmentDate = input.AdjustmentDate,
                Reason = StockAdjustmentReasons.Recount,
                Notes = input.Notes,
                Lines = adjustmentLines
            });
        }

        private async Task<List<StockCountSheetItemDto>> LoadCountSheetAsync(int branchId)
        {
            var branch = await _branchRepository.GetAll()
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == branchId);
            var isRestaurant = branch != null && branch.BusinessType == BusinessType.Restaurant;

            var branchStocks = _branchStockRepository.GetAll().AsNoTracking();
            var query = _productRepository.GetAll()
                .AsNoTracking()
                .Where(p => !p.IsDeal)
                .WhereVisibleToBranch(branchStocks, branchId);

            if (!isRestaurant)
            {
                query = query.Where(p => (p.Barcode == null || !p.Barcode.StartsWith("GROCERY-")) && p.Name != "Grocery");
            }

            var products = await query
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Barcode,
                    CategoryName = p.Category != null ? p.Category.Name : null
                })
                .OrderBy(p => p.Name)
                .ToListAsync();

            if (isRestaurant)
            {
                products = products
                    .Where(p => PermanentGrocery.IsInventoryProduct(p.Barcode, p.Name, p.CategoryName))
                    .ToList();
            }

            var productIds = products.Select(p => p.Id).ToList();
            var quantityMap = await LoadBranchQuantitiesAsync(branchId, productIds);

            return products.Select(p => new StockCountSheetItemDto
            {
                ProductId = p.Id,
                ProductName = p.Name,
                Barcode = p.Barcode,
                CurrentQuantity = quantityMap.TryGetValue(p.Id, out var qty) ? qty : 0
            }).ToList();
        }

        private async Task<Dictionary<int, decimal>> LoadBranchQuantitiesAsync(int branchId, List<int> productIds)
        {
            if (productIds == null || productIds.Count == 0)
            {
                return new Dictionary<int, decimal>();
            }

            var rows = await _branchStockRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.BranchId == branchId && productIds.Contains(x.ProductId))
                .Select(x => new { x.ProductId, x.Quantity })
                .ToListAsync();

            return rows
                .GroupBy(x => x.ProductId)
                .ToDictionary(g => g.Key, g => g.First().Quantity);
        }

        private async Task<StockAdjustmentDto> MapAsync(StockAdjustment entity)
        {
            var dto = new StockAdjustmentDto
            {
                Id = entity.Id,
                AdjustmentDate = entity.AdjustmentDate,
                Reason = entity.Reason,
                ReferenceNo = entity.ReferenceNo,
                Notes = entity.Notes,
                Lines = new List<StockAdjustmentLineDto>()
            };

            if (entity.Lines == null)
            {
                return dto;
            }

            foreach (var line in entity.Lines)
            {
                var product = await _productRepository.FirstOrDefaultAsync(line.ProductId);
                dto.Lines.Add(new StockAdjustmentLineDto
                {
                    Id = line.Id,
                    StockAdjustmentId = line.StockAdjustmentId,
                    ProductId = line.ProductId,
                    ProductName = product?.Name,
                    QuantityChange = line.QuantityChange
                });
            }

            return dto;
        }
    }
}
