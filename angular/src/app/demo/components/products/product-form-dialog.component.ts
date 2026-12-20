import {
    Component,
    EventEmitter,
    Input,
    OnChanges,
    Output,
    SimpleChanges,
} from '@angular/core';
import { MessageService } from 'primeng/api';
import { CreateProductDto, ProductDto } from 'src/app/demo/api/product';
import { CategoryDto } from 'src/app/demo/api/category';
import { BrandDto } from 'src/app/demo/api/brand';
import { UnitDto } from 'src/app/demo/api/unit';
import { BranchDto } from 'src/app/demo/api/branch';
import { ProductService } from 'src/app/demo/service/product.service';
import { CategoryService } from 'src/app/demo/service/category.service';
import { BrandService } from 'src/app/demo/service/brand.service';
import { UnitService } from 'src/app/demo/service/unit.service';
import { BranchService } from 'src/app/demo/service/branch.service';
import { BranchContextService } from 'src/app/demo/service/branch-context.service';
import { ProductModifierService } from 'src/app/demo/service/product-modifier.service';
import { PermissionService } from 'src/app/demo/service/permission.service';
import { PermissionNames } from 'src/app/demo/api/permission-names';
import { sweetToast } from 'src/app/demo/utils/sweet-toast';

export interface ProductSpecItem {
    key: string;
    value: string;
}

export interface ProductVariantDraft {
    name: string;
    /** Add-on amount when not included in base sale price. */
    extraPrice: number | null;
    includedInBasePrice: boolean;
}

@Component({
    selector: 'app-product-form-dialog',
    templateUrl: './product-form-dialog.component.html',
    styleUrls: ['./product-form-dialog.component.scss'],
})
export class ProductFormDialogComponent implements OnChanges {
    @Input() visible = false;
    @Input() productId: number | null = null;
    @Output() visibleChange = new EventEmitter<boolean>();
    @Output() saved = new EventEmitter<void>();
    @Output() manageDeal = new EventEmitter<ProductDto>();

    onManageDealProducts(): void {
        this.visible = false;
        this.visibleChange.emit(false);
        this.manageDeal.emit(this.product);
    }

    product: ProductDto = this.emptyProduct();
    specItems: ProductSpecItem[] = [];
    /** Draft variants for create (restaurant) — saved as a ProductModifier group. */
    variantGroupName = 'Size';
    variants: ProductVariantDraft[] = [];
    readonly sizeQuickOptions = ['Small', 'Medium', 'Large', 'XL'];
    categories: CategoryDto[] = [];
    brands: BrandDto[] = [];
    units: UnitDto[] = [];
    branches: BranchDto[] = [];
    selectedBranchIds: number[] = [];
    imagePreview = '';
    saving = false;
    loading = false;
    generatingDescription = false;
    canManageBranches = false;

    /** Plain strings — editable p-dropdown + optionValue fails to show the selected label. */
    readonly cardTagOptions: string[] = [
        '🔥 Hot Deal',
        '⭐ Best Seller',
        '🎉 Special Deal',
        '⚡ Verified',
        '👑 Signature',
        '✨ New',
    ];

    constructor(
        private productService: ProductService,
        private categoryService: CategoryService,
        private brandService: BrandService,
        private unitService: UnitService,
        private branchService: BranchService,
        private branchContext: BranchContextService,
        private productModifierService: ProductModifierService,
        private permissionService: PermissionService,
        private messageService: MessageService
    ) {}

    /** Variants UI only on restaurant create (edit uses Modifiers & Add-ons). */
    get showVariantsSection(): boolean {
        return this.isRestaurant && !this.productId;
    }

    get isRestaurant(): boolean {
        return this.branchContext.isRestaurant();
    }

    /** Restaurant with a short category list → chips instead of dropdown. */
    get useCategoryChips(): boolean {
        const count = (this.categories || []).length;
        return this.isRestaurant && count > 0 && count < 6;
    }

    get isPermanentGroceryCategory(): boolean {
        const category = (this.categories || []).find(
            (c) => c.id === this.product.categoryId
        );
        return (
            (category?.name || '').trim().toLowerCase() === 'permanent grocery'
        );
    }

    /** Restaurant grocery inventory: show cost / allow stock-oriented fields. */
    get isGroceryInventory(): boolean {
        return this.isRestaurant && this.isPermanentGroceryCategory;
    }

    get dialogTitle(): string {
        return this.productId ? 'Edit Product' : 'Create Product';
    }

    get profitPerUnit(): number {
        return (this.product.price || 0) - (this.product.costPrice || 0);
    }

