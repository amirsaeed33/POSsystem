import {
    Component,
    EventEmitter,
    Input,
    OnInit,
    Output,
} from '@angular/core';
import { MessageService } from 'primeng/api';
import { sweetToast } from 'src/app/demo/utils/sweet-toast';
import { StockCountSheetItemDto } from 'src/app/demo/api/stock-adjustment';
import { StockAdjustmentService } from 'src/app/demo/service/stock-adjustment.service';

export interface StockCountRow extends StockCountSheetItemDto {
    newQuantity: number;
}

@Component({
    selector: 'app-stock-count-tab',
    templateUrl: './stock-count-tab.component.html',
    styleUrls: ['./stock-adjustment-list.component.scss'],
})
export class StockCountTabComponent implements OnInit {
    @Input() canCreate = false;
    @Output() saved = new EventEmitter<void>();

    rows: StockCountRow[] = [];
    keyword = '';
    notes = '';
    adjustmentDate = this.toDateInputValue();
    loading = false;
    saving = false;

    constructor(
        private stockAdjustmentService: StockAdjustmentService,
        private messageService: MessageService
    ) {}

    ngOnInit(): void {
        this.loadSheet();
    }

    get filteredRows(): StockCountRow[] {
        const term = this.keyword?.trim().toLowerCase();
        if (!term) {
            return this.rows;
        }
        return this.rows.filter((row) => {
            const name = (row.productName || '').toLowerCase();
            const barcode = (row.barcode || '').toLowerCase();
            return name.includes(term) || barcode.includes(term);
        });
    }

    get changedCount(): number {
        return this.changedRows.length;
    }

    get changedRows(): StockCountRow[] {
        return this.rows.filter((row) => this.hasQuantityChange(row));
    }

    hasUnsavedChanges(): boolean {
        return this.changedCount > 0;
    }

    onNewQuantityChange(row: StockCountRow, value: number): void {
        if (value == null || Number.isNaN(Number(value)) || Number(value) < 0) {
            row.newQuantity = this.roundQty(row.currentQuantity);
            return;
        }
        row.newQuantity = this.roundQty(value);
    }

    onNewQuantityInput(row: StockCountRow, event: { value: string }): void {
        if (event?.value == null || event.value === '') {
            return;
        }
        const parsed = Number(event.value);
        if (Number.isNaN(parsed) || parsed < 0) {
            return;
        }
        row.newQuantity = this.roundQty(parsed);
    }

    difference(row: StockCountRow): number {
        return this.roundQty((row.newQuantity || 0) - (row.currentQuantity || 0));
    }

    differenceLabel(row: StockCountRow): string {
        const diff = this.difference(row);
        if (diff > 0) {
            return `+${diff}`;
        }
        return `${diff}`;
    }

    loadSheet(): void {
        this.loading = true;
        this.stockAdjustmentService
            .getCountSheet()
            .then((items) => {
                this.rows = (items || []).map((item) => ({
                    ...item,
                    currentQuantity: this.roundQty(item.currentQuantity || 0),
                    newQuantity: this.roundQty(item.currentQuantity || 0),
                }));
            })
            .catch((error) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: error?.message || 'Failed to load stock count sheet',
                });
            })
            .finally(() => {
                this.loading = false;
            });
    }

    resetCounts(): void {
        this.rows = this.rows.map((row) => ({
            ...row,
            newQuantity: row.currentQuantity,
        }));
    }

    save(): void {
        if (!this.canCreate) {
            this.messageService.add({
                severity: 'warn',
                summary: 'Permission',
                detail: 'You do not have permission to save stock count',
            });
            return;
        }
        if (!this.adjustmentDate) {
            this.messageService.add({
                severity: 'warn',
                summary: 'Validation',
                detail: 'Adjustment date is required',
            });
            return;
        }

        const invalid = this.rows.find(
            (row) =>
                row.newQuantity == null ||
                Number.isNaN(Number(row.newQuantity)) ||
                Number(row.newQuantity) < 0
        );
        if (invalid) {
            this.messageService.add({
                severity: 'warn',
                summary: 'Validation',
                detail: `Enter a valid quantity for "${invalid.productName}"`,
            });
            return;
        }

        const lines = this.changedRows.map((row) => ({
            productId: row.productId,
            countedQuantity: this.roundQty(row.newQuantity),
        }));
        if (!lines.length) {
            this.messageService.add({
                severity: 'warn',
                summary: 'Validation',
                detail: 'No quantity changes to save',
            });
            return;
        }

        this.saving = true;
        this.stockAdjustmentService
            .applyCount({
                adjustmentDate: this.adjustmentDate,
                notes: this.notes?.trim() || undefined,
                lines,
            })
            .then(() => {
                this.messageService.add({
                    ...sweetToast('stockAdjustment', 'create'),
                });
                this.notes = '';
                this.saved.emit();
                this.loadSheet();
            })
            .catch((error) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: error?.message || 'Failed to save stock count',
                });
            })
            .finally(() => {
                this.saving = false;
            });
    }

    hasQuantityChange(row: StockCountRow): boolean {
        return this.roundQty(row.newQuantity || 0) !== this.roundQty(row.currentQuantity || 0);
    }

    private roundQty(value: number): number {
        return Number((Number(value) || 0).toFixed(2));
    }

    private toDateInputValue(value?: string | Date): string {
        const date = value ? new Date(value) : new Date();
        if (isNaN(date.getTime())) {
            return this.toDateInputValue();
        }
        const year = date.getFullYear();
        const month = `${date.getMonth() + 1}`.padStart(2, '0');
        const day = `${date.getDate()}`.padStart(2, '0');
        return `${year}-${month}-${day}`;
    }
}
