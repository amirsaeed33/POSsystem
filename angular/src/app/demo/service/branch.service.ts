import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
    ActivateBranchResultDto,
    BranchDto,
    BranchPublicFeedbackDto,
    CreateBranchDto,
    PagedBranchResultRequestDto,
    PagedResultDto,
} from '../api/branch';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class BranchService {
    private readonly apiUrl = `${environment.apiUrl}/api/services/app/Branch`;

    constructor(private http: HttpClient) {}

    async getAll(
        input?: PagedBranchResultRequestDto
    ): Promise<PagedResultDto<BranchDto>> {
        const params: any = {};
        if (input?.keyword) params.Keyword = input.keyword;
        if (input?.statusId != null) params.StatusId = input.statusId;
        if (input?.skipCount !== undefined) params.SkipCount = input.skipCount;
        if (input?.maxResultCount !== undefined)
            params.MaxResultCount = input.maxResultCount;

        const res: any = await firstValueFrom(
            this.http.get<any>(`${this.apiUrl}/GetAll`, { params })
        );
        const result = this.unwrap(res, 'Failed to load branches');
        const items = result.items || result.Items || [];
        return {
            items: (Array.isArray(items) ? items : []).map((i) => this.map(i)),
            totalCount: result.totalCount ?? result.TotalCount ?? items.length,
        };
    }

    async get(id: number): Promise<BranchDto> {
        const res: any = await firstValueFrom(
            this.http.get<any>(`${this.apiUrl}/Get`, { params: { Id: id } })
        );
        return this.map(this.unwrap(res, 'Failed to load branch'));
    }

    async getLookup(): Promise<BranchDto[]> {
        const res: any = await firstValueFrom(
            this.http.get<any>(`${this.apiUrl}/GetLookup`)
        );
        const result = this.unwrap(res, 'Failed to load branches');
        const items = result.items || result.Items || result || [];
        return (Array.isArray(items) ? items : []).map((i) => this.map(i));
    }

    /** Public product page — branch testimonials (anonymous). */
    async getPublicFeedbacks(): Promise<BranchPublicFeedbackDto[]> {
        const res: any = await firstValueFrom(
            this.http.get<any>(`${this.apiUrl}/GetPublicFeedbacks`)
        );
        const result = this.unwrap(res, 'Failed to load feedbacks');
        const items = Array.isArray(result) ? result : result?.items || [];
        return (Array.isArray(items) ? items : []).map((raw: any) => ({
            branchId: raw.branchId ?? raw.BranchId ?? 0,
            branchName: raw.branchName ?? raw.BranchName,
            name: raw.name ?? raw.Name ?? '',
            role: raw.role ?? raw.Role,
            business: raw.business ?? raw.Business,
            city: raw.city ?? raw.City,
            quote: raw.quote ?? raw.Quote ?? '',
            rating: raw.rating ?? raw.Rating ?? 5,
        }));
    }

    async getInvoiceInfo(branchId?: number | null): Promise<BranchDto | null> {
        try {
            const params: any = {};
            if (branchId != null && branchId > 0) {
                params.branchId = String(branchId);
            }
            const res: any = await firstValueFrom(
                this.http.get<any>(`${this.apiUrl}/GetInvoiceInfo`, { params })
            );
            const result = this.unwrap(res, 'Failed to load branch');
            if (!result) {
                return null;
            }
            return this.map(result);
        } catch {
            return null;
        }
    }

    async create(input: CreateBranchDto): Promise<BranchDto> {
        const body: any = {
            name: input.name,
            code: input.code,
            isActive: input.isActive ?? true,
            taxPercent: input.taxPercent ?? 0,
            discountPercent: input.discountPercent ?? 0,
            discountAmount: input.discountAmount ?? 0,
            companyTypeId: input.companyTypeId,
            hostCatalogItemIds: input.hostCatalogItemIds || [],
            businessType: input.businessType ?? 1,
            allowSaleWithoutStock: !!input.allowSaleWithoutStock,
            serviceChargePercent: input.serviceChargePercent ?? 0,
            autoAssignWaiterToTables: input.autoAssignWaiterToTables !== false,
            dateFormat: input.dateFormat || 'dd/MM/yyyy',
            currencyFormat: input.currencyFormat || 'PKR',
            latitude: input.latitude != null ? Number(input.latitude) : null,
            longitude: input.longitude != null ? Number(input.longitude) : null,
            attendanceAutoCheckInRadiusFeet:
                input.attendanceAutoCheckInRadiusFeet != null &&
                input.attendanceAutoCheckInRadiusFeet > 0
                    ? Number(input.attendanceAutoCheckInRadiusFeet)
                    : 200,
        };

        if (input.imageBase64) body.imageBase64 = input.imageBase64;
        if (input.invoiceAddress) body.invoiceAddress = input.invoiceAddress;
        if (input.invoiceContactEmail)
            body.invoiceContactEmail = input.invoiceContactEmail;
        if (input.invoiceContactPhone)
            body.invoiceContactPhone = input.invoiceContactPhone;
        if (input.taxNumber) body.taxNumber = input.taxNumber;
        if (input.website) body.website = input.website;
        if (input.facebookUrl) body.facebookUrl = input.facebookUrl;
        if (input.instagramUrl) body.instagramUrl = input.instagramUrl;
        if (input.youtubeUrl) body.youtubeUrl = input.youtubeUrl;
        if (input.invoiceFooter) body.invoiceFooter = input.invoiceFooter;
        if (input.softwareDeveloperName !== undefined) body.softwareDeveloperName = input.softwareDeveloperName;
        if (input.softwareDeveloperPhone !== undefined) body.softwareDeveloperPhone = input.softwareDeveloperPhone;

        const res: any = await firstValueFrom(
            this.http.post<any>(`${this.apiUrl}/Create`, body)
        );
        return this.map(this.unwrap(res, 'Failed to create branch'));
    }

    async update(
        input: CreateBranchDto & {
            id: number;
            imagePath?: string | null;
            statusId?: number;
            activateWithoutEmail?: boolean;
        }
    ): Promise<BranchDto> {
        const res: any = await firstValueFrom(
            this.http.put<any>(`${this.apiUrl}/Update`, {
                id: input.id,
                name: input.name,
                code: input.code,
                statusId: input.statusId,
                activateWithoutEmail: !!input.activateWithoutEmail,
                isActive: input.isActive,
                imagePath: input.imagePath,
                imageBase64: input.imageBase64,
                invoiceAddress: input.invoiceAddress,
                invoiceContactEmail: input.invoiceContactEmail,
                invoiceContactPhone: input.invoiceContactPhone,
                taxNumber: input.taxNumber,
                website: input.website,
                customDomain: input.customDomain ?? null,
                storefrontTitle: input.storefrontTitle ?? null,
                facebookUrl: input.facebookUrl,
                instagramUrl: input.instagramUrl,
                youtubeUrl: input.youtubeUrl,
                invoiceFooter: input.invoiceFooter,
                softwareDeveloperName: input.softwareDeveloperName,
                softwareDeveloperPhone: input.softwareDeveloperPhone,
                customerFeedbackName: input.customerFeedbackName ?? null,
                customerFeedbackRole: input.customerFeedbackRole ?? null,
                customerFeedbackCity: input.customerFeedbackCity ?? null,
                customerFeedbackComment: input.customerFeedbackComment ?? null,
                customerFeedbackRating: input.customerFeedbackRating ?? 0,
                showCustomerFeedback: !!input.showCustomerFeedback,
                taxPercent: input.taxPercent ?? 0,
                discountPercent: input.discountPercent ?? 0,
                discountAmount: input.discountAmount ?? 0,
                businessType: input.businessType ?? 1,
                allowSaleWithoutStock: !!input.allowSaleWithoutStock,
                serviceChargePercent: input.serviceChargePercent ?? 0,
                autoAssignWaiterToTables: input.autoAssignWaiterToTables !== false,
                dateFormat: input.dateFormat || 'dd/MM/yyyy',
                currencyFormat: input.currencyFormat || 'PKR',
                latitude: input.latitude != null ? Number(input.latitude) : null,
                longitude: input.longitude != null ? Number(input.longitude) : null,
                attendanceAutoCheckInRadiusFeet:
                    input.attendanceAutoCheckInRadiusFeet != null &&
                    input.attendanceAutoCheckInRadiusFeet > 0
                        ? Number(input.attendanceAutoCheckInRadiusFeet)
                        : 200,
            })
        );
        return this.map(this.unwrap(res, 'Failed to update branch'));
    }

    async getPendingApprovals(): Promise<BranchDto[]> {
        const res: any = await firstValueFrom(
            this.http.get<any>(`${this.apiUrl}/GetPendingApprovals`)
        );
        const result = this.unwrap(res, 'Failed to load pending branches');
        const items = result.items || result.Items || [];
        return (Array.isArray(items) ? items : []).map((i) => this.map(i));
    }

    async changeStatus(id: number, statusId: number): Promise<BranchDto> {
        const res: any = await firstValueFrom(
            this.http.post<any>(`${this.apiUrl}/ChangeStatus`, {
                id,
                statusId,
            })
        );
        return this.map(this.unwrap(res, 'Failed to update branch status'));
    }

    async requestActivation(id: number): Promise<BranchDto> {
        try {
            const res: any = await firstValueFrom(
                this.http.post<any>(`${this.apiUrl}/RequestBranchActivation`, {
                    id,
                })
            );
            return this.map(
                this.unwrap(res, 'Failed to send branch activation email')
            );
        } catch (error: any) {
            const message =
                error?.error?.error?.message ||
                error?.error?.message ||
                error?.message ||
                'Failed to send branch activation email';
            throw new Error(message);
        }
    }

    /** Host admin: approve + activate immediately (no activation email). */
    async activateWithoutEmail(id: number): Promise<BranchDto> {
        try {
            const res: any = await firstValueFrom(
                this.http.post<any>(
                    `${this.apiUrl}/ActivateBranchWithoutEmail`,
                    { id }
                )
            );
            return this.map(
                this.unwrap(res, 'Failed to activate branch without email')
            );
        } catch (error: any) {
            const message =
                error?.error?.error?.message ||
                error?.error?.message ||
                error?.message ||
                'Failed to activate branch without email';
            throw new Error(message);
        }
    }

    async activateBranch(token: string): Promise<ActivateBranchResultDto> {
        try {
            const res: any = await firstValueFrom(
                this.http.post<any>(`${this.apiUrl}/ActivateBranch`, { token })
            );
            const result = this.unwrap(res, 'Failed to activate branch');
            return {
                branchName: result.branchName ?? result.BranchName,
                tenancyName: result.tenancyName ?? result.TenancyName,
                tenantName: result.tenantName ?? result.TenantName,
            };
        } catch (error: any) {
            const message =
                error?.error?.error?.message ||
                error?.error?.message ||
                error?.message ||
                'Failed to activate branch';
            throw new Error(message);
        }
    }

    async delete(id: number): Promise<void> {
        const res: any = await firstValueFrom(
            this.http.delete<any>(`${this.apiUrl}/Delete`, {
                params: { Id: id },
            })
        );
        if (res == null) return;
        this.unwrap(res, 'Failed to delete branch');
    }

    getImageUrl(imagePath?: string): string {
        if (!imagePath) return '';
        if (
            imagePath.startsWith('http') ||
            imagePath.startsWith('data:')
        ) {
            return imagePath;
        }
        return `${environment.apiUrl}${imagePath.startsWith('/') ? '' : '/'}${imagePath}`;
    }

    private unwrap(res: any, fallback: string): any {
        if (!res) throw new Error('No response from server');
        if (res.success === false || res.error) {
            throw new Error(res.error?.message || res.error?.details || fallback);
        }
        return res.result ?? res;
    }

    private map(item: any): BranchDto {
        return {
            id: item.id ?? item.Id,
            name: item.name ?? item.Name,
            code: item.code ?? item.Code,
            statusId: item.statusId ?? item.StatusId ?? 0,
            status: item.status ?? item.Status ?? 'Pending',
            statusDisplayName:
                item.statusDisplayName ?? item.StatusDisplayName,
            creationTime: item.creationTime ?? item.CreationTime,
            tenantId: item.tenantId ?? item.TenantId ?? null,
            tenancyName: item.tenancyName ?? item.TenancyName,
            isActive: item.isActive ?? item.IsActive ?? true,
            imagePath: item.imagePath ?? item.ImagePath,
            imageBase64: item.imageBase64 ?? item.ImageBase64,
            invoiceAddress: item.invoiceAddress ?? item.InvoiceAddress,
            invoiceContactEmail:
                item.invoiceContactEmail ?? item.InvoiceContactEmail,
            invoiceContactPhone:
                item.invoiceContactPhone ?? item.InvoiceContactPhone,
            taxNumber: item.taxNumber ?? item.TaxNumber,
            website: item.website ?? item.Website,
            customDomain: item.customDomain ?? item.CustomDomain ?? '',
            storefrontTitle: item.storefrontTitle ?? item.StorefrontTitle ?? '',
            facebookUrl: item.facebookUrl ?? item.FacebookUrl,
            instagramUrl: item.instagramUrl ?? item.InstagramUrl,
            youtubeUrl: item.youtubeUrl ?? item.YoutubeUrl,
            invoiceFooter: item.invoiceFooter ?? item.InvoiceFooter,
            softwareDeveloperName: item.softwareDeveloperName ?? item.SoftwareDeveloperName ?? 'Software develop by AlNawabTech',
            softwareDeveloperPhone: item.softwareDeveloperPhone ?? item.SoftwareDeveloperPhone ?? '03167854606',
            customerFeedbackName: item.customerFeedbackName ?? item.CustomerFeedbackName ?? '',
            customerFeedbackRole: item.customerFeedbackRole ?? item.CustomerFeedbackRole ?? '',
            customerFeedbackCity: item.customerFeedbackCity ?? item.CustomerFeedbackCity ?? '',
            customerFeedbackComment: item.customerFeedbackComment ?? item.CustomerFeedbackComment ?? '',
            customerFeedbackRating: item.customerFeedbackRating ?? item.CustomerFeedbackRating ?? 0,
            showCustomerFeedback: !!(item.showCustomerFeedback ?? item.ShowCustomerFeedback),
            taxPercent: item.taxPercent ?? item.TaxPercent ?? 0,
            discountPercent: item.discountPercent ?? item.DiscountPercent ?? 0,
            discountAmount: item.discountAmount ?? item.DiscountAmount ?? 0,
            businessType: item.businessType ?? item.BusinessType ?? 1,
            allowSaleWithoutStock: !!(item.allowSaleWithoutStock ?? item.AllowSaleWithoutStock),
            serviceChargePercent: item.serviceChargePercent ?? item.ServiceChargePercent ?? 0,
            autoAssignWaiterToTables: (item.autoAssignWaiterToTables ?? item.AutoAssignWaiterToTables) !== false,
            dateFormat: item.dateFormat ?? item.DateFormat ?? 'dd/MM/yyyy',
            currencyFormat: item.currencyFormat ?? item.CurrencyFormat ?? 'PKR',
            latitude: item.latitude != null ? Number(item.latitude) : (item.Latitude != null ? Number(item.Latitude) : null),
            longitude: item.longitude != null ? Number(item.longitude) : (item.Longitude != null ? Number(item.Longitude) : null),
            attendanceAutoCheckInRadiusFeet:
                item.attendanceAutoCheckInRadiusFeet ??
                item.AttendanceAutoCheckInRadiusFeet ??
                item.attendanceAutoCheckInRadiusGaz ??
                item.AttendanceAutoCheckInRadiusGaz ??
                200,
        };
    }
}
