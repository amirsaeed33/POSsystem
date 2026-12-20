using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Runtime.Caching;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Abp.Extensions;
using Abp.Linq.Extensions;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SmartPos.Authorization;
using SmartPos.Authorization.Roles;
using SmartPos.Authorization.Users;
using SmartPos.Branches.Dto;
using SmartPos.Emailing;
using SmartPos.HostCatalog;
using SmartPos.Inventory;
using SmartPos.Lookups;
using SmartPos.MultiTenancy;
using SmartPos.Categories;
using SmartPos.Orders;
using SmartPos.Products;
using SmartPos.Caching;

namespace SmartPos.Branches
{
    [AbpAuthorize]
    public class BranchAppService : AsyncCrudAppService<Branch, BranchDto, int, PagedBranchResultRequestDto, CreateBranchDto, BranchDto>, IBranchAppService
    {
        private const string CacheName = "BranchLookupCache";
        public UserManager UserManager { get; set; }

        private readonly IRepository<Product> _productRepository;
        private readonly IBranchStockManager _branchStockManager;
        private readonly IRepository<Tenant> _tenantRepository;
        private readonly IRepository<LookUp> _lookUpRepository;
        private readonly IRepository<EmailTemplate> _emailTemplateRepository;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IRepository<OnlineOrderHeroSlide> _heroSlideRepository;
        private readonly BranchStatusLookup _branchStatusLookup;
        private readonly ISmtpMailSender _smtpMailSender;
        private readonly IConfiguration _configuration;
        private readonly BranchCatalogSeedService _branchCatalogSeedService;
        private readonly ICacheManager _cacheManager;
        private readonly IBranchContext _branchContext;
        private readonly IBranchAccessChecker _branchAccessChecker;

        public BranchAppService(
            IRepository<Branch> repository,
            IRepository<Product> productRepository,
            IBranchStockManager branchStockManager,
            IRepository<Tenant> tenantRepository,
            IRepository<LookUp> lookUpRepository,
            IRepository<EmailTemplate> emailTemplateRepository,
            IRepository<Category> categoryRepository,
            IRepository<OnlineOrderHeroSlide> heroSlideRepository,
            BranchStatusLookup branchStatusLookup,
            ISmtpMailSender smtpMailSender,
            IConfiguration configuration,
            BranchCatalogSeedService branchCatalogSeedService,
            ICacheManager cacheManager,
            IBranchContext branchContext,
            IBranchAccessChecker branchAccessChecker)
            : base(repository)
        {
            _productRepository = productRepository;
            _branchStockManager = branchStockManager;
            _tenantRepository = tenantRepository;
            _lookUpRepository = lookUpRepository;
            _emailTemplateRepository = emailTemplateRepository;
            _categoryRepository = categoryRepository;
            _heroSlideRepository = heroSlideRepository;
            _branchStatusLookup = branchStatusLookup;
            _smtpMailSender = smtpMailSender;
            _configuration = configuration;
            _branchCatalogSeedService = branchCatalogSeedService;
            _cacheManager = cacheManager;
            _branchContext = branchContext;
            _branchAccessChecker = branchAccessChecker;
            CreatePermissionName = PermissionNames.Pages_Branches_Create;
            UpdatePermissionName = PermissionNames.Pages_Branches_Edit;
            DeletePermissionName = PermissionNames.Pages_Branches_Delete;
            GetPermissionName = PermissionNames.Pages_Branches;
            GetAllPermissionName = PermissionNames.Pages_Branches;
        }

        [AbpAuthorize(PermissionNames.Pages_Branches)]
        public override async Task<BranchDto> CreateAsync(CreateBranchDto input)
        {
            CheckCreatePermission();

            if (!AbpSession.TenantId.HasValue)
            {
                throw new UserFriendlyException(
                    "Host administrators cannot create locations. Each business creates its own locations.");
            }

            NormalizeCreateInput(input);

            var branch = ObjectMapper.Map<Branch>(input);
            branch.DateFormat = string.IsNullOrWhiteSpace(input.DateFormat) ? "dd/MM/yyyy" : input.DateFormat.Trim();
            branch.CurrencyFormat = string.IsNullOrWhiteSpace(input.CurrencyFormat) ? "PKR" : input.CurrencyFormat.Trim();
            branch.BusinessType = input.BusinessType;
            branch.AllowSaleWithoutStock = input.BusinessType != BusinessType.Restaurant && input.AllowSaleWithoutStock;
            branch.ServiceChargePercent = Math.Max(0, input.ServiceChargePercent);
            branch.AutoAssignWaiterToTables = input.AutoAssignWaiterToTables;
            branch.TenantId = AbpSession.TenantId;
            // Tenant/branch admins cannot set developer branding on create — keep entity defaults.
            branch.SoftwareDeveloperName = new Branch().SoftwareDeveloperName;
            branch.SoftwareDeveloperPhone = new Branch().SoftwareDeveloperPhone;
            // New branches always start as Pending until host admin approves.
            branch.StatusId = await _branchStatusLookup.GetIdAsync(BranchStatuses.Pending);
            branch.ImagePath = BranchImageStore.SaveBase64Image(input.ImageBase64);
            branch.Latitude = input.Latitude;
            branch.Longitude = input.Longitude;
            branch.AttendanceAutoCheckInRadiusFeet = input.AttendanceAutoCheckInRadiusFeet > 0
                ? input.AttendanceAutoCheckInRadiusFeet
                : Branch.DefaultAttendanceAutoCheckInRadiusFeet;

            await Repository.InsertAsync(branch);
            await CurrentUnitOfWork.SaveChangesAsync();

            if (!AbpSession.UserId.HasValue)
            {
                throw new UserFriendlyException("User session is required to create a branch seed request.");
            }

            if (input.CompanyTypeId > 0 && input.HostCatalogItemIds != null && input.HostCatalogItemIds.Count > 0)
            {
                await _branchCatalogSeedService.CreateRequestAsync(
                    branch,
                    input.CompanyTypeId,
                    input.HostCatalogItemIds,
                    AbpSession.UserId.Value);

                await _branchCatalogSeedService.ApproveAndCopyAsync(branch, AbpSession.UserId);
            }

            await SeedSharedProductsAsync(branch.Id);

            if (branch.BusinessType == BusinessType.Restaurant)
            {
                await EnsurePermanentGroceryCategoryAsync(branch);
                await EnsureDefaultHeroSlidesAsync(branch);
            }

            // First branch after signup: bind the creating user so session/context have a location.
            var currentUser = await UserManager.GetUserByIdAsync(AbpSession.UserId.Value);
            if (currentUser.BranchId == null)
            {
                currentUser.BranchId = branch.Id;
                await UserManager.UpdateAsync(currentUser);
            }

            await ClearLookupCacheAsync();
            return await GetAsync(new EntityDto<int>(branch.Id));
        }

