import { CustomerType } from 'src/app/demo/api/customer';

/** Retail (direct) sales can use decimal qty such as 0.5 or 1.5. Wholesale and deals stay whole numbers. */
export function allowsDecimalSaleQty(
    customerType?: number | null,
    isDeal = false
): boolean {
    if (isDeal) {
        return false;
    }

    return customerType !== CustomerType.Wholesaler;
}

export function minSaleQty(allowDecimal: boolean): number {
    return allowDecimal ? 0.01 : 1;
}

export function roundSaleQty(qty: number, allowDecimal: boolean): number {
    const value = Number(qty) || 0;
    if (!allowDecimal) {
        return Math.round(value);
    }

    return Math.round(value * 100) / 100;
}

export function qtyMaxFractionDigits(allowDecimal: boolean): number {
    return allowDecimal ? 2 : 0;
}
