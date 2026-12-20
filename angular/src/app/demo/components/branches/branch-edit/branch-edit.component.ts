import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { sweetToast } from 'src/app/demo/utils/sweet-toast';

import {
    BranchDto,
    BranchStatuses,
    CreateBranchDto
} from 'src/app/demo/api/branch';
import { LookUpDto, LookUpTypes } from 'src/app/demo/api/lookup';
import { PermissionNames } from 'src/app/demo/api/permission-names';
import { BranchContextService } from 'src/app/demo/service/branch-context.service';
import { BranchService } from 'src/app/demo/service/branch.service';
import { LookUpService } from 'src/app/demo/service/lookup.service';
import { PermissionService } from 'src/app/demo/service/permission.service';

@Component({
    selector: 'app-branch-edit',
    templateUrl: './branch-edit.component.html',
    styleUrls: ['./branch-edit.component.scss'],
})
export class BranchEditComponent implements OnInit {

    branchId!: number;

    branch: BranchDto = this.emptyBranch();
    statusOptions: LookUpDto[] = [];

    dateFormatOptions = [
        { label: 'dd/MM/yyyy (31/12/2026)', value: 'dd/MM/yyyy' },
        { label: 'MM/dd/yyyy (12/31/2026)', value: 'MM/dd/yyyy' },
        { label: 'yyyy-MM-dd (2026-12-31)', value: 'yyyy-MM-dd' },
        { label: 'dd-MM-yyyy (31-12-2026)', value: 'dd-MM-yyyy' },
        { label: 'dd MMM yyyy (31 Dec 2026)', value: 'dd MMM yyyy' },
        { label: 'MMM d, y (Dec 31, 2026)', value: 'MMM d, y' },
        { label: 'MMMM d, y (December 31, 2026)', value: 'MMMM d, y' },
        { label: 'EEEE, MMMM d, y (Thursday, December 31, 2026)', value: 'EEEE, MMMM d, y' }
    ];

    currencyFormatOptions = [
        { label: 'PKR - Pakistani Rupee', value: 'PKR' },
        { label: 'USD - US Dollar', value: 'USD' },
        { label: 'EUR - Euro', value: 'EUR' },
        { label: 'GBP - British Pound', value: 'GBP' },
        { label: 'AED - UAE Dirham', value: 'AED' },
        { label: 'SAR - Saudi Riyal', value: 'SAR' },
        { label: 'INR - Indian Rupee', value: 'INR' },
        { label: 'AUD - Australian Dollar', value: 'AUD' },
        { label: 'CAD - Canadian Dollar', value: 'CAD' },
        { label: 'SGD - Singapore Dollar', value: 'SGD' },
        { label: 'JPY - Japanese Yen', value: 'JPY' },
        { label: 'CNY - Chinese Yuan', value: 'CNY' }
    ];

    businessTypeOptions = [
        { label: '🛒 Retail & Supermarket', value: 1 },
        { label: '🍽️ Restaurant & Cafe', value: 2 },
    ];

    imagePreview = '';
    saving = false;
    loading = false;
    locating = false;
    /** Host admin: skip activation email when selecting Approved. */
    activateWithoutEmail = false;
    private originalStatusId = 0;

    constructor(
        private branchService: BranchService,
        private branchContext: BranchContextService,
        private lookupService: LookUpService,
        private permissionService: PermissionService,
        private messageService: MessageService,
        private route: ActivatedRoute,
        private router: Router
    ) { }

    get canEditStatus(): boolean {
        return this.permissionService.isGranted(
            PermissionNames.BranchesApprove
        );
    }

    get isSelectingApproved(): boolean {
        if (!this.canEditStatus || !this.branch?.statusId) {
            return false;
        }
        if (this.branch.statusId === this.originalStatusId) {
            return false;
        }
        const selected = this.statusOptions.find(
            (x) => x.id === this.branch.statusId
        );
        return (
            (selected?.name || '').toLowerCase() ===
            BranchStatuses.Approved.toLowerCase()
        );
    }