        [AbpAuthorize(PermissionNames.Pages_Branches)]
        public override async Task<BranchDto> UpdateAsync(BranchDto input)
        {
            CheckUpdatePermission();

            var branch = await GetEntityByIdAsync(input.Id);

            branch.Name = input.Name;
            branch.Code = input.Code;
            branch.IsActive = input.IsActive;
            branch.InvoiceAddress = input.InvoiceAddress;
            branch.InvoiceContactEmail = input.InvoiceContactEmail;
            branch.InvoiceContactPhone = input.InvoiceContactPhone;
            branch.TaxNumber = input.TaxNumber;
            branch.Website = input.Website;
            branch.FacebookUrl = input.FacebookUrl;
            branch.InstagramUrl = input.InstagramUrl;
            branch.YoutubeUrl = input.YoutubeUrl;
            branch.InvoiceFooter = input.InvoiceFooter;
            branch.CustomerFeedbackName = NullIfWhiteSpace(input.CustomerFeedbackName);
            branch.CustomerFeedbackRole = NullIfWhiteSpace(input.CustomerFeedbackRole);
            branch.CustomerFeedbackCity = NullIfWhiteSpace(input.CustomerFeedbackCity);
            branch.CustomerFeedbackComment = NullIfWhiteSpace(input.CustomerFeedbackComment);
            branch.CustomerFeedbackRating = Math.Max(0, Math.Min(5, input.CustomerFeedbackRating));
            branch.ShowCustomerFeedback = input.ShowCustomerFeedback;
            // Software developer branding is host/super-admin only (not branch/tenant admin).
            if (AbpSession.TenantId == null)
            {
                branch.SoftwareDeveloperName = input.SoftwareDeveloperName;
                branch.SoftwareDeveloperPhone = input.SoftwareDeveloperPhone;
            }
            branch.TaxPercent = Math.Max(0, input.TaxPercent);
            branch.DiscountPercent = Math.Max(0, input.DiscountPercent);
            branch.DiscountAmount = Math.Max(0, input.DiscountAmount);
            branch.BusinessType = input.BusinessType;
            branch.AllowSaleWithoutStock = input.BusinessType != BusinessType.Restaurant && input.AllowSaleWithoutStock;
            branch.ServiceChargePercent = Math.Max(0, input.ServiceChargePercent);
            branch.AutoAssignWaiterToTables = input.AutoAssignWaiterToTables;
            branch.DateFormat = string.IsNullOrWhiteSpace(input.DateFormat) ? "dd/MM/yyyy" : input.DateFormat.Trim();
            branch.CurrencyFormat = string.IsNullOrWhiteSpace(input.CurrencyFormat) ? "PKR" : input.CurrencyFormat.Trim();
            branch.Latitude = input.Latitude;
            branch.Longitude = input.Longitude;
            branch.AttendanceAutoCheckInRadiusFeet = input.AttendanceAutoCheckInRadiusFeet > 0
                ? input.AttendanceAutoCheckInRadiusFeet
                : Branch.DefaultAttendanceAutoCheckInRadiusFeet;

            // Custom domain storefront mapping is host-admin only.
            string previousDomain = branch.CustomDomain;
            if (AbpSession.TenantId == null)
            {
                await ApplyCustomDomainAsync(branch, input.CustomDomain, input.StorefrontTitle);
            }

            // Only host admin with approve permission may change StatusId.
            // Selecting Approved either emails a link (Pending until opened) or activates immediately.
            var sendActivationEmail = false;
            var activateWithoutEmail = false;
            if (AbpSession.TenantId == null
                && input.StatusId > 0
                && input.StatusId != branch.StatusId
                && await PermissionChecker.IsGrantedAsync(PermissionNames.Pages_Branches_Approve))
            {
                var status = await _branchStatusLookup.GetAsync(input.StatusId);
                if (BranchStatuses.IsApproved(status.Name))
                {
                    if (input.ActivateWithoutEmail)
                    {
                        activateWithoutEmail = true;
                    }
                    else
                    {
                        sendActivationEmail = true;
                    }
                }
                else
                {
                    branch.StatusId = status.Id;
                    if (string.Equals(status.Name, BranchStatuses.Rejected, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(status.Name, BranchStatuses.Pending, StringComparison.OrdinalIgnoreCase))
                    {
                        ClearActivationToken(branch);
                    }
                }
            }

            if (BranchImageStore.IsNewImagePayload(input.ImageBase64))
            {
                BranchImageStore.DeleteIfExists(branch.ImagePath);
                branch.ImagePath = BranchImageStore.SaveBase64Image(input.ImageBase64);
            }
            else if (string.IsNullOrWhiteSpace(input.ImageBase64) && string.IsNullOrWhiteSpace(input.ImagePath))
            {
                BranchImageStore.DeleteIfExists(branch.ImagePath);
                branch.ImagePath = null;
            }

            await CurrentUnitOfWork.SaveChangesAsync();

            if (AbpSession.TenantId == null)
            {
                SyncStorefrontDomainRegistry(previousDomain, branch.CustomDomain);
            }

            if (branch.BusinessType == BusinessType.Restaurant)
            {
                await EnsurePermanentGroceryCategoryAsync(branch);
                await EnsureDefaultHeroSlidesAsync(branch);
            }

            if (activateWithoutEmail)
            {
                return await ActivateBranchWithoutEmailAsync(new EntityDto<int>(branch.Id));
            }

            if (sendActivationEmail)
            {
                await _branchCatalogSeedService.ApproveAndCopyAsync(branch, AbpSession.UserId);
                await SendBranchActivationEmailAsync(branch);
            }
            else if (AbpSession.TenantId == null
                     && input.StatusId > 0
                     && await PermissionChecker.IsGrantedAsync(PermissionNames.Pages_Branches_Approve))
            {
                var status = await _branchStatusLookup.GetAsync(input.StatusId);
                if (string.Equals(status.Name, BranchStatuses.Rejected, StringComparison.OrdinalIgnoreCase))
                {
                    await _branchCatalogSeedService.RejectAsync(branch.Id, AbpSession.UserId);
                }
            }

            await ClearLookupCacheAsync();
            return await GetAsync(new EntityDto<int>(branch.Id));
        }

        [AbpAuthorize(PermissionNames.Pages_Branches)]
        public override async Task DeleteAsync(EntityDto<int> input)
        {
            CheckDeletePermission();

            var branch = await GetEntityByIdAsync(input.Id);
            var removedDomain = branch.CustomDomain;
            BranchImageStore.DeleteIfExists(branch.ImagePath);
            await Repository.DeleteAsync(branch);
            if (!string.IsNullOrWhiteSpace(removedDomain))
            {
                StorefrontDomainRegistry.Remove(removedDomain);
            }
            await ClearLookupCacheAsync();
        }

        [AbpAuthorize(PermissionNames.Pages_Branches)]
        public override async Task<BranchDto> GetAsync(EntityDto<int> input)
        {
            BranchDto dto;
            if (AbpSession.TenantId == null)
            {
                using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant))
                {
                    var entity = await Repository.GetAsync(input.Id);
                    dto = MapToEntityDto(entity);
                }
            }
            else
            {
                dto = await base.GetAsync(input);
            }

