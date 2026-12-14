using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using SmartPos.Branches.Dto;

namespace SmartPos.Branches
{
    public interface IBranchAppService : IAsyncCrudAppService<BranchDto, int, PagedBranchResultRequestDto, CreateBranchDto, BranchDto>
    {
        /// <summary>Anonymous: branch testimonials for the public product landing page.</summary>
        [AbpAllowAnonymous]
        Task<List<BranchPublicFeedbackDto>> GetPublicFeedbacksAsync();

        Task<ListResultDto<BranchDto>> GetLookupAsync();

        /// <summary>
        /// Branch header for printed invoices (logo, address, contacts).
        /// Prefers <paramref name="branchId"/>, then request branch header, then user's branch.
        /// </summary>
        Task<BranchDto> GetInvoiceInfoAsync(int? branchId = null);

        /// <summary>Host-only: pending tenant branches awaiting approval.</summary>
        Task<ListResultDto<BranchDto>> GetPendingApprovalsAsync();

        /// <summary>Host-only: set status to Rejected / Pending, or approve (email link or immediate activate).</summary>
        Task<BranchDto> ChangeStatusAsync(ChangeBranchStatusDto input);

        /// <summary>Host-only: email activation link; status stays Pending until the link is opened.</summary>
        Task<BranchDto> RequestBranchActivationAsync(EntityDto<int> input);

        /// <summary>Host-only: seed catalog and mark Approved/Active without sending an activation email.</summary>
        Task<BranchDto> ActivateBranchWithoutEmailAsync(EntityDto<int> input);

        /// <summary>Public: activate a branch via emailed one-time token.</summary>
        Task<ActivateBranchResultDto> ActivateBranchAsync(ActivateBranchInput input);
    }
}
