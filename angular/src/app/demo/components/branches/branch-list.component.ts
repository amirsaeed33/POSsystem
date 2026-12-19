import { AppFormatService } from 'src/app/demo/service/app-format.service';
import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { sweetToast } from 'src/app/demo/utils/sweet-toast';
import { BranchDto, BranchStatuses } from 'src/app/demo/api/branch';
import { LookUpDto, LookUpTypes } from 'src/app/demo/api/lookup';
import { PermissionNames } from 'src/app/demo/api/permission-names';
import { BranchService } from 'src/app/demo/service/branch.service';
import { LookUpService } from 'src/app/demo/service/lookup.service';
import { PermissionService } from 'src/app/demo/service/permission.service';
import { RowActionItem } from 'src/app/shared/components/row-actions/row-actions.component';

@Component({
    templateUrl: './branch-list.component.html',
    styleUrls: ['./branch-list.component.scss'],
    providers: [MessageService, ConfirmationService],
})
export class BranchListComponent implements OnInit {
    branches: BranchDto[] = [];
    pendingApprovals: BranchDto[] = [];
    statusLookups: LookUpDto[] = [];
    loading = false;
    pendingLoading = false;
    totalRecords = 0;
    keyword = '';

    dialogVisible = false;
    editingBranchId: number | null = null;
    actionBusyId: number | null = null;

    readonly BranchStatuses = BranchStatuses;
    readonly canApprove = () =>
        this.permissionService.isGranted(PermissionNames.BranchesApprove);

    get canCreateBranch(): boolean {
        return this.permissionService.isGranted(PermissionNames.BranchesCreate);
    }

    canEditBranch(branch: BranchDto): boolean {
        return this.permissionService.isGranted(PermissionNames.BranchesEdit);
    }

    canDeleteBranch(branch: BranchDto): boolean {
        return this.permissionService.isGranted(PermissionNames.BranchesDelete);
    }

    getRowActions(branch: BranchDto): RowActionItem[] {
        const actions: RowActionItem[] = [];
        if (this.canEditBranch(branch)) {
            actions.push({
                label: 'Edit',
                icon: 'pi pi-pencil',
                color: 'blue',
                action: () => this.openEditPage(branch)
            });
        }
        actions.push({
            label: 'Print invoice',
            icon: 'pi pi-print',
            color: 'indigo',
            action: () => this.openPrintInvoiceModal(branch)
        });
        if (this.canDeleteBranch(branch)) {
            actions.push({
                label: 'Delete',
                icon: 'pi pi-trash',
                color: 'red',
                action: () => this.onDelete(branch)
            });
        }
        return actions;
    }

    constructor(public formatService: AppFormatService, 
        private branchService: BranchService,
        private lookupService: LookUpService,
        private permissionService: PermissionService,
        private messageService: MessageService,
        private confirmationService: ConfirmationService,
        private router: Router
    ) {}

    ngOnInit(): void {
        this.loadStatusLookups();
        this.loadBranches();
        if (this.canApprove()) {
            this.loadPendingApprovals();
        }
    }

    loadStatusLookups(): void {
        this.lookupService
            .getByType(LookUpTypes.BranchStatus)
            .then((items: LookUpDto[]) => {
                this.statusLookups = items || [];
            })
            .catch(() => {
                this.statusLookups = [];
            });
    }