            await FillStatusNamesAsync(new[] { dto });
            return dto;
        }

        protected override async Task<Branch> GetEntityByIdAsync(int id)
        {
            if (AbpSession.TenantId == null)
            {
                using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant))
                {
                    return await Repository.GetAsync(id);
                }
            }

            return await base.GetEntityByIdAsync(id);
        }

        /// <summary>
        /// Host admin sees every business location; tenant users see only their own.
        /// </summary>
        [AbpAuthorize(PermissionNames.Pages_Branches)]
        public override async Task<PagedResultDto<BranchDto>> GetAllAsync(PagedBranchResultRequestDto input)
        {
            CheckGetAllPermission();

            PagedResultDto<BranchDto> result;
            if (await CanBrowseAllLocationsAsync())
            {
                using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant))
                {
                    var query = CreateFilteredQuery(input).Where(x => x.TenantId != null);
                    var totalCount = await AsyncQueryableExecuter.CountAsync(query);
                    query = ApplySorting(query, input);
                    query = ApplyPaging(query, input);
                    var entities = await AsyncQueryableExecuter.ToListAsync(query);
                    result = new PagedResultDto<BranchDto>(
                        totalCount,
                        entities.Select(MapToEntityDto).ToList());
                    await FillTenancyNamesAsync(result.Items);
                }
            }
            else if (AbpSession.TenantId.HasValue)
            {
                result = await base.GetAllAsync(input);
            }
            else
            {
                using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant))
                {
                    result = await base.GetAllAsync(input);
                    await FillTenancyNamesAsync(result.Items);
                }
            }

            await FillStatusNamesAsync(result.Items);
            return result;
        }

        public async Task<ListResultDto<BranchDto>> GetLookupAsync()
        {
            var canBrowseAll = await CanBrowseAllLocationsAsync();
            var tenantId = AbpSession.TenantId ?? 0;
            var userId = AbpSession.UserId ?? 0;
            var cacheKey = $"Tenant_{tenantId}_User_{userId}_BrowseAll_{canBrowseAll}";

            var cache = _cacheManager.GetCache<string, ListResultDto<BranchDto>>(CacheName);
            return await cache.GetAsync(cacheKey, async (key) =>
            {
                // Host admin: every business location across tenants.
                if (canBrowseAll)
                {
                    using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant))
                    {
                        var allLocations = await Repository.GetAll()
                            .Where(x => x.IsActive && x.TenantId != null)
                            .OrderBy(x => x.Name)
                            .ToListAsync();
                        var allDtos = ObjectMapper.Map<List<BranchDto>>(allLocations);
                        for (var i = 0; i < allLocations.Count; i++)
                        {
                            allDtos[i].TenantId = allLocations[i].TenantId;
                        }
                        await FillTenancyNamesAsync(allDtos);
                        await FillStatusNamesAsync(allDtos);
                        return new ListResultDto<BranchDto>(allDtos);
                    }
                }

                IQueryable<Branch> query = Repository.GetAll().Where(x => x.IsActive);

                if (!await CanSwitchTenantLocationsAsync())
                {
                    if (!AbpSession.UserId.HasValue)
                    {
                        return new ListResultDto<BranchDto>(new List<BranchDto>());
                    }

                    var currentUser = await UserManager.GetUserByIdAsync(AbpSession.UserId.Value);
                    if (!currentUser.BranchId.HasValue)
                    {
                        return new ListResultDto<BranchDto>(new List<BranchDto>());
                    }

                    query = query.Where(x => x.Id == currentUser.BranchId.Value);
                }

                var branches = await query.OrderBy(x => x.Name).ToListAsync();
                var dtos = ObjectMapper.Map<List<BranchDto>>(branches);
                for (var i = 0; i < branches.Count; i++)
                {
                    dtos[i].TenantId = branches[i].TenantId;
                }
                await FillStatusNamesAsync(dtos);
                return new ListResultDto<BranchDto>(dtos);
            });
        }

        private async Task ClearLookupCacheAsync()
        {
            await _cacheManager.GetCache(CacheName).ClearAsync();
            await SmartPosAppCaches.ClearAsync(_cacheManager, SmartPosAppCaches.OnlineStoreHeader);
        }

        public async Task<BranchDto> GetInvoiceInfoAsync(int? branchId = null)
        {
            int? resolvedBranchId = branchId.HasValue && branchId.Value > 0
                ? branchId.Value
                : _branchContext?.BranchId;

            if ((!resolvedBranchId.HasValue || resolvedBranchId.Value <= 0) && AbpSession.UserId.HasValue)
            {
                var currentUser = await UserManager.FindByIdAsync(AbpSession.UserId.Value.ToString());
                if (currentUser?.BranchId != null && currentUser.BranchId.Value > 0)
                {
                    resolvedBranchId = currentUser.BranchId.Value;
                }
            }

            Branch branch = null;

            if (resolvedBranchId.HasValue && resolvedBranchId.Value > 0)
            {
                await _branchAccessChecker.EnsureCanAccessBranchAsync(resolvedBranchId.Value);

                using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant, AbpDataFilters.MustHaveTenant))
                {
                    branch = await Repository.FirstOrDefaultAsync(resolvedBranchId.Value);
                }
            }

            if (branch == null)
            {
                branch = await Repository.GetAll()
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.Id)
                    .FirstOrDefaultAsync();
            }

            if (branch == null)
            {
                return null;
            }

            var dto = ObjectMapper.Map<BranchDto>(branch);
            await FillStatusNamesAsync(new[] { dto });
            return dto;
        }

        [AbpAuthorize(PermissionNames.Pages_Branches, PermissionNames.Pages_Branches_Approve)]
        public async Task<ListResultDto<BranchDto>> GetPendingApprovalsAsync()
        {
            var pendingStatusId = await _branchStatusLookup.GetIdAsync(BranchStatuses.Pending);

            if (AbpSession.TenantId.HasValue)
            {
                var tenantId = AbpSession.TenantId.Value;
                var branches = await Repository.GetAll()
                    .Where(x => x.TenantId == tenantId && x.StatusId == pendingStatusId)
                    .OrderByDescending(x => x.CreationTime)
                    .ToListAsync();

                var dtos = ObjectMapper.Map<List<BranchDto>>(branches);
                await FillTenancyNamesAsync(dtos);
                await FillStatusNamesAsync(dtos);
                return new ListResultDto<BranchDto>(dtos);
            }

            using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant))
            {
                var branches = await Repository.GetAll()
                    .Where(x => x.TenantId != null && x.StatusId == pendingStatusId)
                    .OrderByDescending(x => x.CreationTime)
                    .ToListAsync();

                var dtos = ObjectMapper.Map<List<BranchDto>>(branches);
                await FillTenancyNamesAsync(dtos);
                await FillStatusNamesAsync(dtos);
                return new ListResultDto<BranchDto>(dtos);
            }
        }

        [AbpAuthorize(PermissionNames.Pages_Branches_Approve)]
        public async Task<BranchDto> ChangeStatusAsync(ChangeBranchStatusDto input)
        {
            var status = await _branchStatusLookup.GetAsync(input.StatusId);

            // Approved: either email activation link, or activate immediately without email.
            if (BranchStatuses.IsApproved(status.Name))
            {
                if (input.ActivateWithoutEmail)
                {
                    return await ActivateBranchWithoutEmailAsync(new EntityDto<int>(input.Id));
                }

                return await RequestBranchActivationAsync(new EntityDto<int>(input.Id));
            }

            using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant))
            {
                var branch = await Repository.GetAll()
                    .FirstOrDefaultAsync(x => x.Id == input.Id);

                if (branch == null)
                {
                    throw new UserFriendlyException("Branch not found.");
                }

                if (!branch.TenantId.HasValue)
                {
                    throw new UserFriendlyException("Host branches do not require approval.");
                }

                branch.StatusId = status.Id;
                ClearActivationToken(branch);
                await CurrentUnitOfWork.SaveChangesAsync();

                if (string.Equals(status.Name, BranchStatuses.Rejected, StringComparison.OrdinalIgnoreCase))
                {
                    await _branchCatalogSeedService.RejectAsync(branch.Id, AbpSession.UserId);
                }

                var dto = ObjectMapper.Map<BranchDto>(branch);
                var tenant = await _tenantRepository.FirstOrDefaultAsync(branch.TenantId.Value);
                dto.TenancyName = tenant?.TenancyName;
                dto.Status = status.Name;
                dto.StatusDisplayName = status.DisplayName;
                return dto;
            }
        }

        [AbpAuthorize(PermissionNames.Pages_Branches_Approve)]
        public async Task<BranchDto> RequestBranchActivationAsync(EntityDto<int> input)
        {
            using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant))
            {
                var branch = await Repository.GetAll()
                    .FirstOrDefaultAsync(x => x.Id == input.Id);

                if (branch == null)
                {
                    throw new UserFriendlyException("Branch not found.");
                }

                // Approve seed request and copy host catalog into branch-owned tables first.
                await _branchCatalogSeedService.ApproveAndCopyAsync(branch, AbpSession.UserId);
                await SendBranchActivationEmailAsync(branch);
                return await GetAsync(new EntityDto<int>(branch.Id));
            }
        }

        /// <summary>
        /// Host admin: copy seed catalog and mark the branch Approved/Active without email confirmation.
        /// </summary>
        [AbpAuthorize(PermissionNames.Pages_Branches_Approve)]
        public async Task<BranchDto> ActivateBranchWithoutEmailAsync(EntityDto<int> input)
        {
            using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant))
            {
                var branch = await Repository.GetAll()
                    .FirstOrDefaultAsync(x => x.Id == input.Id);

                if (branch == null)
                {
                    throw new UserFriendlyException("Branch not found.");
                }

                if (!branch.TenantId.HasValue)
                {
                    throw new UserFriendlyException("Host branches do not require activation.");
                }

                var pendingStatusId = await _branchStatusLookup.GetIdAsync(BranchStatuses.Pending);
                var approvedStatusId = await _branchStatusLookup.GetIdAsync(BranchStatuses.Approved);

                // Already approved+active: idempotent success for host admin retries.
                if (branch.StatusId == approvedStatusId && branch.IsActive)
                {
                    ClearActivationToken(branch);
                    await CurrentUnitOfWork.SaveChangesAsync();
                    return await GetAsync(new EntityDto<int>(branch.Id));
                }

                if (branch.StatusId != pendingStatusId && branch.StatusId != approvedStatusId)
                {
                    throw new UserFriendlyException(
                        "Only pending branches can be activated without email confirmation.");
                }

                await _branchCatalogSeedService.ApproveAndCopyAsync(branch, AbpSession.UserId);

                branch.StatusId = approvedStatusId;
                branch.IsActive = true;
                ClearActivationToken(branch);
                await CurrentUnitOfWork.SaveChangesAsync();
                await ClearLookupCacheAsync();

                return await GetAsync(new EntityDto<int>(branch.Id));
            }
        }

        /// <summary>Public product landing: active branches with showcase feedback enabled.</summary>
        [AbpAllowAnonymous]
        public async Task<List<BranchPublicFeedbackDto>> GetPublicFeedbacksAsync()
        {
            using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant, AbpDataFilters.MustHaveTenant))
            {
                var rows = await Repository.GetAll()
                    .AsNoTracking()
                    .Where(b =>
                        b.IsActive
                        && b.ShowCustomerFeedback
                        && b.CustomerFeedbackComment != null
                        && b.CustomerFeedbackComment != string.Empty
                        && b.CustomerFeedbackName != null
                        && b.CustomerFeedbackName != string.Empty)
                    .OrderBy(b => b.Name)
                    .Take(20)
                    .ToListAsync();

                return rows.Select(b => new BranchPublicFeedbackDto
                {
                    BranchId = b.Id,
                    BranchName = b.Name,
                    Name = b.CustomerFeedbackName,
                    Role = b.CustomerFeedbackRole,
                    Business = b.Name,
                    City = b.CustomerFeedbackCity,
                    Quote = b.CustomerFeedbackComment,
                    Rating = b.CustomerFeedbackRating > 0 ? b.CustomerFeedbackRating : 5,
                }).ToList();
            }
        }

        [AbpAllowAnonymous]
        public async Task<ActivateBranchResultDto> ActivateBranchAsync(ActivateBranchInput input)
        {
            var token = (input?.Token ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new UserFriendlyException("Activation token is required.");
            }

            var tokenHash = BranchActivationToken.Hash(token);
            var now = DateTime.UtcNow;

            using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant))
            {
                var branch = await Repository.GetAll()
                    .FirstOrDefaultAsync(x =>
                        x.ActivationTokenHash != null
                        && x.ActivationTokenHash == tokenHash);

                if (branch == null
                    || string.IsNullOrEmpty(branch.ActivationTokenHash)
                    || !BranchActivationToken.FixedTimeEquals(branch.ActivationTokenHash, tokenHash))
                {
                    throw new UserFriendlyException("Invalid or expired activation link.");
                }

                if (!branch.ActivationTokenExpiresAt.HasValue
                    || branch.ActivationTokenExpiresAt.Value < now)
                {
                    ClearActivationToken(branch);
                    await CurrentUnitOfWork.SaveChangesAsync();
                    throw new UserFriendlyException("This activation link has expired. Ask the host admin to send a new one.");
                }

                if (!branch.TenantId.HasValue)
                {
                    throw new UserFriendlyException("Host branches do not require activation.");
                }

                var approvedStatusId = await _branchStatusLookup.GetIdAsync(BranchStatuses.Approved);
                branch.StatusId = approvedStatusId;
                branch.IsActive = true;
                ClearActivationToken(branch);
                await CurrentUnitOfWork.SaveChangesAsync();
                await ClearLookupCacheAsync();

                var tenant = await _tenantRepository.FirstOrDefaultAsync(branch.TenantId.Value);
                return new ActivateBranchResultDto
                {
                    BranchName = branch.Name,
                    TenancyName = tenant?.TenancyName,
                    TenantName = !string.IsNullOrWhiteSpace(tenant?.Name)
                        ? tenant.Name
                        : tenant?.TenancyName
                };
            }
        }

        protected override IQueryable<Branch> CreateFilteredQuery(PagedBranchResultRequestDto input)
        {
            return Repository.GetAll()
                .WhereIf(!input.Keyword.IsNullOrWhiteSpace(),
                    x => x.Name.Contains(input.Keyword)
                         || x.Code.Contains(input.Keyword)
                         || (x.InvoiceAddress != null && x.InvoiceAddress.Contains(input.Keyword))
                         || (x.InvoiceContactEmail != null && x.InvoiceContactEmail.Contains(input.Keyword))
                         || (x.InvoiceContactPhone != null && x.InvoiceContactPhone.Contains(input.Keyword))
                         || (x.TaxNumber != null && x.TaxNumber.Contains(input.Keyword)))
                .WhereIf(input.StatusId.HasValue, x => x.StatusId == input.StatusId.Value);
        }

        protected override BranchDto MapToEntityDto(Branch entity)
        {
            var dto = base.MapToEntityDto(entity);
            dto.TenantId = entity.TenantId;
            dto.StatusId = entity.StatusId;
            return dto;
        }

        private async Task<bool> CanSwitchTenantLocationsAsync()
        {
            if (await PermissionChecker.IsGrantedAsync(PermissionNames.Pages_Branches))
            {
                return true;
            }

            if (!AbpSession.UserId.HasValue)
            {
                return false;
            }

            var user = await UserManager.GetUserByIdAsync(AbpSession.UserId.Value);
            return user != null
                && await UserManager.IsInRoleAsync(user, StaticRoleNames.Tenants.Admin);
        }

        private async Task<bool> CanBrowseAllLocationsAsync()
        {
            if (await PermissionChecker.IsGrantedAsync(PermissionNames.Pages_Branches_Approve)
                || await PermissionChecker.IsGrantedAsync(PermissionNames.Pages_Tenants))
            {
                return true;
            }

            // Host user with a location cookie still needs the full location list.
            // Host-only permissions may not apply once Abp.TenantId is set.
            if (AbpSession.UserId.HasValue)
            {
                var user = await UserManager.GetUserByIdAsync(AbpSession.UserId.Value);
                if (user != null && !user.TenantId.HasValue)
                {
                    return true;
                }
            }

            return false;
        }

        private async Task FillTenancyNamesAsync(IReadOnlyList<BranchDto> branches)
        {
            if (branches == null || branches.Count == 0)
            {
                return;
            }

            var tenantIds = branches
                .Where(x => x.TenantId.HasValue)
                .Select(x => x.TenantId.Value)
                .Distinct()
                .ToList();

            if (tenantIds.Count == 0)
            {
                return;
            }

            var tenants = await _tenantRepository.GetAll()
                .Where(t => tenantIds.Contains(t.Id))
                .ToDictionaryAsync(t => t.Id, t => t.TenancyName);

            foreach (var dto in branches)
            {
                if (dto.TenantId.HasValue && tenants.TryGetValue(dto.TenantId.Value, out var tenancyName))
                {
                    dto.TenancyName = tenancyName;
                }
            }
        }

        private async Task FillStatusNamesAsync(IReadOnlyList<BranchDto> branches)
        {
            if (branches == null || branches.Count == 0)
            {
                return;
            }

            var statusIds = branches.Select(x => x.StatusId).Where(x => x > 0).Distinct().ToList();
            if (statusIds.Count == 0)
            {
                return;
            }

            Dictionary<int, LookUp> statuses;
            using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant))
            {
                statuses = await _lookUpRepository.GetAll()
                    .Where(x => statusIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id);
            }

            foreach (var dto in branches)
            {
                if (statuses.TryGetValue(dto.StatusId, out var lookUp))
                {
                    dto.Status = lookUp.Name;
                    dto.StatusDisplayName = lookUp.DisplayName;
                }
            }
        }

        private async Task SendBranchActivationEmailAsync(Branch branch)
        {
            if (branch == null)
            {
                throw new UserFriendlyException("Branch not found.");
            }

            if (!branch.TenantId.HasValue)
            {
                throw new UserFriendlyException("Host branches do not require approval.");
            }

            if (string.IsNullOrWhiteSpace(branch.InvoiceContactEmail))
            {
                throw new UserFriendlyException(
                    "Branch invoice contact email is required before sending the activation link.");
            }

            var pendingStatusId = await _branchStatusLookup.GetIdAsync(BranchStatuses.Pending);
            if (branch.StatusId != pendingStatusId)
            {
                throw new UserFriendlyException(
                    "Only pending branches can receive an activation email.");
            }

            var tenant = await _tenantRepository.FirstOrDefaultAsync(branch.TenantId.Value);
            if (tenant == null)
            {
                throw new UserFriendlyException("Tenant not found for this branch.");
            }

            var expirationHours = GetActivationExpirationHours();
            var plainToken = BranchActivationToken.CreatePlainToken();
            branch.ActivationTokenHash = BranchActivationToken.Hash(plainToken);
            branch.ActivationTokenExpiresAt = DateTime.UtcNow.AddHours(expirationHours);
            await CurrentUnitOfWork.SaveChangesAsync();

            var tenantName = !string.IsNullOrWhiteSpace(tenant.Name)
                ? tenant.Name
                : tenant.TenancyName;
            var activationLink = BuildActivationLink(plainToken);

            var placeholders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["TenantName"] = tenantName ?? string.Empty,
                ["BranchName"] = branch.Name ?? string.Empty,
                ["ActivationLink"] = activationLink,
                ["AppName"] = "SmartPos",
                ["ExpirationHours"] = expirationHours.ToString()
            };

            try
            {
                var (subject, bodyHtml) = await ResolveBranchActivationTemplateAsync(placeholders);
                await _smtpMailSender.SendAsync(
                    branch.InvoiceContactEmail.Trim(),
                    subject,
                    bodyHtml,
                    isBodyHtml: true);
            }
            catch (Exception ex)
            {
                Logger.Warn($"Could not send branch activation email to '{branch.InvoiceContactEmail}': {ex.Message}");
            }
        }

        private async Task<(string Subject, string BodyHtml)> ResolveBranchActivationTemplateAsync(
            IReadOnlyDictionary<string, string> placeholders)
        {
            EmailTemplate template;
            using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant))
            {
                template = await _emailTemplateRepository.FirstOrDefaultAsync(
                    x => x.Code == EmailTemplateCodes.BranchActivation && x.IsActive && x.TenantId == null);
            }

            var subjectTemplate = template?.Subject ?? "Activate {{BranchName}} for {{TenantName}}";
            var bodyTemplate = !string.IsNullOrWhiteSpace(template?.BodyHtml)
                ? template.BodyHtml
                : EmailTemplateDefaults.BranchActivationBodyHtml();

            return (
                EmailTemplateRenderer.Render(subjectTemplate, placeholders),
                EmailTemplateRenderer.Render(bodyTemplate, placeholders)
            );
        }

        private string BuildActivationLink(string plainToken)
        {
            var clientRoot = (_configuration["App:ClientRootAddress"] ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(clientRoot))
            {
                throw new UserFriendlyException("Client root address is not configured.");
            }

            if (!clientRoot.EndsWith("/"))
            {
                clientRoot += "/";
            }

            return $"{clientRoot}auth/activate-branch?token={Uri.EscapeDataString(plainToken)}";
        }

        private int GetActivationExpirationHours()
        {
            if (int.TryParse(_configuration["App:BranchActivation:ExpirationHours"], out var hours)
                && hours > 0)
            {
                return hours;
            }

            return 72;
        }

        private static void ClearActivationToken(Branch branch)
        {
            branch.ActivationTokenHash = null;
            branch.ActivationTokenExpiresAt = null;
        }

        private static void NormalizeCreateInput(CreateBranchDto input)
        {
            if (input == null)
            {
                return;
            }

            input.Name = input.Name?.Trim();
            input.Code = input.Code?.Trim();
            input.InvoiceAddress = NullIfWhiteSpace(input.InvoiceAddress);
            input.InvoiceContactEmail = NullIfWhiteSpace(input.InvoiceContactEmail);
            input.InvoiceContactPhone = NullIfWhiteSpace(input.InvoiceContactPhone);
            input.TaxNumber = NullIfWhiteSpace(input.TaxNumber);
            input.Website = NullIfWhiteSpace(input.Website);
            input.FacebookUrl = NullIfWhiteSpace(input.FacebookUrl);
            input.InstagramUrl = NullIfWhiteSpace(input.InstagramUrl);
            input.YoutubeUrl = NullIfWhiteSpace(input.YoutubeUrl);
            input.InvoiceFooter = NullIfWhiteSpace(input.InvoiceFooter);
            input.SoftwareDeveloperName = NullIfWhiteSpace(input.SoftwareDeveloperName);
            input.SoftwareDeveloperPhone = NullIfWhiteSpace(input.SoftwareDeveloperPhone);
            input.ImageBase64 = NullIfWhiteSpace(input.ImageBase64);

            if (!string.IsNullOrWhiteSpace(input.InvoiceContactEmail)
                && !input.InvoiceContactEmail.Contains('@'))
            {
                throw new UserFriendlyException("Invoice contact email is not valid.");
            }
        }

        /// <summary>
        /// Normalize and uniquely assign a custom storefront domain on a branch.
        /// Empty clears the mapping.
        /// </summary>
        private async Task ApplyCustomDomainAsync(Branch branch, string customDomain, string storefrontTitle)
        {
            var normalized = StorefrontDomainHelper.Normalize(customDomain);
            branch.StorefrontTitle = NullIfWhiteSpace(storefrontTitle);

            if (string.IsNullOrEmpty(normalized))
            {
                branch.CustomDomain = null;
                return;
            }

            if (StorefrontDomainHelper.IsPlatformHost(normalized))
            {
                throw new UserFriendlyException(
                    "That hostname belongs to the platform. Use the client's own domain (e.g. almeezanfoods.com).");
            }

            using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant, AbpDataFilters.MustHaveTenant))
            {
                var others = await Repository.GetAll()
                    .AsNoTracking()
                    .Where(b => b.Id != branch.Id
                                && b.CustomDomain != null
                                && b.CustomDomain != string.Empty)
                    .Select(b => new { b.Id, b.Name, b.CustomDomain })
                    .ToListAsync();

                var clash = others.FirstOrDefault(b =>
                    StorefrontDomainHelper.HostsMatch(b.CustomDomain, normalized));
                if (clash != null)
                {
                    throw new UserFriendlyException(
                        $"Domain '{normalized}' is already mapped to branch '{clash.Name}'.");
                }
            }

            branch.CustomDomain = normalized;
        }

        private static void SyncStorefrontDomainRegistry(string previousDomain, string newDomain)
        {
            var prev = StorefrontDomainHelper.Normalize(previousDomain);
            var next = StorefrontDomainHelper.Normalize(newDomain);
            if (!string.IsNullOrEmpty(prev)
                && !string.Equals(prev, next, StringComparison.OrdinalIgnoreCase))
            {
                StorefrontDomainRegistry.Remove(prev);
            }

            if (!string.IsNullOrEmpty(next))
            {
                StorefrontDomainRegistry.Upsert(next);
            }
        }

        private static string NullIfWhiteSpace(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private async Task SeedSharedProductsAsync(int branchId)
        {
            // Products stay branch-scoped. Do not copy / share catalog items onto a new branch.
            // Keep a BranchStock row only for the product's owning branch when it was
            // previously auto-shared to every location (legacy seed / "all locations").
            _ = branchId;

            var activeBranchIds = await Repository.GetAll()
                .Where(x => x.IsActive)
                .Select(x => x.Id)
                .ToListAsync();

            if (activeBranchIds.Count <= 1)
            {
                return;
            }

            var products = await _productRepository.GetAll()
                .Where(x => x.BranchId > 0)
                .Select(x => new { x.Id, x.BranchId })
                .ToListAsync();

            foreach (var product in products)
            {
                var assigned = await _branchStockManager.GetAssignedBranchIdsAsync(product.Id);
                if (assigned.Count <= 1)
                {
                    continue;
                }

                // Only unwind fully-shared assignments (every active branch).
                if (!activeBranchIds.All(id => assigned.Contains(id)))
                {
                    continue;
                }

                foreach (var extraBranchId in assigned.Where(id => id != product.BranchId))
                {
                    await _branchStockManager.RemoveAssignmentAsync(extraBranchId, product.Id);
                }
            }
        }

        private async Task EnsurePermanentGroceryCategoryAsync(Branch branch)
        {
            if (branch == null || branch.BusinessType != BusinessType.Restaurant)
            {
                return;
            }

            var existing = await _categoryRepository.FirstOrDefaultAsync(c =>
                c.BranchId == branch.Id
                && c.Name.ToLower() == PermanentGrocery.CategoryName.ToLower());

            if (existing != null)
            {
                if (!existing.IsActive)
                {
                    existing.IsActive = true;
                    await _categoryRepository.UpdateAsync(existing);
                }
                return;
            }

            await _categoryRepository.InsertAsync(new Category
            {
                TenantId = branch.TenantId,
                BranchId = branch.Id,
                Name = PermanentGrocery.CategoryName,
                Description = "Restaurant purchase/inventory ingredients",
                IsActive = true
            });
            await CurrentUnitOfWork.SaveChangesAsync();
        }

        /// <summary>
        /// Intentionally no-op: multi-brand tenants (food, solar, etc.) must not get
        /// generic food hero slides. Upload branch-specific banners in branch settings.
        /// </summary>
        private Task EnsureDefaultHeroSlidesAsync(Branch branch)
        {
            return Task.CompletedTask;
        }
    }
}
