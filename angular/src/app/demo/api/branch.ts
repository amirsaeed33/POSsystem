export const BranchStatuses = {
    Pending: 'Pending',
    Approved: 'Approved',
    Rejected: 'Rejected',
} as const;

export type BranchStatus = (typeof BranchStatuses)[keyof typeof BranchStatuses];

export const BusinessTypes = {
    Retail: 1,
    Restaurant: 2,
} as const;

export type BusinessType = (typeof BusinessTypes)[keyof typeof BusinessTypes];

export interface BranchDto {
    id: number;
    name: string;
    code: string;
    statusId: number;
    /** LookUp.Name */
    status: string;
    statusDisplayName?: string;
    creationTime?: string;
    tenantId?: number | null;
    tenancyName?: string;
    isActive: boolean;
    imagePath?: string;
    imageBase64?: string;
    invoiceAddress?: string;
    invoiceContactEmail?: string;
    invoiceContactPhone?: string;
    taxNumber?: string;
    website?: string;
    /** Custom storefront hostname without protocol (e.g. almeezanfoods.com). */
    customDomain?: string;
    /** Public brand title for SEO on the custom-domain storefront. */
    storefrontTitle?: string;
    facebookUrl?: string;
    instagramUrl?: string;
    youtubeUrl?: string;
    invoiceFooter?: string;
    softwareDeveloperName?: string;
    softwareDeveloperPhone?: string;
    customerFeedbackName?: string;
    customerFeedbackRole?: string;
    customerFeedbackCity?: string;
    customerFeedbackComment?: string;
    customerFeedbackRating?: number;
    showCustomerFeedback?: boolean;
    taxPercent?: number;
    discountPercent?: number;
    discountAmount?: number;
    businessType?: BusinessType;
    /** When true, this retail branch can sell without purchase/stock quantity. */
    allowSaleWithoutStock?: boolean;
    serviceChargePercent?: number;
    autoAssignWaiterToTables?: boolean;
    dateFormat?: string;
    currencyFormat?: string;
    latitude?: number | null;
    longitude?: number | null;
    /** Auto attendance check-in radius in feet. Default 200. */
    attendanceAutoCheckInRadiusFeet?: number;
}

export interface CreateBranchDto {
    name: string;
    code: string;
    isActive?: boolean;
    imageBase64?: string | null;
    invoiceAddress?: string;
    invoiceContactEmail?: string;
    invoiceContactPhone?: string;
    taxNumber?: string;
    website?: string;
    customDomain?: string;
    storefrontTitle?: string;
    facebookUrl?: string;
    instagramUrl?: string;
    youtubeUrl?: string;
    invoiceFooter?: string;
    softwareDeveloperName?: string;
    softwareDeveloperPhone?: string;
    customerFeedbackName?: string;
    customerFeedbackRole?: string;
    customerFeedbackCity?: string;
    customerFeedbackComment?: string;
    customerFeedbackRating?: number;
    showCustomerFeedback?: boolean;
    taxPercent?: number;
    discountPercent?: number;
    discountAmount?: number;
    businessType?: BusinessType;
    /** When true, this retail branch can sell without purchase/stock quantity. */
    allowSaleWithoutStock?: boolean;
    serviceChargePercent?: number;
    autoAssignWaiterToTables?: boolean;
    companyTypeId?: number;
    hostCatalogItemIds?: number[];
    dateFormat?: string;
    currencyFormat?: string;
    latitude?: number | null;
    longitude?: number | null;
    /** Auto attendance check-in radius in feet. Default 200. */
    attendanceAutoCheckInRadiusFeet?: number;
}

export interface PagedBranchResultRequestDto {
    keyword?: string;
    statusId?: number;
    skipCount?: number;
    maxResultCount?: number;
}

export interface PagedResultDto<T> {
    items: T[];
    totalCount: number;
}

export interface ActivateBranchResultDto {
    branchName?: string;
    tenancyName?: string;
    tenantName?: string;
}

/** Public product-page testimonial from AppBranches. */
export interface BranchPublicFeedbackDto {
    branchId: number;
    branchName?: string;
    name: string;
    role?: string;
    business?: string;
    city?: string;
    quote: string;
    rating: number;
}
