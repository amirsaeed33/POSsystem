import {
    Component,
    EventEmitter,
    HostListener,
    Input,
    OnChanges,
    Output,
    SimpleChanges,
} from '@angular/core';
import { MessageService } from 'primeng/api';
import { sweetToast } from 'src/app/demo/utils/sweet-toast';
import {
    CreateSaleDto,
    CreateSaleLineDto,
    PaymentType,
} from 'src/app/demo/api/sale';
import { ProductDto } from 'src/app/demo/api/product';
import { CustomerDto, CustomerType } from 'src/app/demo/api/customer';
import { BranchContextService } from 'src/app/demo/service/branch-context.service';
import { SaleService } from 'src/app/demo/service/sale.service';
import {
    allowsDecimalSaleQty,
    minSaleQty,
    qtyMaxFractionDigits,
    roundSaleQty,
} from 'src/app/demo/utils/sale-qty';

@Component({
    selector: 'app-sale-form-dialog',
    templateUrl: './sale-form-dialog.component.html',
})
export class SaleFormDialogComponent implements OnChanges {
    @Input() visible = false;
    @Output() visibleChange = new EventEmitter<boolean>();
    @Output() saved = new EventEmitter<void>();

    sale: CreateSaleDto = this.emptySale();
    products: ProductDto[] = [];
    customers: CustomerDto[] = [];
    saving = false;
    loading = false;

    paymentDialogVisible = false;
    paidAmount = 0;
    private printAfterSave = false;
    private pendingLines: CreateSaleLineDto[] = [];

    printDialogVisible = false;
    printingSaleId: number | null = null;
    printAutoPrint = false;
    
    customerDialogVisible = false;

    constructor(
        private saleService: SaleService,
        private branchContext: BranchContextService,
        private messageService: MessageService
    ) {}

    get subTotal(): number {
        return (this.sale.lines || []).reduce(
            (sum, line) => sum + this.lineTotal(line),
            0
        );
    }

    get computedDiscount(): number {
        let discount = this.sale.discountAmount || 0;
        if ((this.sale.discountPercent || 0) > 0 && discount <= 0) {
            discount =
                Math.round(
                    ((this.subTotal * this.sale.discountPercent) / 100) * 100
                ) / 100;
        }
        if (discount < 0) {
            discount = 0;
        }
        if (discount > this.subTotal) {
            discount = this.subTotal;
        }
        return discount;
    }

    get taxAmount(): number {
        const taxable = this.subTotal - this.computedDiscount;
        return (
            Math.round(
                ((taxable * (this.sale.taxPercent || 0)) / 100) * 100
            ) / 100
        );
    }

    get grandTotal(): number {
        return (
            Math.round(
                (this.subTotal - this.computedDiscount + this.taxAmount) * 100
            ) / 100
        );
    }

    get changeToReturn(): number {
        const paid = Number(this.paidAmount) || 0;
        return Math.max(0, Math.round((paid - this.grandTotal) * 100) / 100);
    }

    get remainingDue(): number {
        const paid = Number(this.paidAmount) || 0;
        return Math.max(0, Math.round((this.grandTotal - paid) * 100) / 100);
    }

    ngOnChanges(changes: SimpleChanges): void {
        if (changes['visible'] && this.visible) {
            this.resetForm();
            this.loadLookups();
        }
    }

    onVisibleChange(visible: boolean): void {
        this.visible = visible;
        this.visibleChange.emit(visible);
        if (!visible) {
            this.paymentDialogVisible = false;
        }
    }

    onHide(): void {
        this.onVisibleChange(false);
    }

    onPaymentDialogHide(): void {
        if (!this.saving) {
            this.paymentDialogVisible = false;
        }
    }

    onPaidAmountFocus(event: any): void {
        const input = event?.originalEvent?.target as HTMLInputElement;
        if (input?.select) {
            setTimeout(() => input.select(), 0);
        }
    }

    @HostListener('document:keydown', ['$event'])
    handleKeyboard(event: KeyboardEvent): void {
        if (!this.visible || this.saving || this.loading) {
            return;
        }
        if (!(event.ctrlKey || event.metaKey)) {
            return;
        }

        const key = (event.key || '').toLowerCase();
        if (key === 's') {
            event.preventDefault();
            this.save();
        } else if (key === 'p') {
            event.preventDefault();
            this.saveAndPrint();
        }
    }

