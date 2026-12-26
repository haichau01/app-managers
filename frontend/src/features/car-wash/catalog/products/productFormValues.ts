import { parseScaledDecimal } from '../../../../calculations/money'
import {
  discountedPrice,
  isZeroDiscount,
  type ProductDiscount,
} from '../../../../calculations/productPricing'
import {
  decimalInputToApi,
  formatDecimal,
  groupThousands,
  isWellFormedNumberInput,
} from '../../../../shared/format/money'
import type { DiscountType, ProductRequest, ProductStatus, ProductSummary } from './productsApi'

// mục 5.2 và 9.3
export const maxNameLength = 100
export const maxUnitLength = 20
const maxSalePrice = 999_999_999n
const costPriceDecimalPlaces = 4
const percentDecimalPlaces = 2

export const unitSuggestions = ['lần', 'lít', 'cái', 'chai', 'bộ'] as const

/** Giá trị đang gõ trên form M11. Tiền giữ chữ số; phần trăm, giá vốn giữ như người dùng gõ ("33,33"). */
export interface ProductFormValues {
  readonly categoryId: number | null
  readonly name: string
  readonly salePrice: string
  /** Kiểu đang chọn; ô mức giảm trống là không giảm. */
  readonly discountType: DiscountType
  readonly discountValue: string
  readonly unit: string
  readonly allowsFractionalQuantity: boolean
  readonly requiresPriceAtSale: boolean
  readonly costPrice: string
  readonly status: ProductStatus
}

export type ProductField =
  'name' | 'categoryId' | 'salePrice' | 'discountValue' | 'unit' | 'costPrice'

export const productFieldOrder: readonly ProductField[] = [
  'name',
  'categoryId',
  'salePrice',
  'discountValue',
  'unit',
  'costPrice',
]

/** Form trống; danh mục tự điền danh mục đang mở (5.2). */
export function emptyProductForm(categoryId: number | null): ProductFormValues {
  return {
    categoryId,
    name: '',
    salePrice: '',
    discountType: 'AMOUNT',
    discountValue: '',
    unit: '',
    allowsFractionalQuantity: false,
    requiresPriceAtSale: false,
    costPrice: '',
    status: 'ON_SALE',
  }
}

/** Form sửa điền sẵn từ hàng hoá đã lưu. */
export function productFormFrom(product: ProductSummary): ProductFormValues {
  return {
    categoryId: product.categoryId,
    name: product.name,
    salePrice: String(product.salePrice),
    discountType: product.discountType ?? 'AMOUNT',
    discountValue: discountValueOf(product),
    unit: product.unit ?? '',
    allowsFractionalQuantity: product.allowsFractionalQuantity,
    requiresPriceAtSale: product.requiresPriceAtSale,
    costPrice: product.costPrice === '0' ? '' : formatDecimal(product.costPrice),
    status: product.status,
  }
}

/** Nhân đôi: mọi ô như hàng hoá gốc, tên thêm chữ để phân biệt. */
export function duplicateProductForm(product: ProductSummary): ProductFormValues {
  const suffix = ' (bản sao)'
  return {
    ...productFormFrom(product),
    name: `${product.name.slice(0, maxNameLength - suffix.length)}${suffix}`,
    status: 'ON_SALE',
  }
}

function discountValueOf(product: ProductSummary): string {
  if (product.discountType === 'AMOUNT') {
    return String(product.discountAmount ?? '')
  }
  if (product.discountType === 'PERCENT') {
    return formatDecimal(product.discountPercent ?? '')
  }
  return ''
}

/** Giảm giá sẽ lưu: trống khi nhập giá lúc bán (T34), ô mức giảm trống hoặc giảm 0 (T38). */
function discountOf(values: ProductFormValues): ProductDiscount | null {
  if (values.requiresPriceAtSale || values.discountValue.trim() === '') {
    return null
  }
  const discount: ProductDiscount =
    values.discountType === 'AMOUNT'
      ? { type: 'AMOUNT', amount: BigInt(values.discountValue) }
      : { type: 'PERCENT', percent: decimalInputToApi(values.discountValue) }
  return isZeroDiscount(discount) ? null : discount
}

