import {
  isWholeQuantity,
  parseCountedQuantity,
  parseQuantity,
  purchaseLineAmount,
  type QuantityParseResult,
} from '../../../calculations/quantity'
import { groupThousands } from '../../../shared/format/money'
import type { ProductSummary } from '../catalog/products/productsApi'
import type { StockDocumentKind, StockDocumentRequest } from './inventoryApi'

// ProductPricing.MaxSalePrice ở máy chủ (INVALID_STOCK_UNIT_PRICE)
const maxUnitPrice = 999_999_999

/** Một dòng M24. `bookQuantity`: tồn sổ lúc thêm dòng, gửi lên để máy chủ biết tồn có đổi trong lúc kiểm không. */
export interface StockLineValues {
  readonly product: ProductSummary
  readonly quantity: string
  /** Chỉ chữ số; kiểm kho không có giá. */
  readonly unitPriceDigits: string
  readonly bookQuantity: string
}

export interface StockDocumentValues {
  readonly kind: StockDocumentKind
  readonly supplierName: string
  readonly note: string
  /** "Trả tiền từ quỹ", chỉ phiếu nhập; trống là không trả từ quỹ. */
  readonly fundId: number | null
  readonly lines: readonly StockLineValues[]
}

export interface StockLineErrors {
  quantity?: string
  unitPrice?: string
}

export interface StockDocumentErrors {
  lines?: string
  byProductId: Partial<Record<number, StockLineErrors>>
}

export function hasErrors(errors: StockDocumentErrors): boolean {
  return errors.lines !== undefined || Object.keys(errors.byProductId).length > 0
}

/** Kiểm kho không có giá; nhập hàng và tồn ban đầu có giá một đơn vị (giá vốn). */
export function hasUnitPrice(kind: StockDocumentKind): boolean {
  return kind !== 'STOCKTAKE'
}

/** Kiểm kho, tồn ban đầu nhập số đếm thực tế, cho phép 0 (M24). */
export function isCountedQuantity(kind: StockDocumentKind): boolean {
  return kind !== 'PURCHASE'
}

/** Số lượng đã kiểm tra, hoặc câu báo lỗi theo mục 5.3 (kiểm kho, tồn ban đầu cho phép 0). */
export function parseLineQuantity(
  kind: StockDocumentKind,
  line: StockLineValues,
): QuantityParseResult {
  const parsed = isCountedQuantity(kind)
    ? parseCountedQuantity(line.quantity)
    : parseQuantity(line.quantity)
  if (parsed.ok && !line.product.allowsFractionalQuantity && !isWholeQuantity(parsed.quantity)) {
    return { ok: false, message: 'Hàng này chỉ nhận số lượng nguyên' }
  }
  return parsed
}

export function validateStockDocument(values: StockDocumentValues): StockDocumentErrors {
  const errors: StockDocumentErrors = { byProductId: {} }
  if (values.lines.length === 0) {
    errors.lines = 'Thêm ít nhất một hàng'
  }
  for (const line of values.lines) {
    const lineErrors: StockLineErrors = {}
    const quantity = parseLineQuantity(values.kind, line)
    if (!quantity.ok) {
      lineErrors.quantity = quantity.message
    }
    if (hasUnitPrice(values.kind)) {
      const unitPriceError = unitPriceErrorOf(line.unitPriceDigits)
      if (unitPriceError !== '') {
        lineErrors.unitPrice = unitPriceError
      }
    }
    if (Object.keys(lineErrors).length > 0) {
      errors.byProductId[line.product.id] = lineErrors
    }
  }
  return errors
}

function unitPriceErrorOf(digits: string): string {
  if (digits === '') {
    return 'Nhập giá, hàng tặng thì nhập 0'
  }
  return Number(digits) > maxUnitPrice ? `Giá tối đa ${groupThousands(String(maxUnitPrice))}đ` : ''
}

/** Thành tiền một dòng; null khi số lượng hoặc giá chưa hợp lệ. */
export function lineAmountOf(kind: StockDocumentKind, line: StockLineValues): bigint | null {
  const quantity = parseLineQuantity(kind, line)
  if (!quantity.ok || line.unitPriceDigits === '') {
    return null
  }
  return purchaseLineAmount(quantity.quantity, Number(line.unitPriceDigits))
}

/** Tổng phiếu = cộng thành tiền các dòng hợp lệ; máy chủ tính lại khi lưu. */
export function totalAmountOf(values: StockDocumentValues): bigint {
  return values.lines.reduce((total, line) => total + (lineAmountOf(values.kind, line) ?? 0n), 0n)
}

/** Chỉ gọi khi validateStockDocument không có lỗi. */
export function toStockDocumentRequest(
  values: StockDocumentValues,
  idempotencyKey: string,
): StockDocumentRequest {
  const isPurchase = values.kind === 'PURCHASE'
  return {
    idempotencyKey,
    kind: values.kind,
    supplierName: isPurchase ? trimmedOrNull(values.supplierName) : null,
    note: trimmedOrNull(values.note),
    fundId: isPurchase ? values.fundId : null,
    lines: values.lines.map((line) => {
      const quantity = parseLineQuantity(values.kind, line)
      if (!quantity.ok) {
        throw new Error('Gọi validateStockDocument trước khi gửi phiếu.')
      }
      return {
        productId: line.product.id,
        quantity: quantity.quantity,
        unitPrice: hasUnitPrice(values.kind) ? Number(line.unitPriceDigits) : null,
        bookQuantity: isCountedQuantity(values.kind) ? line.bookQuantity : null,
      }
    }),
  }
}

function trimmedOrNull(text: string): string | null {
  const trimmed = text.trim()
  return trimmed === '' ? null : trimmed
}