    addLine(): void {
        this.sale.lines.push(this.emptyLine());
    }

    removeLine(index: number): void {
        if (this.sale.lines.length > 1) {
            this.sale.lines.splice(index, 1);
        }
    }
    
    openCustomerDialog(): void {
        this.customerDialogVisible = true;
    }
    
    onCustomerSaved(createdCustomer?: CustomerDto | void): void {
        this.customerDialogVisible = false;
        
        SaleService.clearPosCustomersCache();
        const oldIds = new Set(this.customers.map((c) => c.id));
        
        this.saleService.getPosCustomers(true).then((customers) => {
            const mappedCustomers = (customers || []).map((c) => ({
                id: c.id,
                name: c.name,
                customerType: c.customerType,
            })) as CustomerDto[];
            
            if (createdCustomer && createdCustomer.id) {
                if (!mappedCustomers.some((c) => c.id === createdCustomer.id)) {
                    mappedCustomers.unshift({
                        id: createdCustomer.id,
                        name: createdCustomer.name,
                        customerType: createdCustomer.customerType,
                    } as CustomerDto);
                }
            }
            
            this.customers = [...mappedCustomers];
            
            const targetCustomer = (createdCustomer && createdCustomer.id && this.customers.find((c) => c.id === createdCustomer.id))
                || this.customers.find((c) => !oldIds.has(c.id))
                || (this.customers.length > 0 ? this.customers[this.customers.length - 1] : null);
            
            if (targetCustomer) {
                this.sale.customerId = targetCustomer.id;
                this.onCustomerSelected();
            }
        }).catch(() => {
            if (createdCustomer && createdCustomer.id) {
                if (!this.customers.some((c) => c.id === createdCustomer.id)) {
                    this.customers = [
                        {
                            id: createdCustomer.id,
                            name: createdCustomer.name,
                            customerType: createdCustomer.customerType,
                        } as CustomerDto,
                        ...this.customers,
                    ];
                }
                this.sale.customerId = createdCustomer.id;
                this.onCustomerSelected();
            }
        });
    }

    get allowDecimalQty(): boolean {
        const customer = this.customers.find((c) => c.id === this.sale.customerId);
        return allowsDecimalSaleQty(customer?.customerType);
    }

    get qtyMin(): number {
        return minSaleQty(this.allowDecimalQty);
    }

    get qtyMaxFractionDigits(): number {
        return qtyMaxFractionDigits(this.allowDecimalQty);
    }

    onCustomerSelected(): void {
        let roundedWholesaleQty = false;
        (this.sale.lines || []).forEach((line) => {
            if (line.productId) {
                this.applyUnitPrice(line);
            }
            const nextQty = roundSaleQty(line.quantity || 0, this.allowDecimalQty);
            if (nextQty !== line.quantity) {
                line.quantity = Math.max(this.qtyMin, nextQty);
                roundedWholesaleQty = true;
            }
        });
        if (roundedWholesaleQty) {
            this.messageService.add({
                severity: 'info',
                summary: 'Quantity',
                detail: 'Wholesale quantity was rounded to a whole number.',
            });
        }
    }

    onProductSelected(line: CreateSaleLineDto): void {
        if (!line.productId) {
            return;
        }
        this.applyUnitPrice(line);
        this.mergeDuplicateProductLine(line);
    }

    lineTotal(line: CreateSaleLineDto): number {
        return (line.quantity || 0) * (line.unitPrice || 0);
    }

    customerOptionLabel(customer: CustomerDto): string {
        if (!customer) {
            return '';
        }
        const typeLabel =
            customer.customerType === CustomerType.Wholesaler
                ? 'Wholesaler'
                : 'Direct';
        return `${customer.name || ''} — ${typeLabel}`;
    }

    save(): void {
        this.openPaymentDialog(false);
    }

    saveAndPrint(): void {
        this.openPaymentDialog(true);
    }

