import type { OrderDetail, PaymentOptions, SalesCatalog, SalesProduct } from './salesApi'

/** Dữ liệu mẫu cho test các màn bán hàng, theo đúng kiểu API trả về. */
export function salesProduct(
  overrides: Partial<SalesProduct> & Pick<SalesProduct, 'id' | 'name'>,
): SalesProduct {
  return {
    code: `SP${String(overrides.id).padStart(6, '0')}`,
    categoryId: 1,
    unaccentedName: overrides.name.toLowerCase(),
    salePrice: 50_000,
    discountType: null,
    discountAmount: null,
    discountPercent: null,
    discountedPrice: 50_000,
    unit: null,
    allowsFractionalQuantity: false,
    requiresPriceAtSale: false,
    stockQuantity: null,
    ...overrides,
  }
}

export const carWash = salesProduct({ id: 1, name: 'Rửa xe máy', unaccentedName: 'rua xe may' })

export const repair = salesProduct({
  id: 2,
  name: 'Sửa chữa',
  unaccentedName: 'sua chua',
  salePrice: 0,
  discountedPrice: 0,
  requiresPriceAtSale: true,
})

export const salesCatalog: SalesCatalog = {
  categories: [{ id: 1, parentId: null, name: 'Rửa xe', sortOrder: 1 }],
  products: [carWash, repair],
}

export const paymentOptions: PaymentOptions = {
  paymentMethods: [
    { id: 1, name: 'Tiền mặt', kind: 'CASH', defaultFundId: 10 },
    { id: 2, name: 'Chuyển khoản', kind: 'BANK_TRANSFER', defaultFundId: null },
  ],
  accounts: [{ id: 20, name: 'Tài khoản A', isDefault: true }],
}

export function orderDetail(overrides: Partial<OrderDetail> = {}): OrderDetail {
  return {
    id: 7,
    orderCode: 'DH000007',
    invoiceCode: null,
    clientOrderId: 'client-1',
    status: 'DRAFT',
    version: 1,
    licensePlate: null,
    customerName: null,
    customerPhone: null,
    totalListAmount: 100_000,
    totalLineAmount: 100_000,
    orderDiscountType: null,
    orderDiscountPercent: null,
    orderDiscountAmount: 0,
    amountDue: 100_000,
    cashReceived: 0,
    changeAmount: 0,
    customerId: null,
    debtAmount: 0,
    createdAt: '2026-12-06T03:00:00Z',
    createdByName: 'Lan',
    completedAt: null,
    collectedById: null,
    collectedByName: null,
    cancelledAt: null,
    cancelledByName: null,
    cancelReason: null,
    recreatedFromOrderId: null,
    lines: [],
    payments: [],
    debtCollections: [],
    remainingDebt: 0,
    ...overrides,
  }
}
