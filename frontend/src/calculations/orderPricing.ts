import { parseScaledDecimal, roundedDivision } from './money'

/**
 * Tính tiền đơn để xem trước ở M04–M06 (mục 6.1 quy tắc 1–7), giống OrderPricing của máy chủ.
 * Số lượng là số nguyên phần nghìn, phần trăm là số nguyên phần trăm của phần trăm; mọi phép tính bằng BigInt.
 */

/** Giảm giá dòng theo cách người dùng nhập (9.3, kieu_giam). Phần trăm là chuỗi tối đa 2 số lẻ như JSON của API. */
export type LineDiscount =
  | { type: 'AMOUNT'; amount: bigint }
  | { type: 'PERCENT'; percent: string }
  | { type: 'NEW_PRICE'; newPrice: bigint }

/** Giảm giá cả đơn (quy tắc 4). */
export type OrderDiscount =
  { type: 'AMOUNT'; amount: bigint } | { type: 'PERCENT'; percent: string }

/** Số lượng là chuỗi số lẻ dấu chấm như JSON của API, ví dụ "5.5". */
export interface LinePriceInput {
  quantity: string
  unitPrice: bigint
  discount: LineDiscount | null
}

export interface LinePrice {
  discountedPrice: bigint
  listAmount: bigint
  lineAmount: bigint
  allocatedOrderDiscount: bigint
  netRevenue: bigint
}

export interface OrderPrice {
  lines: LinePrice[]
  totalListAmount: bigint
  totalLineAmount: bigint
  orderDiscountAmount: bigint
  amountDue: bigint
}

/** Mã lỗi giống máy chủ (từ vựng, "Mã lỗi nghiệp vụ"), để dùng chung câu báo. */
export type OrderPricingError =
  | 'INVALID_QUANTITY'
  | 'INVALID_LINE_DISCOUNT'
  | 'INVALID_ORDER_DISCOUNT'
  | 'ORDER_DISCOUNT_TOO_LARGE'

export type OrderPricingResult =
  { ok: true; price: OrderPrice } | { ok: false; error: OrderPricingError }

const quantityDecimalPlaces = 3
const quantityScale = 1_000n
const percentDecimalPlaces = 2
// 100% sau khi nhân 10^2 cho phần lẻ
const wholePercentScaled = 10_000n

class PricingError extends Error {
  readonly code: OrderPricingError

  constructor(code: OrderPricingError) {
    super(code)
    this.code = code
  }
}

export function priceOrder(
  lines: LinePriceInput[],
  orderDiscount: OrderDiscount | null,
): OrderPricingResult {
  try {
    return { ok: true, price: calculate(lines, orderDiscount) }
  } catch (error) {
    if (error instanceof PricingError) {
      return { ok: false, error: error.code }
    }
    throw error
  }
}

/** Quy tắc 1: giá mới của một đơn vị; null khi mức giảm không hợp lệ (giá mới ngoài 0 đến đơn giá). */
export function lineDiscountedPrice(
  unitPrice: bigint,
  discount: LineDiscount | null,
): bigint | null {
  try {
    return discountedPriceOf(unitPrice, discount)
  } catch (error) {
    if (error instanceof PricingError) {
      return null
    }
    throw error
  }
}

function calculate(lines: LinePriceInput[], orderDiscount: OrderDiscount | null): OrderPrice {
  const priced = lines.map((line) => {
    const quantity = parseScaledDecimal(line.quantity, quantityDecimalPlaces)
    if (quantity === null || quantity <= 0n) {
      throw new PricingError('INVALID_QUANTITY')
    }
    const discountedPrice = discountedPriceOf(line.unitPrice, line.discount)
    return {
      discountedPrice,
      listAmount: roundedDivision(quantity * line.unitPrice, quantityScale),
      lineAmount: roundedDivision(quantity * discountedPrice, quantityScale),
    }
  })

  const totalLineAmount = sum(priced.map((line) => line.lineAmount))
  const orderDiscountAmount = orderDiscountAmountOf(totalLineAmount, orderDiscount)
  const allocations = allocateOrderDiscount(
    orderDiscountAmount,
    priced.map((line) => line.lineAmount),
  )

  return {
    lines: priced.map((line, index) => {
      const allocated = allocations[index] ?? 0n
      return { ...line, allocatedOrderDiscount: allocated, netRevenue: line.lineAmount - allocated }
    }),
    totalListAmount: sum(priced.map((line) => line.listAmount)),
    totalLineAmount,
    orderDiscountAmount,
    amountDue: totalLineAmount - orderDiscountAmount,
  }
}