    loadBranches(): void {
        this.loading = true;
        this.branchService
            .getAll({
                keyword: this.keyword?.trim() || undefined,
                skipCount: 0,
                maxResultCount: 1000,
            })
            .then((result) => {
                this.branches = result.items;
                this.totalRecords = result.totalCount;
            })
            .catch((error) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: error?.message || 'Failed to load branches',
                });
            })
            .finally(() => {
                this.loading = false;
            });
    }

    loadPendingApprovals(): void {
        this.pendingLoading = true;
        this.branchService
            .getPendingApprovals()
            .then((items) => {
                this.pendingApprovals = items;
            })
            .catch((error) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: error?.message || 'Failed to load pending approvals',
                });
            })
            .finally(() => {
                this.pendingLoading = false;
            });
    }

    onSearch(): void {
        this.loadBranches();
    }

    statusLabel(branchOrStatus?: BranchDto | string): string {
        if (branchOrStatus && typeof branchOrStatus !== 'string') {
            const branch = branchOrStatus;
            if (branch.statusDisplayName) {
                return branch.statusDisplayName;
            }
            const byId = this.statusLookups.find((x) => x.id === branch.statusId);
            if (byId?.displayName) {
                return byId.displayName;
            }
            return branch.status || BranchStatuses.Pending;
        }

        const code = branchOrStatus || BranchStatuses.Pending;
        const match = this.statusLookups.find(
            (x) => (x.name || '').toLowerCase() === code.toLowerCase()
        );
        return match?.displayName || code;
    }

    getImageUrl(branch: BranchDto): string {
        return this.branchService.getImageUrl(branch.imagePath);
    }

    branchInitials(branch: BranchDto): string {
        const source = (branch.name || branch.code || '?').trim();
        const parts = source.split(/\s+/).filter(Boolean);
        if (parts.length >= 2) {
            return (parts[0][0] + parts[1][0]).toUpperCase();
        }
        return source.substring(0, 2).toUpperCase();
    }

    openCreateDialog(): void {
        this.router.navigate(['/branches/create']);
    }

    openEditDialog(branch: BranchDto): void {
        this.editingBranchId = branch.id;
        this.dialogVisible = true;
    }

 openEditPage(branch: BranchDto): void {
    debugger;
    this.router.navigate(['/branches/edit', branch.id]);
}

    onDialogSaved(): void {
        this.loadBranches();
        if (this.canApprove()) {
            this.loadPendingApprovals();
        }
    }

    approveBranch(branch: BranchDto): void {
        if (!branch?.id) {
            return;
        }

        this.actionBusyId = branch.id;
        this.branchService
            .requestActivation(branch.id)
            .then(() => {
                this.messageService.add({
                    severity: 'success',
                    summary: 'Activation email sent',
                    detail: `An activation link was sent to ${
                        branch.invoiceContactEmail || 'the branch email'
                    }. The branch stays pending until the link is opened.`,
                });
                this.loadPendingApprovals();
                this.loadBranches();
            })
            .catch((error) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail:
                        error?.message ||
                        'Failed to send branch activation email',
                });
            })
            .finally(() => {
                this.actionBusyId = null;
            });
    }

    activateBranchWithoutEmail(branch: BranchDto): void {
        if (!branch?.id) {
            return;
        }

        this.confirmationService.confirm({
            message: `Activate "${branch.name}" now without email confirmation? The branch will become Approved and Active immediately.`,
            header: 'Activate without email',
            icon: 'pi pi-check-circle',
            acceptButtonStyleClass: 'p-button-success',
            acceptLabel: 'Activate now',
            accept: () => {
                this.actionBusyId = branch.id;
                this.branchService
                    .activateWithoutEmail(branch.id)
                    .then(() => {
                        this.messageService.add({
                            severity: 'success',
                            summary: 'Branch activated',
                            detail: `"${branch.name}" is Approved and Active (no email sent).`,
                        });
                        this.loadPendingApprovals();
                        this.loadBranches();
                    })
                    .catch((error) => {
                        this.messageService.add({
                            severity: 'error',
                            summary: 'Error',
                            detail:
                                error?.message ||
                                'Failed to activate branch without email',
                        });
                    })
                    .finally(() => {
                        this.actionBusyId = null;
                    });
            },
        });
    }

    rejectBranch(branch: BranchDto): void {
        if (!branch?.id) {
            return;
        }

        const rejected = this.statusLookups.find(
            (x) =>
                (x.name || '').toLowerCase() ===
                BranchStatuses.Rejected.toLowerCase()
        );
        if (!rejected?.id) {
            this.messageService.add({
                severity: 'error',
                summary: 'Error',
                detail: 'Rejected status is not configured.',
            });
            return;
        }

        this.confirmationService.confirm({
            message: `Reject branch "${branch.name}"?`,
            header: 'Reject Confirmation',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.actionBusyId = branch.id;
                this.branchService
                    .changeStatus(branch.id, rejected.id)
                    .then(() => {
                        this.messageService.add({
                            severity: 'success',
                            summary: 'Rejected',
                            detail: `"${branch.name}" was rejected.`,
                        });
                        this.loadPendingApprovals();
                        this.loadBranches();
                    })
                    .catch((error) => {
                        this.messageService.add({
                            severity: 'error',
                            summary: 'Error',
                            detail:
                                error?.message || 'Failed to reject branch',
                        });
                    })
                    .finally(() => {
                        this.actionBusyId = null;
                    });
            },
        });
    }

    printInvoiceDialogVisible = false;
    selectedInvoiceBranch: BranchDto | null = null;
    dummyInvoiceDate = new Date();
    printDate = new Date();

    dummyItems = [
        { name: 'Wireless Ergonomic Mouse', qty: 2, price: 25.00 },
        { name: 'Mechanical Gaming Keyboard', qty: 1, price: 75.00 },
        { name: 'USB-C Fast Charger Hub', qty: 3, price: 15.00 }
    ];

    openPrintInvoiceModal(branch: BranchDto): void {
        this.selectedInvoiceBranch = branch;
        this.dummyInvoiceDate = new Date();
        this.printDate = new Date();
        this.printInvoiceDialogVisible = true;
    }

    getDummySubtotal(): number {
        return this.dummyItems.reduce((acc, item) => acc + (item.qty * item.price), 0);
    }

    getDummyDiscount(branch: BranchDto): number {
        const subtotal = this.getDummySubtotal();
        if (branch.discountAmount && branch.discountAmount > 0) {
            return branch.discountAmount;
        }
        if (branch.discountPercent && branch.discountPercent > 0) {
            return (subtotal * branch.discountPercent) / 100;
        }
        return 0;
    }

    getDummyTax(branch: BranchDto): number {
        const subtotal = this.getDummySubtotal();
        const discount = this.getDummyDiscount(branch);
        const taxable = Math.max(0, subtotal - discount);
        const taxPercent = branch.taxPercent || 0;
        return (taxable * taxPercent) / 100;
    }

    getDummyTotal(branch: BranchDto): number {
        const subtotal = this.getDummySubtotal();
        const discount = this.getDummyDiscount(branch);
        const tax = this.getDummyTax(branch);
        return Math.max(0, subtotal - discount + tax);
    }

    printInvoice(): void {
        setTimeout(() => {
            window.print();
        }, 100);
    }

    onDelete(branch: BranchDto): void {
        this.confirmationService.confirm({
            message: `Are you sure you want to delete branch "${branch.name}"?`,
            header: 'Delete Confirmation',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.branchService
                    .delete(branch.id)
                    .then(() => {
                        this.messageService.add({
                            ...sweetToast('branch', 'delete', branch.name),
                        });
                        this.loadBranches();
                    })
                    .catch((error) => {
                        this.messageService.add({
                            severity: 'error',
                            summary: 'Error',
                            detail: error?.message || 'Failed to delete branch',
                        });
                    });
            },
        });
    }
}