    get profitMarginPercent(): number | null {
        if (!this.product.price) {
            return null;
        }
        return (this.profitPerUnit / this.product.price) * 100;
    }

    get allBranchIds(): number[] {
        return (this.branches || []).map((b) => b.id);
    }

    get isAllBranchesSelected(): boolean {
        const allIds = this.allBranchIds;
        if (!allIds.length) {
            return false;
        }
        if (this.selectedBranchIds.length !== allIds.length) {
            return false;
        }
        const selected = new Set(this.selectedBranchIds);
        return allIds.every((id) => selected.has(id));
    }

    get isFormValid(): boolean {
        return !this.getValidationMessage();
    }

    ngOnChanges(changes: SimpleChanges): void {
        if (changes['visible'] && this.visible) {
            this.canManageBranches = this.permissionService.isGranted(
                PermissionNames.Branches
            );
            this.resetForm();
            this.loadLookups().then(() => {
                if (this.productId) {
                    this.loadProduct(this.productId);
                } else {
                    this.selectDefaultBranch();
                }
            });
        }
    }

    onVisibleChange(visible: boolean): void {
        this.visible = visible;
        this.visibleChange.emit(visible);
    }

    onHide(): void {
        this.onVisibleChange(false);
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
            this.product.imageBase64 = result;
        };
        reader.readAsDataURL(file);
    }

    generateDescription(): void {
        const name = (this.product.name || '').trim();
        if (!name || this.generatingDescription) {
            if (!name) {
                this.messageService.add({
                    severity: 'warn',
                    summary: 'Name required',
                    detail: 'Enter a product name before generating a description.',
                });
            }
            return;
        }

        const category = (this.categories || []).find((c) => c.id === this.product.categoryId);
        this.generatingDescription = true;
        this.productService
            .generateDescription({
                name,
                categoryName: category?.name,
                isRestaurant: this.isRestaurant,
                price: this.product.price,
            })
            .then((description) => {
                if (description) {
                    this.product.description = description;
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Description ready',
                        detail: 'AI description filled in. You can edit it before saving.',
                        life: 2200,
                    });
                } else {
                    this.messageService.add({
                        severity: 'warn',
                        summary: 'No description',
                        detail: 'AI returned an empty description. Try again.',
                    });
                }
            })
            .catch((error) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: error?.message || 'Failed to generate description',
                });
            })
            .finally(() => {
                this.generatingDescription = false;
            });
    }

    onCategoryChange(catId?: number): void {
        if (!catId) return;
        const cat = this.categories.find((c) => c.id === catId);
        if (cat) {
            if (cat.defaultUnitId) {
                this.product.unitId = cat.defaultUnitId;
            }
            if (this.specItems.length === 0) {
                const nameLower = (cat.name || '').toLowerCase();
                if (nameLower.includes('solar') || nameLower.includes('panel')) {
                    this.applyPreset('solar');
                } else if (nameLower.includes('batter') || nameLower.includes('ups')) {
                    this.applyPreset('battery');
                } else if (nameLower.includes('mobile') || nameLower.includes('phone')) {
                    this.applyPreset('mobile');
                }
            }
        }
    }

    selectCategoryChip(categoryId: number): void {
        if (this.saving || this.product.categoryId === categoryId) {
            return;
        }
        this.product.categoryId = categoryId;
        this.onCategoryChange(categoryId);
    }

    save(createAnother = false): void {
        const validationMessage = this.getValidationMessage();
        if (validationMessage) {
            this.messageService.add({
                severity: 'warn',
                summary: 'Validation',
                detail: validationMessage,
            });
            return;
        }

        // Create-another only applies to the create popup.
        if (this.productId) {
            createAnother = false;
        }

        const name = (this.product.name || '').trim();
        let barcode = (this.product.barcode || '').trim();
        let price = Number(this.product.price);
        let wholesalePrice = Number(this.product.wholesalePrice);
        let costPrice = Number(this.product.costPrice);

        if (this.isPermanentGroceryCategory) {
            price = 0;
            wholesalePrice = 0;
            costPrice = 0;
        }
        let brandId = this.product.brandId;

        if (!barcode) {
            barcode = `${this.isRestaurant ? 'REST' : 'PRD'}-${Date.now()}`;
        }

        if (this.isRestaurant) {
            if (!brandId && this.brands.length > 0) {
                brandId = this.brands[0].id;
            }
            wholesalePrice = 0;
            // Menu dishes: optional estimated plate cost for Profit Report.
            // Grocery inventory: purchase/cost price for stock valuation.
            costPrice = Number.isFinite(costPrice) ? Math.max(0, costPrice) : 0;
            if (this.isGroceryInventory && price > 0 && price < costPrice) {
                this.messageService.add({
                    severity: 'warn',
                    summary: 'Validation',
                    detail: 'Selling price cannot be lower than the purchase price.',
                });
                return;
            }
            if (!this.isGroceryInventory && costPrice > 0 && price < costPrice) {
                this.messageService.add({
                    severity: 'warn',
                    summary: 'Validation',
                    detail: 'Selling price cannot be lower than the estimated plate cost.',
                });
                return;
            }
        } else {
            if (price < costPrice) {
                this.messageService.add({
                    severity: 'warn',
                    summary: 'Validation',
                    detail: 'Selling price cannot be lower than the cost price.',
                });
                return;
            }
            if (price < wholesalePrice) {
                this.messageService.add({
                    severity: 'warn',
                    summary: 'Validation',
                    detail: 'Selling price cannot be lower than the wholesale price.',
                });
                return;
            }
        }

        this.saving = true;
        const imageBase64 =
            this.product.imageBase64?.startsWith('data:image')
                ? this.product.imageBase64
                : undefined;

        const currentBranchId = this.branchContext.getBranchId();
        const assignment = {
            branchId: currentBranchId || undefined,
            branchIds: currentBranchId ? [currentBranchId] : [],
        };

        const specsJson = this.serializeSpecs();

        const request = this.productId
            ? this.productService.update({
                  ...this.product,
                  id: this.productId,
                  name,
                  barcode,
                  description: this.product.description?.trim() || undefined,
                  location: this.isRestaurant ? undefined : (this.product.location?.trim() || undefined),
                  price,
                  wholesalePrice,
                  costPrice,
                  alertQuantityLimit: this.isRestaurant ? 0 : Number(this.product.alertQuantityLimit),
                  brandId: brandId || undefined,
                  imageBase64,
                  specifications: specsJson,
                  cardTag: (this.product.cardTag || '').toString().trim() || undefined,
                  ...assignment,
              })
            : this.productService.create({
                  name,
                  description: (this.product.description?.trim() || name),
                  location: this.isRestaurant ? undefined : (this.product.location?.trim() || undefined),
                  barcode: barcode || undefined,
                  price,
                  wholesalePrice,
                  costPrice,
                  alertQuantityLimit: this.isRestaurant ? 0 : (this.product.alertQuantityLimit != null ? Number(this.product.alertQuantityLimit) : 10),
                  stockQuantity: this.isRestaurant ? 0 : (Number(this.product.stockQuantity) || 0),
                  categoryId: this.product.categoryId,
                  brandId: brandId || undefined,
                  unitId: this.product.unitId,
                  imageBase64,
                  specifications: specsJson,
                  cardTag: (this.product.cardTag || '').toString().trim() || undefined,
                  ...assignment,
              } as CreateProductDto);

        const wasCreate = !this.productId;
        const variantsToSave = wasCreate ? this.getNamedVariants() : [];
        const variantGroup = (this.variantGroupName || '').trim() || 'Variants';

        request
            .then(async (savedProduct) => {
                if (wasCreate && variantsToSave.length && savedProduct?.id) {
                    try {
                        await this.saveVariants(savedProduct.id, variantGroup, variantsToSave);
                    } catch (variantError: any) {
                        this.messageService.add({
                            severity: 'warn',
                            summary: 'Product saved',
                            detail:
                                variantError?.message ||
                                'Product was created but variants could not be saved. Use Modifiers & Add-ons to add them.',
                        });
                        this.saved.emit();
                        if (createAnother) {
                            this.resetForNextCreate();
                        } else {
                            this.onHide();
                        }
                        return;
                    }
                }

                this.messageService.add({
                    ...sweetToast(
                        'product',
                        wasCreate
                            ? createAnother
                              ? 'createAnother'
                              : 'create'
                            : 'update',
                        name
                    ),
                });
                this.saved.emit();
                if (createAnother) {
                    this.resetForNextCreate();
                } else {
                    this.onHide();
                }
            })
            .catch((error) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: error?.message || 'Failed to save product',
                });
            })
            .finally(() => {
                this.saving = false;
            });
    }

    addVariant(name = ''): void {
        this.variants.push({
            name,
            extraPrice: null,
            includedInBasePrice: this.variants.length === 0,
        });
    }

    isSizeSelected(size: string): boolean {
        const key = (size || '').trim().toLowerCase();
        return this.variants.some((v) => (v.name || '').trim().toLowerCase() === key);
    }

    toggleSizeChip(size: string): void {
        const key = (size || '').trim().toLowerCase();
        const index = this.variants.findIndex(
            (v) => (v.name || '').trim().toLowerCase() === key
        );
        if (index >= 0) {
            this.variants.splice(index, 1);
            return;
        }
        this.variants.push({
            name: size,
            extraPrice: null,
            includedInBasePrice: this.variants.length === 0,
        });
    }

    removeVariant(index: number): void {
        this.variants.splice(index, 1);
    }

    onVariantIncludedChange(variant: ProductVariantDraft, included: boolean): void {
        variant.includedInBasePrice = included;
        if (included) {
            variant.extraPrice = null;
        } else if (variant.extraPrice == null) {
            variant.extraPrice = 0;
        }
    }

    getVariantPriceHint(variant: ProductVariantDraft): string {
        if (variant.includedInBasePrice) {
            const sale = Number(this.product.price);
            if (Number.isFinite(sale) && sale > 0) {
                return `Uses sale price (${sale.toFixed(0)})`;
            }
            return 'Uses sale price';
        }
        const extra = Number(variant.extraPrice);
        if (!Number.isFinite(extra) || extra <= 0) {
            return 'Free add-on';
        }
        return `+ ${extra.toFixed(0)} on sale price`;
    }

    private getNamedVariants(): ProductVariantDraft[] {
        return (this.variants || []).filter((v) => (v.name || '').trim().length > 0);
    }

    private async saveVariants(
        productId: number,
        groupName: string,
        drafts: ProductVariantDraft[]
    ): Promise<void> {
        const sale = Number(this.product.price);
        const salePrice = Number.isFinite(sale) && sale > 0 ? sale : 0;
        const options = drafts.map((v) => {
            const included = !!v.includedInBasePrice;
            const extra = Number(v.extraPrice);
            return {
                name: v.name.trim(),
                price: included
                    ? salePrice
                    : Number.isFinite(extra)
                      ? Math.max(0, extra)
                      : 0,
                isIncludedInBasePrice: included,
                isDefault: included,
            };
        });

        await this.productModifierService.createGroup({
            productId,
            name: groupName,
            minSelection: 0,
            maxSelection: 1,
            isRequired: false,
            options,
        });
    }

    /** Keep category/brand/unit/etc.; clear image, name, and selling price for the next product. */
    private resetForNextCreate(): void {
        this.product = {
            ...this.product,
            id: 0,
            name: '',
            barcode: '',
            description: '',
            price: null as any,
            imagePath: undefined,
            imageBase64: undefined,
        };
        this.imagePreview = '';
        this.variantGroupName = 'Size';
        this.variants = [];
    }

    private getValidationMessage(): string | null {
        if (!(this.product.name || '').trim()) {
            return 'Name is required.';
        }
        if (this.isPermanentGroceryCategory) {
            // Permanent grocery items do not have sell or purchase price in this form
        } else if (this.product.price == null || Number(this.product.price) <= 0) {
            return 'Price is required.';
        }
        if (!this.isRestaurant && (this.product.wholesalePrice == null || Number(this.product.wholesalePrice) < 0)) {
            return 'Wholesale price is required.';
        }
        if (!this.isRestaurant && (this.product.costPrice == null || Number(this.product.costPrice) < 0)) {
            return 'Purchase price is required.';
        }
        if (!this.isRestaurant && this.productId && (this.product.alertQuantityLimit == null || Number(this.product.alertQuantityLimit) < 0)) {
            return 'Alert quantity limit is required.';
        }
        if (!this.isRestaurant && !this.productId && this.product.stockQuantity != null && Number(this.product.stockQuantity) < 0) {
            return 'Current quantity cannot be negative.';
        }
        if (!this.isRestaurant && !this.productId && this.product.alertQuantityLimit != null && Number(this.product.alertQuantityLimit) < 0) {
            return 'Alert quantity limit cannot be negative.';
        }
        if (!this.product.categoryId) {
            return 'Category is required.';
        }
        if (!this.isRestaurant && !this.product.brandId) {
            return 'Brand is required.';
        }
        if (!this.product.unitId) {
            return 'Unit is required.';
        }
        return null;
    }

    private emptyProduct(): ProductDto {
        return {
            id: 0,
            name: '',
            description: '',
            location: '',
            barcode: '',
            price: null as any,
            wholesalePrice: null as any,
            costPrice: null as any,
            profitPerUnit: 0,
            stockProfit: 0,
            stockQuantity: 0,
            alertQuantityLimit: 10,
            categoryId: null as any,
            brandId: null as any,
            unitId: null as any,
            imagePath: undefined,
            imageBase64: undefined,
            branchIds: [],
            cardTag: undefined,
        };
    }

    private resetForm(): void {
        this.product = this.emptyProduct();
        this.specItems = [];
        this.variantGroupName = 'Size';
        this.variants = [];
        this.selectedBranchIds = [];
        this.imagePreview = '';
        this.saving = false;
        this.loading = false;
    }

    /** Pre-select current location when creating a product. */
    private selectDefaultBranch(): void {
        if (!this.canManageBranches || !this.branches?.length) {
            return;
        }

        const currentId = this.branchContext.getBranchId();
        const selected =
            this.branches.find((b) => b.id === currentId) || this.branches[0];

        if (selected?.id) {
            this.selectedBranchIds = [selected.id];
        }
    }

    private async loadLookups(): Promise<void> {
        this.loading = true;
        try {
            const requests: Promise<any>[] = [
                this.categoryService.getLookup(),
                this.brandService.getLookup(),
                this.unitService.getLookup(),
            ];
            if (this.canManageBranches) {
                requests.push(this.branchService.getLookup());
            }

            const results = await Promise.all(requests);
            this.categories = results[0] || [];
            this.brands = results[1] || [];
            this.units = results[2] || [];
            this.branches = this.canManageBranches ? results[3] || [] : [];
        } catch (error: any) {
            this.messageService.add({
                severity: 'error',
                summary: 'Error',
                detail: error?.message || 'Failed to load lookup data',
            });
        } finally {
            if (!this.productId) {
                this.loading = false;
            }
        }
    }

    private loadProduct(id: number): void {
        this.loading = true;
        this.productService
            .get(id)
            .then((product) => {
                this.product = { ...product, imageBase64: undefined };
                this.specItems = this.parseSpecs(product.specifications);
                this.selectedBranchIds = product.branchIds?.length
                    ? [...product.branchIds]
                    : product.branchId
                      ? [product.branchId]
                      : [];
                this.imagePreview = this.productService.getImageUrl(product.imagePath);
            })
            .catch((error) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: error?.message || 'Failed to load product',
                });
                this.onHide();
            })
            .finally(() => {
                this.loading = false;
            });
    }

    addSpecItem(key: string = '', value: string = ''): void {
        this.specItems.push({ key: key.trim(), value: value.trim() });
    }

    removeSpecItem(index: number): void {
        this.specItems.splice(index, 1);
    }

    applyPreset(presetType: string): void {
        const presets: Record<string, string[]> = {
            solar: ['Wattage / Capacity', 'Cell Type', 'Efficiency', 'Dimensions (L x W x H)', 'Weight', 'Max Voltage (Voc)', 'Warranty'],
            battery: ['Capacity (Ah)', 'Battery Type (Water/Dry/Gel/Lithium)', 'Voltage', 'Weight', 'Dimensions', 'Warranty'],
            mobile: ['RAM', 'Storage / ROM', 'Processor / Chipset', 'Rear Camera', 'Front Camera', 'Battery Capacity', 'Screen Size', 'PTA Status'],
            general: ['Model / Series', 'Color', 'Material', 'Weight', 'Dimensions', 'Warranty'],
        };
        const keys = presets[presetType] || [];
        keys.forEach((k) => {
            if (!this.specItems.some((item) => item.key.toLowerCase() === k.toLowerCase())) {
                this.specItems.push({ key: k, value: '' });
            }
        });
    }

    parseSpecs(raw?: string): ProductSpecItem[] {
        if (!raw) return [];
        try {
            const parsed = JSON.parse(raw);
            if (Array.isArray(parsed)) {
                return parsed
                    .map((item: any) => ({
                        key: item.key || item.name || item.title || '',
                        value: item.value || item.val || '',
                    }))
                    .filter((i) => i.key || i.value);
            } else if (typeof parsed === 'object') {
                return Object.keys(parsed)
                    .map((k) => ({
                        key: k,
                        value: String(parsed[k] ?? ''),
                    }))
                    .filter((i) => i.key || i.value);
            }
        } catch {
            const lines = raw.split('\n');
            const items: ProductSpecItem[] = [];
            for (const line of lines) {
                const idx = line.indexOf(':');
                if (idx > -1) {
                    items.push({
                        key: line.substring(0, idx).trim(),
                        value: line.substring(idx + 1).trim(),
                    });
                }
            }
            return items.filter((i) => i.key || i.value);
        }
        return [];
    }

    serializeSpecs(): string | undefined {
        if (this.isRestaurant) {
            return undefined;
        }
        const valid = this.specItems
            .map((i) => ({ key: (i.key || '').trim(), value: (i.value || '').trim() }))
            .filter((i) => i.key && i.value);
        return valid.length ? JSON.stringify(valid) : undefined;
    }
}
