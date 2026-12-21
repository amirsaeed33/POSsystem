import { AppFormatService } from 'src/app/demo/service/app-format.service';
import { Component, OnInit, ViewChild } from '@angular/core';
import { Table } from 'primeng/table';
import { TabView } from 'primeng/tabview';
import { ConfirmationService, MessageService } from 'primeng/api';
import { sweetToast } from 'src/app/demo/utils/sweet-toast';
import {
    StockAdjustmentDto,
    StockAdjustmentReasons,
} from 'src/app/demo/api/stock-adjustment';
import { StockAdjustmentService } from 'src/app/demo/service/stock-adjustment.service';

import { PermissionNames } from 'src/app/demo/api/permission-names';
import { PermissionService } from 'src/app/demo/service/permission.service';
import { RowActionItem } from 'src/app/shared/components/row-actions/row-actions.component';
import { StockCountTabComponent } from './stock-count-tab.component';

@Component({
    templateUrl: './stock-adjustment-list.component.html',
    styleUrls: ['./stock-adjustment-list.component.scss'],
    providers: [MessageService, ConfirmationService],
})
export class StockAdjustmentListComponent implements OnInit {
    @ViewChild(StockCountTabComponent) stockCountTab?: StockCountTabComponent;
    @ViewChild('listTabs', { read: TabView }) listTabs?: TabView;

    adjustments: StockAdjustmentDto[] = [];
    loading = false;
    totalRecords = 0;
    keyword = '';
    activeListTab = 0;
    stockCountTabMounted = false;
    tabLeavePending = false;

    formDialogVisible = false;
    editingAdjustmentId: number | null = null;

    viewDialogVisible = false;
    viewingAdjustmentId: number | null = null;

    canCreate = false;
    canEdit = false;
    canDelete = false;

    getRowActions(item: StockAdjustmentDto): RowActionItem[] {
        const actions: RowActionItem[] = [
            {
                label: 'View details',
                icon: 'pi pi-eye',
                color: 'blue',
                action: () => this.openViewDialog(item),
            },
        ];
        if (this.canEdit) {
            actions.push({
                label: 'Edit',
                icon: 'pi pi-pencil',
                color: 'blue',
                action: () => this.openEditDialog(item),
            });
        }
        if (this.canDelete) {
            actions.push({
                label: 'Delete',
                icon: 'pi pi-trash',
                color: 'red',
                action: () => this.onDelete(item),
            });
        }
        return actions;
    }

    constructor(public formatService: AppFormatService, 
        private stockAdjustmentService: StockAdjustmentService,
        private permissionService: PermissionService,
        private messageService: MessageService,
        private confirmationService: ConfirmationService
    ) {}

    ngOnInit(): void {
        this.canCreate = this.permissionService.isGranted(PermissionNames.StockAdjustmentsCreate);
        this.canEdit = this.permissionService.isGranted(PermissionNames.StockAdjustmentsEdit);
        this.canDelete = this.permissionService.isGranted(PermissionNames.StockAdjustmentsDelete);
        this.loadAdjustments();
    }

    loadAdjustments(): void {
        this.loading = true;
        this.stockAdjustmentService
            .getAll({
                keyword: this.keyword?.trim() || undefined,
                skipCount: 0,
                maxResultCount: 1000,
            })
            .then((result) => {
                this.adjustments = result.items;
                this.totalRecords = result.totalCount;
            })
            .catch((error) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: error?.message || 'Failed to load stock adjustments',
                });
            })
            .finally(() => {
                this.loading = false;
            });
    }

    onSearch(): void {
        this.loadAdjustments();
    }

    onListTabChange(index: number): void {
        if (index === this.activeListTab) {
            return;
        }
        if (this.activeListTab === 1 && this.stockCountTab?.hasUnsavedChanges()) {
            this.tabLeavePending = true;
            this.confirmationService.confirm({
                message: 'You have unsaved stock count changes. Leave this tab?',
                header: 'Unsaved changes',
                icon: 'pi pi-exclamation-triangle',
                accept: () => {
                    this.tabLeavePending = false;
                    this.stockCountTab?.resetCounts();
                    this.activeListTab = index;
                },
                reject: () => {
                    this.tabLeavePending = false;
                    this.keepStockCountTabSelected();
                },
            });
            this.keepStockCountTabSelected();
            return;
        }
        if (index === 1) {
            this.stockCountTabMounted = true;
        }
        this.activeListTab = index;
    }

    onCountSaved(): void {
        this.loadAdjustments();
    }

    private keepStockCountTabSelected(): void {
        this.activeListTab = 0;
        setTimeout(() => {
            this.activeListTab = 1;
            if (this.listTabs) {
                this.listTabs.activeIndex = 1;
            }
        });
    }

    onGlobalFilter(table: Table, event: Event): void {
        table.filterGlobal(
            (event.target as HTMLInputElement).value,
            'contains'
        );
    }

    openCreateDialog(): void {
        this.editingAdjustmentId = null;
        this.formDialogVisible = true;
    }

    openEditDialog(item: StockAdjustmentDto): void {
        this.editingAdjustmentId = item.id;
        this.formDialogVisible = true;
    }

    openViewDialog(item: StockAdjustmentDto): void {
        this.viewingAdjustmentId = item.id;
        this.viewDialogVisible = true;
    }

    onDialogSaved(): void {
        this.loadAdjustments();
    }

    reasonLabel(reason: number): string {
        switch (reason) {
            case StockAdjustmentReasons.Opening:
                return 'Opening';
            case StockAdjustmentReasons.Damage:
                return 'Damage';
            case StockAdjustmentReasons.Loss:
                return 'Loss';
            case StockAdjustmentReasons.Recount:
                return 'Recount';
            default:
                return 'Other';
        }
    }

    onDelete(item: StockAdjustmentDto): void {
        const label = item.referenceNo || `#${item.id}`;
        this.confirmationService.confirm({
            message: `Are you sure you want to delete stock adjustment "${label}"?`,
            header: 'Delete Confirmation',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.stockAdjustmentService
                    .delete(item.id)
                    .then(() => {
                        this.messageService.add({
                            ...sweetToast('stockAdjustment', 'delete'),
                        });
                        this.loadAdjustments();
                    })
                    .catch((error) => {
                        this.messageService.add({
                            severity: 'error',
                            summary: 'Error',
                            detail:
                                error?.message ||
                                'Failed to delete stock adjustment',
                        });
                    });
            },
        });
    }
}