    /** Host/super admin only — SoftwareDeveloperName / Phone. */
    get canEditSoftwareDeveloper(): boolean {
        return (
            this.permissionService.isGranted(PermissionNames.BranchesApprove) ||
            BranchContextService.isHostAdminSession()
        );
    }

    /** Host admin only — custom domain storefront mapping. */
    get canEditCustomDomain(): boolean {
        return this.canEditSoftwareDeveloper;
    }

    get hasImage(): boolean {
        return !!(this.imagePreview || this.branch.imageBase64 || this.branch.imagePath);
    }

    ngOnInit(): void {

        this.branchId = Number(
            this.route.snapshot.paramMap.get('id')
        );

        if (this.canEditStatus) {
            this.loadStatusOptions();
        }

        if (this.branchId) {
            this.loadBranch(this.branchId);
        }
    }


    clearImage(): void {
        this.imagePreview = '';
        this.branch.imageBase64 = '';
        this.branch.imagePath = '';
    }

    save(): void {

        const name = (this.branch.name || '').trim();
        const code = (this.branch.code || '').trim();

        if (!name || !code) {
            this.messageService.add({
                severity: 'warn',
                summary: 'Validation',
                detail: 'Name and code are required',
            });
            return;
        }


        if (this.canEditStatus && !this.branch.statusId) {
            this.messageService.add({
                severity: 'warn',
                summary: 'Validation',
                detail: 'Status is required',
            });
            return;
        }


        this.saving = true;

        const hasImage = this.hasImage;

        const imageBase64 =
            this.branch.imageBase64?.startsWith('data:image')
                ? this.branch.imageBase64
                : (hasImage ? undefined : null);

        const imagePath = hasImage ? (this.branch.imagePath ?? undefined) : null;


        const payload: CreateBranchDto = {
            name,
            code,
            isActive: this.branch.isActive,
            imageBase64,

            invoiceAddress:
                this.branch.invoiceAddress?.trim() || undefined,

            invoiceContactEmail:
                this.branch.invoiceContactEmail?.trim() || undefined,

            invoiceContactPhone:
                this.branch.invoiceContactPhone?.trim() || undefined,

            taxNumber:
                this.branch.taxNumber?.trim() || undefined,

            website:
                this.branch.website?.trim() || undefined,

            ...(this.canEditCustomDomain
                ? {
                      customDomain:
                          this.branch.customDomain?.trim() || undefined,
                      storefrontTitle:
                          this.branch.storefrontTitle?.trim() || undefined,
                  }
                : {}),

            facebookUrl:
                this.branch.facebookUrl?.trim() || undefined,

            instagramUrl:
                this.branch.instagramUrl?.trim() || undefined,

            youtubeUrl:
                this.branch.youtubeUrl?.trim() || undefined,

            ...(this.canEditSoftwareDeveloper
                ? {
                      softwareDeveloperName:
                          this.branch.softwareDeveloperName?.trim() || undefined,
                      softwareDeveloperPhone:
                          this.branch.softwareDeveloperPhone?.trim() || undefined,
                  }
                : {}),
            invoiceFooter:
                this.branch.invoiceFooter?.trim() || undefined,

            customerFeedbackName: this.branch.customerFeedbackName?.trim() || undefined,
            customerFeedbackRole: this.branch.customerFeedbackRole?.trim() || undefined,
            customerFeedbackCity: this.branch.customerFeedbackCity?.trim() || undefined,
            customerFeedbackComment: this.branch.customerFeedbackComment?.trim() || undefined,
            customerFeedbackRating: this.branch.customerFeedbackRating ?? 0,
            showCustomerFeedback: !!this.branch.showCustomerFeedback,

            taxPercent: this.branch.taxPercent ?? 0,
            discountPercent: this.branch.discountPercent ?? 0,
            discountAmount: this.branch.discountAmount ?? 0,
            businessType: this.branch.businessType ?? 1,
            allowSaleWithoutStock: this.branch.businessType !== 2 && !!this.branch.allowSaleWithoutStock,
            serviceChargePercent: this.branch.serviceChargePercent ?? 0,
            autoAssignWaiterToTables: this.branch.autoAssignWaiterToTables !== false,
            dateFormat: this.branch.dateFormat || 'dd/MM/yyyy',
            currencyFormat: this.branch.currencyFormat || 'PKR',
            latitude: this.branch.latitude != null ? Number(this.branch.latitude) : null,
            longitude: this.branch.longitude != null ? Number(this.branch.longitude) : null,
            attendanceAutoCheckInRadiusFeet:
                this.branch.attendanceAutoCheckInRadiusFeet != null &&
                this.branch.attendanceAutoCheckInRadiusFeet > 0
                    ? this.branch.attendanceAutoCheckInRadiusFeet
                    : 200,
        };


        const selectedStatus = this.statusOptions.find(
            (x) => x.id === this.branch.statusId
        );
        const requestingActivation =
            this.canEditStatus &&
            this.branch.statusId !== this.originalStatusId &&
            (selectedStatus?.name || '').toLowerCase() ===
                BranchStatuses.Approved.toLowerCase();
        const skipEmail =
            requestingActivation && this.activateWithoutEmail;

        this.branchService
            .update({
                id: this.branchId,
                ...payload,
                latitude: this.branch.latitude != null ? Number(this.branch.latitude) : null,
                longitude: this.branch.longitude != null ? Number(this.branch.longitude) : null,
                attendanceAutoCheckInRadiusFeet:
                    this.branch.attendanceAutoCheckInRadiusFeet != null &&
                    this.branch.attendanceAutoCheckInRadiusFeet > 0
                        ? this.branch.attendanceAutoCheckInRadiusFeet
                        : 200,
                statusId: this.canEditStatus
                    ? this.branch.statusId
                    : undefined,
                activateWithoutEmail: skipEmail,
                isActive: payload.isActive ?? true,
                imagePath: imagePath,
            })
            .then((saved) => {

                if (requestingActivation && skipEmail) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Branch activated',
                        detail: 'Branch is Approved and Active (no email sent).',
                    });
                } else if (requestingActivation) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Activation email sent',
                        detail: 'An activation link was emailed. The branch stays pending until the link is opened.',
                    });
                } else {
                    this.messageService.add({
                        ...sweetToast(
                            'branch',
                            'update',
                            this.branch.name
                        ),
                    });
                }


                if (
                    saved?.id &&
                    this.branchContext.getBranchId() === saved.id
                ) {
                    this.branchContext.setCurrentBranch(saved);
                }


                this.router.navigate(['/branches']);
            })
            .catch((error) => {

                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail:
                        error?.message ||
                        'Failed to update branch',
                });

            })
            .finally(() => {
                this.saving = false;
            });
    }


    onCancel(): void {
        this.router.navigate(['/branches']);
    }
    onFileSelected(event: Event): void {
        const input = event.target as HTMLInputElement;
        if (!input.files?.length) {
            return;
        }

        const file = input.files[0];
        const reader = new FileReader();
        reader.onload = () => {
            const result = reader.result as string;
            if (!result?.startsWith('data:image')) {
                return;
            }
            this.imagePreview = result;
            this.branch.imageBase64 = result;
            input.value = '';
        };
        reader.readAsDataURL(file);
    }

    private loadStatusOptions(): void {

        this.lookupService
            .getByType(LookUpTypes.BranchStatus)
            .then((items) => {
                this.statusOptions = items || [];
            })
            .catch(() => {
                this.statusOptions = [];
            });
    }


    private loadBranch(id: number): void {

        this.loading = true;

        this.branchService
            .get(id)
            .then((branch) => {

                this.branch = {
                    ...branch,
                    businessType: branch.businessType ?? 1,
                    allowSaleWithoutStock: !!branch.allowSaleWithoutStock,
                    serviceChargePercent: branch.serviceChargePercent ?? 0,
                    autoAssignWaiterToTables: branch.autoAssignWaiterToTables !== false,
                    latitude: branch.latitude ?? null,
                    longitude: branch.longitude ?? null,
                    attendanceAutoCheckInRadiusFeet:
                        branch.attendanceAutoCheckInRadiusFeet != null &&
                        branch.attendanceAutoCheckInRadiusFeet > 0
                            ? branch.attendanceAutoCheckInRadiusFeet
                            : 200,
                    imageBase64: undefined
                };
                this.originalStatusId = branch.statusId || 0;

                this.imagePreview =
                    this.branchService.getImageUrl(
                        branch.imagePath
                    );
            })
            .catch((error) => {

                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail:
                        error?.message ||
                        'Failed to load branch',
                });

                this.router.navigate(['/branches']);

            })
            .finally(() => {
                this.loading = false;
            });
    }

    detectCurrentLocation(): void {
        if (!navigator.geolocation) {
            this.messageService.add({
                severity: 'error',
                summary: 'GPS Not Supported',
                detail: 'Geolocation is not supported by your browser.',
            });
            return;
        }
        this.locating = true;
        navigator.geolocation.getCurrentPosition(
            (pos) => {
                this.branch.latitude = Number(pos.coords.latitude.toFixed(6));
                this.branch.longitude = Number(pos.coords.longitude.toFixed(6));
                this.locating = false;
                this.messageService.add({
                    severity: 'success',
                    summary: 'Location Captured',
                    detail: `Store coordinates set to: (${this.branch.latitude}, ${this.branch.longitude})`,
                });
            },
            () => {
                this.locating = false;
                this.messageService.add({
                    severity: 'warn',
                    summary: 'GPS Detection',
                    detail: 'Unable to detect coordinates automatically. Please enter latitude & longitude manually.',
                });
            },
            { enableHighAccuracy: true, timeout: 10000, maximumAge: 0 }
        );
    }

    clearShopLocation(): void {
        this.branch.latitude = null;
        this.branch.longitude = null;
    }

    get googleMapsShopLink(): string | null {
        if (this.branch.latitude != null && this.branch.longitude != null) {
            return `https://maps.google.com/?q=${this.branch.latitude},${this.branch.longitude}`;
        }
        return null;
    }

    private emptyBranch(): BranchDto {

        return {
            id: 0,
            name: '',
            code: '',
            statusId: 0,
            status: BranchStatuses.Pending,
            creationTime: undefined,
            isActive: true,
            imagePath: undefined,
            imageBase64: undefined,
            invoiceAddress: '',
            invoiceContactEmail: '',
            invoiceContactPhone: '',
            taxNumber: '',
            website: '',
            customDomain: '',
            storefrontTitle: '',
            facebookUrl: '',
            instagramUrl: '',
            youtubeUrl: '',
            invoiceFooter: '',
            softwareDeveloperName: 'Software develop by Al Jannat',
            softwareDeveloperPhone: '03321418639',
            customerFeedbackName: '',
            customerFeedbackRole: '',
            customerFeedbackCity: '',
            customerFeedbackComment: '',
            customerFeedbackRating: 5,
            showCustomerFeedback: false,
            taxPercent: 0,
            discountPercent: 0,
            discountAmount: 0,
            businessType: 1,
            allowSaleWithoutStock: false,
            serviceChargePercent: 0,
            autoAssignWaiterToTables: true,
            dateFormat: 'dd/MM/yyyy',
            currencyFormat: 'PKR',
            latitude: null,
            longitude: null,
            attendanceAutoCheckInRadiusFeet: 200,
        };
    }

    get customStorefrontUrl(): string | null {
        const domain = (this.branch.customDomain || '')
            .trim()
            .toLowerCase()
            .replace(/^https?:\/\//, '')
            .split('/')[0]
            .replace(/^www\./, '');
        if (!domain) {
            return null;
        }
        return `https://${domain}/online-order`;
    }
}