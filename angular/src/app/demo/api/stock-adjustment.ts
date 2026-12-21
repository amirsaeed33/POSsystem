export enum StockAdjustmentReasons {
    Opening = 0,
    Damage = 1,
    Loss = 2,
    Recount = 3,
    Other = 4,
}

export interface StockAdjustmentLineDto {
    id: number;
    stockAdjustmentId: number;
    productId: number;
    productName?: string;
    quantityChange: number;
}

export interface StockAdjustmentDto {
    id: number;
    adjustmentDate: string | Date;
    reason: number;
    referenceNo?: string;
    notes?: string;
    lines?: StockAdjustmentLineDto[];
}

export interface CreateStockAdjustmentLineDto {
    productId: number;
    quantityChange: number;
}

export interface CreateStockAdjustmentDto {
    adjustmentDate: string | Date;
    reason: number;
    notes?: string;
    lines: CreateStockAdjustmentLineDto[];
}

export interface PagedStockAdjustmentResultRequestDto {
    keyword?: string;
    skipCount?: number;
    maxResultCount?: number;
}

export interface PagedResultDto<T> {
    items: T[];
    totalCount: number;
}

export interface StockCountSheetItemDto {
    productId: number;
    productName: string;
    barcode?: string;
    currentQuantity: number;
}

export interface ApplyStockCountLineDto {
    productId: number;
    countedQuantity: number;
}

export interface ApplyStockCountDto {
    adjustmentDate: string | Date;
    notes?: string;
    lines: ApplyStockCountLineDto[];
}
