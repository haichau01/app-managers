import {
  priceOrder,
  type LineDiscount,
  type OrderDiscount,
  type OrderPricingResult,
} from '../../../../calculations/orderPricing'
import { isWholeQuantity, stepQuantity } from '../../../../calculations/quantity'
import type { OrderDetail, OrderRequest, SalesProduct } from '../salesApi'

/**
 * Đơn đang nhập trên máy này (M03–M06), lưu ngay xuống máy sau mỗi thay đổi (4.10, F38). Tiền là số đồng, phần trăm và số
 * lượng là chuỗi như JSON của API, để lưu và gửi đi không qua số thực.
 */
export interface DraftOrder {
  /** Đơn đang nhập chỉ hiện lại với đúng người đã nhập (mục 3.3). */
  readonly userId: number
  /** Mã chống trùng của đơn, sinh khi bắt đầu đơn, giữ suốt đời đơn (4.3). */
  readonly clientOrderId: string
  /** Có khi đơn đã Lưu tạm lên máy chủ. */
  readonly saved: SavedDraft | null
  readonly licensePlate: string
  readonly customerName: string
  readonly customerPhone: string
  readonly orderDiscount: DraftOrderDiscount | null
  readonly lines: readonly DraftOrderLine[]
  /** Mã lần thanh toán: sinh khi mở M06; đã gửi mà chưa rõ kết quả thì giữ nguyên, kể cả khi mở lại app (4.3). */
  readonly paymentAttemptId: string | null
}

export interface SavedDraft {
  readonly orderId: number
  readonly orderCode: string
  readonly version: number
}

export type DraftOrderDiscount =
  | { readonly type: 'AMOUNT'; readonly amount: number }
  | { readonly type: 'PERCENT'; readonly percent: string }

export type DraftLineDiscount =
  | { readonly type: 'AMOUNT'; readonly amount: number }
  | { readonly type: 'PERCENT'; readonly percent: string }
  | { readonly type: 'NEW_PRICE'; readonly newPrice: number }

export interface DraftOrderLine {
  /** Khoá của dòng trên máy, để sửa đúng dòng khi có hai dòng cùng hàng hoá (F08). */
  readonly key: string
  /** Id dòng trên máy chủ khi đơn đã Lưu tạm: dòng đó giữ đơn giá đã lưu (6.1 quy tắc 11). */
  readonly lineId: number | null
  readonly productId: number
  readonly productName: string
  readonly unit: string | null
  readonly allowsFractionalQuantity: boolean
  readonly requiresPriceAtSale: boolean
  readonly quantity: string
  readonly unitPrice: number
  readonly discount: DraftLineDiscount | null
  /** Ghi chú, hoặc nội dung công việc của hàng hoá nhập giá khi bán (M05). */
  readonly note: string
}

/** Các thay đổi của đơn đang nhập. Khoá mới, mã mới do người gọi sinh, để reducer là hàm thuần. */
export type DraftOrderAction =
  | { readonly type: 'addProduct'; readonly product: SalesProduct; readonly key: string }
  | { readonly type: 'addLine'; readonly line: DraftOrderLine }
  | { readonly type: 'updateLine'; readonly line: DraftOrderLine }
  | { readonly type: 'removeLine'; readonly key: string }
  | { readonly type: 'restoreLine'; readonly line: DraftOrderLine; readonly index: number }
  | {
      readonly type: 'setContact'
      readonly licensePlate: string
      readonly customerName: string
      readonly customerPhone: string
    }
  | { readonly type: 'setOrderDiscount'; readonly discount: DraftOrderDiscount | null }
  | { readonly type: 'startPayment'; readonly paymentAttemptId: string }
  | { readonly type: 'renewPaymentAttempt'; readonly paymentAttemptId: string }

export function createDraftOrder(userId: number, clientOrderId: string): DraftOrder {
  return {
    userId,
    clientOrderId,
    saved: null,
    licensePlate: '',
    customerName: '',
    customerPhone: '',
    orderDiscount: null,
    lines: [],
    paymentAttemptId: null,
  }
}

