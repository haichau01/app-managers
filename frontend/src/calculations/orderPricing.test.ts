import { describe, expect, it } from 'vitest'
import examples from './moneyExamples.json'
import {
  approximateDiscountPercent,
  lineDiscountedPrice,
  priceOrder,
  type LineDiscount,
  type OrderDiscount,
} from './orderPricing'
import { settlePayment } from './paymentSettlement'

interface LineExample {
  quantity: string
  unitPrice: number
  discountType: string | null
  discountValue: string | null
}

interface OrderPricingExample {
  name: string
  lines: LineExample[]
  orderDiscountType: string | null
  orderDiscountValue: string | null
  expected?: {
    lines: {
      discountedPrice: number
      listAmount: number
      lineAmount: number
      allocatedOrderDiscount: number
      netRevenue: number
    }[]
    totalListAmount: number
    totalLineAmount: number
    orderDiscountAmount: number
    amountDue: number
  }
  expectedError?: string
}

interface PaymentExample {
  name: string
  amountDue: number
  cashReceived: number | null
  nonCashAmounts: number[]
  expected?: { changeAmount: number; cashKept: number }
  expectedError?: string
}

const orderExamples: OrderPricingExample[] = examples.orderPricing
const paymentExamples: PaymentExample[] = examples.paymentSettlement

function toLineDiscount({ discountType, discountValue }: LineExample): LineDiscount | null {
  if (discountType === null || discountValue === null) {
    return null
  }
  if (discountType === 'AMOUNT') {
    return { type: 'AMOUNT', amount: BigInt(discountValue) }
  }
  if (discountType === 'NEW_PRICE') {
    return { type: 'NEW_PRICE', newPrice: BigInt(discountValue) }
  }
  return { type: 'PERCENT', percent: discountValue }
}

function toOrderDiscount(type: string | null, value: string | null): OrderDiscount | null {
  if (type === null || value === null) {
    return null
  }
  return type === 'AMOUNT'
    ? { type: 'AMOUNT', amount: BigInt(value) }
    : { type: 'PERCENT', percent: value }
}

describe('priceOrder', () => {
  // Cùng bộ ví dụ với OrderPricingTests của máy chủ (mục 16.2)
  it.each(orderExamples)('$name', (example) => {
    const result = priceOrder(
      example.lines.map((line) => ({
        quantity: line.quantity,
        unitPrice: BigInt(line.unitPrice),
        discount: toLineDiscount(line),
      })),
      toOrderDiscount(example.orderDiscountType, example.orderDiscountValue),
    )

    if (example.expectedError !== undefined) {
      expect(result).toEqual({ ok: false, error: example.expectedError })
      return
    }
    const expected = example.expected
    if (expected === undefined) {
      throw new Error('Ví dụ thiếu expected')
    }
    expect(result).toEqual({
      ok: true,
      price: {
        lines: expected.lines.map((line) => ({
          discountedPrice: BigInt(line.discountedPrice),
          listAmount: BigInt(line.listAmount),
          lineAmount: BigInt(line.lineAmount),
          allocatedOrderDiscount: BigInt(line.allocatedOrderDiscount),
          netRevenue: BigInt(line.netRevenue),
        })),
        totalListAmount: BigInt(expected.totalListAmount),
        totalLineAmount: BigInt(expected.totalLineAmount),
        orderDiscountAmount: BigInt(expected.orderDiscountAmount),
        amountDue: BigInt(expected.amountDue),
      },
    })
  })

  it('báo lỗi khi số lượng không lớn hơn 0', () => {
    expect(priceOrder([{ quantity: '0', unitPrice: 10_000n, discount: null }], null)).toEqual({
      ok: false,
      error: 'INVALID_QUANTITY',
    })
  })
})

describe('lineDiscountedPrice', () => {
  it('trả về null khi giá mới cao hơn đơn giá', () => {
    expect(lineDiscountedPrice(50_000n, { type: 'NEW_PRICE', newPrice: 60_000n })).toBeNull()
  })
})

describe('settlePayment', () => {
  it.each(paymentExamples)('$name', (example) => {
    const result = settlePayment(
      BigInt(example.amountDue),
      example.cashReceived === null ? null : BigInt(example.cashReceived),
      example.nonCashAmounts.map((amount) => BigInt(amount)),
    )

    if (example.expectedError === 'PAYMENT_SHORT') {
      expect(result.ok && result.settlement.shortfall > 0n).toBe(true)
      return
    }
    if (example.expectedError !== undefined) {
      expect(result).toMatchObject({ ok: false, error: example.expectedError })
      return
    }
    const expected = example.expected
    if (expected === undefined) {
      throw new Error('Ví dụ thiếu expected')
    }
    expect(result).toMatchObject({
      ok: true,
      settlement: {
        shortfall: 0n,
        changeAmount: BigInt(expected.changeAmount),
        cashKept: BigInt(expected.cashKept),
      },
    })
  })
})

describe('approximateDiscountPercent', () => {
  // 6.1 quy tắc 1: 100.000đ còn 66.667đ hiện "≈33,33%"
  it('làm tròn 2 số lẻ', () => {
    expect(approximateDiscountPercent(100_000n, 66_667n)).toBe('33.33')
  })

  it('bỏ số 0 thừa', () => {
    expect(approximateDiscountPercent(100_000n, 90_000n)).toBe('10')
  })
})