/** Ô Giá sau giảm: chỉ để xem, máy chủ tính lại khi lưu. Chưa có giá bán thì không có gì để xem. */
export type DiscountedPricePreview =
  | { readonly kind: 'NO_PRICE' }
  | { readonly kind: 'INVALID_DISCOUNT' }
  | { readonly kind: 'PRICE'; readonly price: bigint; readonly hasDiscount: boolean }

export function previewDiscountedPrice(values: ProductFormValues): DiscountedPricePreview {
  if (values.salePrice === '') {
    return { kind: 'NO_PRICE' }
  }
  const discount = discountOf(values)
  const price = discountedPrice(BigInt(values.salePrice), discount)
  return price === null
    ? { kind: 'INVALID_DISCOUNT' }
    : { kind: 'PRICE', price, hasDiscount: discount !== null }
}

/** Kiểm tra trước khi gửi, theo bảng mục 5.2; máy chủ kiểm tra lại. */
export function validateProductForm(
  values: ProductFormValues,
): Partial<Record<ProductField, string>> {
  const errors: Partial<Record<ProductField, string>> = {}
  if (values.name.trim() === '') {
    errors.name = 'Nhập tên hàng hoá'
  }
  if (values.categoryId === null) {
    errors.categoryId = 'Chọn danh mục'
  }
  if (values.salePrice === '') {
    errors.salePrice = 'Nhập giá bán'
  } else if (BigInt(values.salePrice) > maxSalePrice) {
    errors.salePrice = `Giá bán tối đa ${groupThousands(String(maxSalePrice))}đ`
  } else if (!isValidDiscount(values)) {
    errors.discountValue =
      values.discountType === 'AMOUNT'
        ? 'Giảm giá VNĐ phải từ 0 đến giá bán'
        : 'Giảm giá % từ 0 đến 100, tối đa 2 số lẻ'
  }
  if (!isValidCostPrice(values.costPrice)) {
    errors.costPrice = 'Giá vốn là số từ 0, tối đa 4 số lẻ'
  }
  return errors
}

function isValidDiscount(values: ProductFormValues): boolean {
  const isPercentText = values.discountType === 'PERCENT' && values.discountValue.trim() !== ''
  if (isPercentText && !isWellFormedNumberInput(values.discountValue)) {
    return false
  }
  return previewDiscountedPrice(values).kind !== 'INVALID_DISCOUNT'
}

function isValidCostPrice(costPrice: string): boolean {
  if (costPrice.trim() === '') {
    return true
  }
  return (
    isWellFormedNumberInput(costPrice) &&
    parseScaledDecimal(decimalInputToApi(costPrice), costPriceDecimalPlaces) !== null
  )
}

/** Thân yêu cầu gửi máy chủ. Chỉ gọi sau khi validateProductForm không còn lỗi. */
export function toProductRequest(values: ProductFormValues): ProductRequest {
  const discount = discountOf(values)
  const unit = values.unit.trim()
  return {
    categoryId: values.categoryId ?? 0,
    name: values.name.trim(),
    salePrice: Number(values.salePrice),
    discountType: discount?.type ?? null,
    discountAmount: discount?.type === 'AMOUNT' ? Number(discount.amount) : null,
    discountPercent: discount?.type === 'PERCENT' ? discount.percent : null,
    unit: unit === '' ? null : unit,
    allowsFractionalQuantity: values.allowsFractionalQuantity,
    requiresPriceAtSale: values.requiresPriceAtSale,
    costPrice: values.costPrice.trim() === '' ? '0' : decimalInputToApi(values.costPrice),
  }
}

/** M11: đổi giá thì ghi chú "Chỉ áp dụng khi thêm vào đơn từ bây giờ". */
export function changesSellingPrice(saved: ProductSummary, values: ProductFormValues): boolean {
  const request = toProductRequest(values)
  return (
    request.salePrice !== saved.salePrice ||
    request.discountType !== saved.discountType ||
    request.discountAmount !== saved.discountAmount ||
    !isSamePercent(request.discountPercent, saved.discountPercent)
  )
}

/** "33.30" và "33.3" là cùng một mức giảm. */
function isSamePercent(typed: string | null, saved: string | null): boolean {
  if (typed === null || saved === null) {
    return typed === saved
  }
  return (
    parseScaledDecimal(typed, percentDecimalPlaces) ===
    parseScaledDecimal(saved, percentDecimalPlaces)
  )
}
