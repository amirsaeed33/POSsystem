using System;
using System.ComponentModel.DataAnnotations;
using Abp.Application.Services.Dto;
using SmartPos.Branches;

namespace SmartPos.Branches.Dto
{
    public class BranchDto : EntityDto
    {
        public DateTime CreationTime { get; set; }

        [Required]
        [StringLength(Branch.MaxNameLength)]
        public string Name { get; set; }

        [Required]
        [StringLength(Branch.MaxCodeLength)]
        public string Code { get; set; }

        /// <summary>FK to LookUp (BranchStatus).</summary>
        public int StatusId { get; set; }

        /// <summary>LookUp.Name (Pending / Approved / Rejected).</summary>
        public string Status { get; set; }

        /// <summary>LookUp.DisplayName.</summary>
        public string StatusDisplayName { get; set; }

        public int? TenantId { get; set; }

        public string TenancyName { get; set; }

        public bool IsActive { get; set; }

        [StringLength(Branch.MaxImagePathLength)]
        public string ImagePath { get; set; }

        public string ImageBase64 { get; set; }

        [StringLength(Branch.MaxAddressLength)]
        public string InvoiceAddress { get; set; }

        [StringLength(Branch.MaxDateFormatLength)]
        public string DateFormat { get; set; } = "dd/MM/yyyy";

        [StringLength(Branch.MaxCurrencyFormatLength)]
        public string CurrencyFormat { get; set; } = "PKR";

        [EmailAddress]
        [StringLength(Branch.MaxEmailLength)]
        public string InvoiceContactEmail { get; set; }

        [StringLength(Branch.MaxPhoneLength)]
        public string InvoiceContactPhone { get; set; }

        [StringLength(Branch.MaxTaxNumberLength)]
        public string TaxNumber { get; set; }

        [StringLength(Branch.MaxWebsiteLength)]
        public string Website { get; set; }

        /// <summary>Custom storefront hostname without protocol (e.g. almeezanfoods.com).</summary>
        [StringLength(Branch.MaxCustomDomainLength)]
        public string CustomDomain { get; set; }

        /// <summary>Public brand title used for SEO on the custom-domain storefront.</summary>
        [StringLength(Branch.MaxStorefrontTitleLength)]
        public string StorefrontTitle { get; set; }

        [StringLength(Branch.MaxWebsiteLength)]
        public string FacebookUrl { get; set; }

        [StringLength(Branch.MaxWebsiteLength)]
        public string InstagramUrl { get; set; }

        [StringLength(Branch.MaxWebsiteLength)]
        public string YoutubeUrl { get; set; }

        [StringLength(Branch.MaxInvoiceFooterLength)]
        public string InvoiceFooter { get; set; }

        [StringLength(Branch.MaxSoftwareDeveloperNameLength)]
        public string SoftwareDeveloperName { get; set; }

        [StringLength(Branch.MaxSoftwareDeveloperPhoneLength)]
        public string SoftwareDeveloperPhone { get; set; }

        [StringLength(Branch.MaxCustomerFeedbackNameLength)]
        public string CustomerFeedbackName { get; set; }

        [StringLength(Branch.MaxCustomerFeedbackRoleLength)]
        public string CustomerFeedbackRole { get; set; }

        [StringLength(Branch.MaxCustomerFeedbackCityLength)]
        public string CustomerFeedbackCity { get; set; }

        [StringLength(Branch.MaxCustomerFeedbackCommentLength)]
        public string CustomerFeedbackComment { get; set; }

        [Range(0, 5)]
        public int CustomerFeedbackRating { get; set; }

        public bool ShowCustomerFeedback { get; set; }

        [Range(0, 100)]
        public decimal TaxPercent { get; set; }

        [Range(0, 100)]
        public decimal DiscountPercent { get; set; }

        [Range(0, double.MaxValue)]
        public decimal DiscountAmount { get; set; }

        public BusinessType BusinessType { get; set; } = BusinessType.Retail;

        /// <summary>When true, this retail branch can sell without purchase/stock quantity.</summary>
        public bool AllowSaleWithoutStock { get; set; }

        [Range(0, 100)]
        public decimal ServiceChargePercent { get; set; }

        public bool AutoAssignWaiterToTables { get; set; } = true;

        public double? Latitude { get; set; }

        public double? Longitude { get; set; }

        /// <summary>Auto attendance check-in radius in feet. Default 200.</summary>
        [Range(1, 100000)]
        public int AttendanceAutoCheckInRadiusFeet { get; set; } = Branch.DefaultAttendanceAutoCheckInRadiusFeet;

        /// <summary>
        /// Host-only transfer flag: when selecting Approved on update, skip email and activate immediately.
        /// Not persisted.
        /// </summary>
        public bool ActivateWithoutEmail { get; set; }
    }
}