export function draftOrderReducer(draft: DraftOrder, action: DraftOrderAction): DraftOrder {
  switch (action.type) {
    case 'addProduct':
      return addProduct(draft, action.product, action.key)
    case 'addLine':
      return { ...draft, lines: [...draft.lines, action.line] }
    case 'updateLine':
      return {
        ...draft,
        lines: draft.lines.map((line) => (line.key === action.line.key ? action.line : line)),
      }
    case 'removeLine':
      return { ...draft, lines: draft.lines.filter((line) => line.key !== action.key) }
    case 'restoreLine': {
      const lines = [...draft.lines]
      lines.splice(Math.min(action.index, lines.length), 0, action.line)
      return { ...draft, lines }
    }
    case 'setContact':
      return {
        ...draft,
        licensePlate: action.licensePlate,
        customerName: action.customerName,
        customerPhone: action.customerPhone,
      }
    case 'setOrderDiscount':
      return { ...draft, orderDiscount: action.discount }
    case 'startPayment':
      // Mã lần thanh toán cũ còn thì giữ: lần gửi trước có thể đã tới máy chủ (4.3)
      return draft.paymentAttemptId === null
        ? { ...draft, paymentAttemptId: action.paymentAttemptId }
        : draft
    case 'renewPaymentAttempt':
      // Máy chủ báo mã đã dùng cho đơn khác (PAYMENT_ATTEMPT_REUSED): lần cũ chắc chắn không thuộc đơn này
      return { ...draft, paymentAttemptId: action.paymentAttemptId }
  }
}

/** Dòng mới của hàng hoá, áp giảm giá mặc định (4.2). Giảm 0 coi như không giảm (T38). */
export function newLineOf(product: SalesProduct, key: string): DraftOrderLine {
  return {
    key,
    lineId: null,
    productId: product.id,
    productName: product.name,
    unit: product.unit,
    allowsFractionalQuantity: product.allowsFractionalQuantity,
    requiresPriceAtSale: product.requiresPriceAtSale,
    quantity: '1',
    unitPrice: product.salePrice,
    discount: defaultDiscountOf(product),
    note: '',
  }
}

/** Mở đơn lưu tạm từ máy chủ (M08 → M04, Huỷ và tạo lại). */
export function draftFromOrder(userId: number, order: OrderDetail): DraftOrder {
  return {
    userId,
    clientOrderId: order.clientOrderId,
    saved: { orderId: order.id, orderCode: order.orderCode, version: order.version },
    licensePlate: order.licensePlate ?? '',
    customerName: order.customerName ?? '',
    customerPhone: order.customerPhone ?? '',
    orderDiscount: orderDiscountOf(order),
    lines: order.lines.map((line) => ({
      key: `line-${String(line.id)}`,
      lineId: line.id,
      productId: line.productId,
      productName: line.productName,
      unit: line.unit,
      allowsFractionalQuantity: line.allowsFractionalQuantity,
      requiresPriceAtSale: line.requiresPriceAtSale,
      quantity: line.quantity,
      unitPrice: line.unitPrice,
      discount: lineDiscountOf(line),
      note: line.note ?? '',
    })),
    paymentAttemptId: null,
  }
}

/**
 * Nhân đôi đơn: đơn mới hoàn toàn, chép khách, hàng, số lượng và giảm giá, không chép khoản thanh toán. Đơn giá lấy theo giá đang
 * bán (6.1 quy tắc 11), trừ hàng nhập giá khi bán; hàng đã ngừng bán thì bỏ.
 */
export function duplicateOrder(
  userId: number,
  clientOrderId: string,
  order: OrderDetail,
  products: readonly SalesProduct[],
): DraftOrder {
  const copied = draftFromOrder(userId, order)
  const lines = copied.lines.flatMap((line): DraftOrderLine[] => {
    const product = products.find((candidate) => candidate.id === line.productId)
    if (product === undefined) {
      return []
    }
    const unitPrice = product.requiresPriceAtSale ? line.unitPrice : product.salePrice
    // Giá đã đổi thì mức giảm cũ có thể vượt giá mới: dùng giảm giá mặc định đang áp dụng
    const isSamePrice = unitPrice === line.unitPrice
    return [
      {
        ...newLineOf(product, line.key),
        quantity: line.quantity,
        unitPrice,
        note: line.note,
        ...(isSamePrice && { discount: line.discount }),
      },
    ]
  })
  return { ...copied, clientOrderId, saved: null, lines }
}

/** Tiền xem trước theo 6.1; máy chủ tính lại khi lưu và thanh toán. */
export function priceDraft(draft: DraftOrder): OrderPricingResult {
  return priceOrder(
    draft.lines.map((line) => ({
      quantity: line.quantity,
      unitPrice: BigInt(line.unitPrice),
      discount: toLineDiscount(line.discount),
    })),
    toOrderDiscount(draft.orderDiscount),
  )
}