function discountedPriceOf(unitPrice: bigint, discount: LineDiscount | null): bigint {
  const discountedPrice = rawDiscountedPrice(unitPrice, discount)
  if (discountedPrice < 0n || discountedPrice > unitPrice) {
    throw new PricingError('INVALID_LINE_DISCOUNT')
  }
  return discountedPrice
}

function rawDiscountedPrice(unitPrice: bigint, discount: LineDiscount | null): bigint {
  if (discount === null) {
    return unitPrice
  }
  switch (discount.type) {
    case 'AMOUNT':
      return unitPrice - discount.amount
    case 'NEW_PRICE':
      return discount.newPrice
    case 'PERCENT': {
      const percent = validPercent(discount.percent, 'INVALID_LINE_DISCOUNT')
      return roundedDivision(unitPrice * (wholePercentScaled - percent), wholePercentScaled)
    }
  }
}

/** Quy tắc 4: giảm % làm tròn theo tổng thành tiền; giảm VNĐ vượt tổng thì báo lỗi. */
function orderDiscountAmountOf(
  totalLineAmount: bigint,
  orderDiscount: OrderDiscount | null,
): bigint {
  let amount = 0n
  if (orderDiscount?.type === 'AMOUNT') {
    if (orderDiscount.amount < 0n) {
      throw new PricingError('INVALID_ORDER_DISCOUNT')
    }
    amount = orderDiscount.amount
  } else if (orderDiscount?.type === 'PERCENT') {
    const percent = validPercent(orderDiscount.percent, 'INVALID_ORDER_DISCOUNT')
    amount = roundedDivision(totalLineAmount * percent, wholePercentScaled)
  }

  if (amount > totalLineAmount) {
    throw new PricingError('ORDER_DISCOUNT_TOO_LARGE')
  }
  return amount
}

/**
 * Quy tắc 5: chia theo tỷ lệ thành tiền, mỗi phần làm tròn; phần lệch chia từng 1đ từ dòng thành tiền lớn nhất,
 * bằng nhau thì dòng trước; bỏ qua dòng mà phần được chia sẽ âm hoặc vượt thành tiền.
 */
function allocateOrderDiscount(orderDiscountAmount: bigint, lineAmounts: bigint[]): bigint[] {
  const totalLineAmount = sum(lineAmounts)
  if (totalLineAmount === 0n) {
    return lineAmounts.map(() => 0n)
  }

  const shares = lineAmounts.map((lineAmount) =>
    roundedDivision(orderDiscountAmount * lineAmount, totalLineAmount),
  )
  let difference = orderDiscountAmount - sum(shares)
  const step = difference > 0n ? 1n : -1n
  const order = lineAmounts
    .map((lineAmount, index) => ({ lineAmount, index }))
    .sort((a, b) =>
      a.lineAmount === b.lineAmount ? a.index - b.index : a.lineAmount > b.lineAmount ? -1 : 1,
    )
    .map(({ index }) => index)

  // Giảm cả đơn không vượt tổng thành tiền nên luôn còn dòng nhận được phần lệch; vòng lặp chắc chắn dừng
  while (difference !== 0n) {
    for (const index of order) {
      if (difference === 0n) {
        break
      }
      const adjusted = (shares[index] ?? 0n) + step
      if (adjusted < 0n || adjusted > (lineAmounts[index] ?? 0n)) {
        continue
      }
      shares[index] = adjusted
      difference -= step
    }
  }
  return shares
}

function validPercent(percent: string, error: OrderPricingError): bigint {
  const scaled = parseScaledDecimal(percent, percentDecimalPlaces)
  if (scaled === null || scaled > wholePercentScaled) {
    throw new PricingError(error)
  }
  return scaled
}

function sum(values: bigint[]): bigint {
  return values.reduce((total, value) => total + value, 0n)
}

/**
 * Phần trăm giảm hiện cạnh giá mới người dùng nhập, làm tròn 2 số lẻ (6.1 quy tắc 1): 100.000đ còn 66.667đ là "33.33".
 * Trả về chuỗi số lẻ dấu chấm như JSON; đơn giá 0 thì "0".
 */
export function approximateDiscountPercent(unitPrice: bigint, newPrice: bigint): string {
  if (unitPrice <= 0n) {
    return '0'
  }
  const scaled = roundedDivision((unitPrice - newPrice) * wholePercentScaled, unitPrice)
  const whole = scaled / 100n
  const fraction = (scaled % 100n).toString().padStart(2, '0').replace(/0+$/, '')
  return fraction === '' ? whole.toString() : `${whole.toString()}.${fraction}`
}
