import { describe, expect, it } from 'vitest'
import examples from './moneyExamples.json'
import { discountedPrice, type ProductDiscount } from './productPricing'

interface DiscountedPriceExample {
  name: string
  salePrice: number
  discountType: string | null
  discountValue: string | null
  expected: number
}

const discountedPriceExamples: DiscountedPriceExample[] = examples.discountedPrice

function toDiscount({
  discountType,
  discountValue,
}: DiscountedPriceExample): ProductDiscount | null {
  if (discountType === null || discountValue === null) {
    return null
  }
  if (discountType === 'AMOUNT') {
    return { type: 'AMOUNT', amount: BigInt(discountValue) }
  }
  return { type: 'PERCENT', percent: discountValue }
}

describe('discountedPrice', () => {
  // Cùng bộ ví dụ với ProductPricingTests của máy chủ (mục 16.2)
  it.each(discountedPriceExamples)('$name', (example) => {
    expect(discountedPrice(BigInt(example.salePrice), toDiscount(example))).toBe(
      BigInt(example.expected),
    )
  })

  it('không tính khi giảm VNĐ lớn hơn giá bán', () => {
    expect(discountedPrice(50_000n, { type: 'AMOUNT', amount: 50_001n })).toBeNull()
  })

  it('không tính khi phần trăm quá 100 hoặc quá 2 số lẻ', () => {
    expect(discountedPrice(100_000n, { type: 'PERCENT', percent: '100.01' })).toBeNull()
    expect(discountedPrice(100_000n, { type: 'PERCENT', percent: '33.333' })).toBeNull()
  })
})