export function toOrderRequest(draft: DraftOrder): OrderRequest {
  return {
    clientOrderId: draft.clientOrderId,
    version: draft.saved?.version ?? null,
    licensePlate: emptyToNull(draft.licensePlate),
    customerName: emptyToNull(draft.customerName),
    customerPhone: emptyToNull(draft.customerPhone),
    orderDiscountType: draft.orderDiscount?.type ?? null,
    orderDiscountAmount: draft.orderDiscount?.type === 'AMOUNT' ? draft.orderDiscount.amount : null,
    orderDiscountPercent:
      draft.orderDiscount?.type === 'PERCENT' ? draft.orderDiscount.percent : null,
    lines: draft.lines.map((line) => ({
      lineId: line.lineId,
      productId: line.productId,
      quantity: line.quantity,
      unitPrice: line.unitPrice,
      discountType: line.discount?.type ?? null,
      discountAmount: line.discount?.type === 'AMOUNT' ? line.discount.amount : null,
      discountPercent: line.discount?.type === 'PERCENT' ? line.discount.percent : null,
      newPrice: line.discount?.type === 'NEW_PRICE' ? line.discount.newPrice : null,
      note: emptyToNull(line.note),
    })),
  }
}

export function toLineDiscount(discount: DraftLineDiscount | null): LineDiscount | null {
  if (discount === null) {
    return null
  }
  switch (discount.type) {
    case 'AMOUNT':
      return { type: 'AMOUNT', amount: BigInt(discount.amount) }
    case 'PERCENT':
      return { type: 'PERCENT', percent: discount.percent }
    case 'NEW_PRICE':
      return { type: 'NEW_PRICE', newPrice: BigInt(discount.newPrice) }
  }
}

function toOrderDiscount(discount: DraftOrderDiscount | null): OrderDiscount | null {
  if (discount === null) {
    return null
  }
  return discount.type === 'AMOUNT'
    ? { type: 'AMOUNT', amount: BigInt(discount.amount) }
    : { type: 'PERCENT', percent: discount.percent }
}

// 5.3: bấm + lần nữa với hàng hoá đã có thì tăng số lượng dòng đó; nhập giá khi bán luôn tạo dòng mới
function addProduct(draft: DraftOrder, product: SalesProduct, key: string): DraftOrder {
  const existing = product.requiresPriceAtSale
    ? undefined
    : draft.lines.find((line) => line.productId === product.id)
  if (existing === undefined) {
    return { ...draft, lines: [...draft.lines, newLineOf(product, key)] }
  }
  // Đã tới số lượng tối đa (5.3) thì giữ nguyên
  const quantity = stepQuantity(existing.quantity, 1) ?? existing.quantity
  return draftOrderReducer(draft, { type: 'updateLine', line: { ...existing, quantity } })
}

function defaultDiscountOf(product: SalesProduct): DraftLineDiscount | null {
  if (product.discountType === 'AMOUNT' && product.discountAmount) {
    return { type: 'AMOUNT', amount: product.discountAmount }
  }
  if (
    product.discountType === 'PERCENT' &&
    product.discountPercent !== null &&
    Number(product.discountPercent) !== 0
  ) {
    return { type: 'PERCENT', percent: product.discountPercent }
  }
  return null
}

/** Giảm giá cả đơn của đơn máy chủ trả, theo kiểu của đơn đang nhập (M04, M09). */
export function orderDiscountOf(order: OrderDetail): DraftOrderDiscount | null {
  if (order.orderDiscountType === 'AMOUNT') {
    return { type: 'AMOUNT', amount: order.orderDiscountAmount }
  }
  if (order.orderDiscountType === 'PERCENT' && order.orderDiscountPercent !== null) {
    return { type: 'PERCENT', percent: order.orderDiscountPercent }
  }
  return null
}

export function lineDiscountOf(line: OrderDetail['lines'][number]): DraftLineDiscount | null {
  switch (line.discountType) {
    case 'AMOUNT':
      return { type: 'AMOUNT', amount: line.discountAmount ?? 0 }
    case 'PERCENT':
      return { type: 'PERCENT', percent: line.discountPercent ?? '0' }
    case 'NEW_PRICE':
      return { type: 'NEW_PRICE', newPrice: line.discountedPrice }
    case null:
      return null
  }
}

function emptyToNull(text: string): string | null {
  const trimmed = text.trim()
  return trimmed === '' ? null : trimmed
}

/**
 * Dòng có số lượng lẻ mà hàng hoá nay chỉ bán số nguyên, ví dụ đơn Huỷ và tạo lại chép 5,5 lít sau khi chủ tiệm tắt số lượng
 * lẻ. Người bán phải sửa trước khi lưu hay thu tiền, vì máy chủ sẽ từ chối (mục 5.3).
 */
export function needsWholeQuantity(line: DraftOrderLine): boolean {
  return !line.allowsFractionalQuantity && !isWholeQuantity(line.quantity)
}