    confirmPaymentAndSave(): void {
        if (this.paidAmount == null || this.paidAmount < 0) {
            this.messageService.add({
                severity: 'warn',
                summary: 'Validation',
                detail: 'Enter the amount paid by the customer',
            });
            return;
        }

        const total = this.grandTotal;
        const paid = Math.round((Number(this.paidAmount) || 0) * 100) / 100;
        const change = Math.max(0, Math.round((paid - total) * 100) / 100);
        const appliedCash = Math.min(paid, total);

        // Fully paid (or overpaid with change) → cash sale for bill total.
        // Underpaid → cash + credit split; ledger posts both automatically.
        const paymentType =
            paid >= total ? PaymentType.Cash : PaymentType.Mixed;
        const cashAmount = paid >= total ? 0 : appliedCash;
        const cardAmount = 0;

        this.saving = true;

        const now = new Date();
        let saleDateValue: any = this.sale.saleDate;
        if (saleDateValue && typeof saleDateValue === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(saleDateValue)) {
            const timeStr = `${String(now.getHours()).padStart(2, '0')}:${String(now.getMinutes()).padStart(2, '0')}:${String(now.getSeconds()).padStart(2, '0')}`;
            saleDateValue = `${saleDateValue}T${timeStr}`;
        }

        this.saleService
            .create({
                customerId: this.sale.customerId,
                saleDate: saleDateValue || new Date().toISOString(),
                notes: this.sale.notes?.trim() || undefined,
                discountAmount: this.sale.discountAmount || 0,
                discountPercent: this.sale.discountPercent || 0,
                taxPercent: this.sale.taxPercent || 0,
                paymentType,
                cashAmount,
                cardAmount,
                lines: this.pendingLines.map((line) => ({
                    productId: line.productId,
                    quantity: line.quantity,
                    unitPrice: line.unitPrice || 0,
                })),
            })
            .then((created) => {
                const toast = sweetToast('sale', 'create');
                const summary =
                    change > 0
                        ? `Sweet! Sale sealed — return ${change.toFixed(2)} change.`
                        : this.remainingDue > 0
                          ? `Sweet! Sale sealed — ${this.remainingDue.toFixed(2)} on credit.`
                          : toast.summary;

                this.messageService.add({
                    ...toast,
                    summary,
                    detail: '',
                });
                this.paymentDialogVisible = false;
                this.saved.emit();
                this.onHide();

                if (this.printAfterSave && created?.id) {
                    setTimeout(() => {
                        this.openInvoicePrint(created.id, true);
                    }, 0);
                }
            })
            .catch((error) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: error?.message || 'Failed to create sale',
                });
            })
            .finally(() => {
                this.saving = false;
            });
    }

    private openPaymentDialog(printAfter: boolean): void {
        if (!this.sale.customerId) {
            this.messageService.add({
                severity: 'warn',
                summary: 'Validation',
                detail: 'Customer is required',
            });
            return;
        }
        if (!this.sale.saleDate) {
            this.messageService.add({
                severity: 'warn',
                summary: 'Validation',
                detail: 'Sale date is required',
            });
            return;
        }

        const lines = this.mergeLinesByProduct(
            (this.sale.lines || []).filter(
                (line) => line.productId && (line.quantity || 0) > 0
            )
        );
        this.sale.lines = lines.length ? [...lines] : [this.emptyLine()];
        if (!lines.length) {
            this.messageService.add({
                severity: 'warn',
                summary: 'Validation',
                detail: 'Add at least one product line',
            });
            return;
        }

        for (const line of lines) {
            line.quantity = roundSaleQty(line.quantity || 0, this.allowDecimalQty);
            if ((line.quantity || 0) < this.qtyMin) {
                this.messageService.add({
                    severity: 'warn',
                    summary: 'Validation',
                    detail: this.allowDecimalQty
                        ? 'Quantity must be greater than zero'
                        : 'Wholesale quantity must be a whole number',
                });
                return;
            }
            if (line.unitPrice == null || line.unitPrice < 0) {
                this.messageService.add({
                    severity: 'warn',
                    summary: 'Validation',
                    detail: 'Unit price must be zero or greater',
                });
                return;
            }
        }

        this.pendingLines = lines;
        this.printAfterSave = printAfter;
        this.paidAmount = this.grandTotal;
        this.paymentDialogVisible = true;
    }

    private openInvoicePrint(saleId: number, autoPrint: boolean): void {
        this.printingSaleId = saleId;
        this.printAutoPrint = autoPrint;
        this.printDialogVisible = true;
    }

    private getUnitPriceForCustomer(product: ProductDto): number {
        const customer = this.customers.find((c) => c.id === this.sale.customerId);
        const isWholesaler = customer?.customerType === CustomerType.Wholesaler;
        if (isWholesaler) {
            return product.wholesalePrice > 0
                ? product.wholesalePrice
                : product.price || 0;
        }
        return product.price || 0;
    }

    private applyUnitPrice(line: CreateSaleLineDto): void {
        const product = this.products.find((p) => p.id === line.productId);
        if (product) {
            line.unitPrice = this.getUnitPriceForCustomer(product);
        }
    }

    private mergeDuplicateProductLine(line: CreateSaleLineDto): void {
        const lines = this.sale.lines || [];
        const existing = lines.find(
            (l) => l !== line && l.productId === line.productId
        );
        if (!existing) {
            return;
        }

        existing.quantity = Number(
            ((existing.quantity || 0) + (line.quantity || 0)).toFixed(2)
        );
        this.applyUnitPrice(existing);

        const index = lines.indexOf(line);
        if (index < 0) {
            return;
        }
        if (lines.length > 1) {
            lines.splice(index, 1);
        } else {
            Object.assign(line, this.emptyLine());
        }

        this.messageService.add({
            severity: 'info',
            summary: 'Merged',
            detail: 'Same product combined into one line',
        });
    }

    private mergeLinesByProduct(
        lines: CreateSaleLineDto[]
    ): CreateSaleLineDto[] {
        const merged = new Map<number, CreateSaleLineDto>();
        for (const line of lines) {
            const existing = merged.get(line.productId);
            if (existing) {
                existing.quantity = Number(
                    ((existing.quantity || 0) + (line.quantity || 0)).toFixed(2)
                );
            } else {
                merged.set(line.productId, {
                    productId: line.productId,
                    quantity: line.quantity || 0,
                    unitPrice: line.unitPrice || 0,
                });
            }
        }
        return Array.from(merged.values());
    }

    private emptyLine(): CreateSaleLineDto {
        return {
            productId: null as any,
            quantity: 1,
            unitPrice: 0,
        };
    }

    private emptySale(): CreateSaleDto {
        const branch = this.branchContext.getCurrentBranch();
        return {
            customerId: null as any,
            saleDate: this.toDateInputValue(),
            notes: '',
            discountAmount: branch?.discountAmount ?? 0,
            discountPercent: branch?.discountPercent ?? 0,
            taxPercent: branch?.taxPercent ?? 0,
            paymentType: PaymentType.Cash,
            cashAmount: 0,
            cardAmount: 0,
            lines: [this.emptyLine()],
        };
    }

    private resetForm(): void {
        this.sale = this.emptySale();
        this.applyBranchPricing();
        this.saving = false;
        this.loading = false;
        this.paymentDialogVisible = false;
        this.paidAmount = 0;
        this.printAfterSave = false;
        this.pendingLines = [];
    }

    private applyBranchPricing(): void {
        const branch = this.branchContext.getCurrentBranch();
        this.sale.taxPercent = branch?.taxPercent ?? 0;
        this.sale.discountPercent = branch?.discountPercent ?? 0;
        this.sale.discountAmount = branch?.discountAmount ?? 0;
    }

    private toDateInputValue(date: Date = new Date()): string {
        const year = date.getFullYear();
        const month = `${date.getMonth() + 1}`.padStart(2, '0');
        const day = `${date.getDate()}`.padStart(2, '0');
        return `${year}-${month}-${day}`;
    }

    private loadLookups(): void {
        this.loading = true;
        Promise.all([
            this.saleService.getPosProducts(),
            this.saleService.getPosCustomers(true),
        ])
            .then(([products, customers]) => {
                this.products = products || [];
                this.customers = (customers || []).map((c) => ({
                    id: c.id,
                    name: c.name,
                    customerType: c.customerType,
                })) as CustomerDto[];
            })
            .catch((error) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: error?.message || 'Failed to load lookup data',
                });
            })
            .finally(() => {
                this.loading = false;
            });
    }
}
