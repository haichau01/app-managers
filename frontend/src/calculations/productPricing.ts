import { parseScaledDecimal, roundedDivision } from './money'

/** Giảm giá mặc định của sản phẩm (mục 5.2): số đồng, hoặc phần trăm dạng chuỗi tối đa 2 số lẻ như JSON của API. */
export type ProductDiscount =
  { type: 'AMOUNT'; amount: bigint } | { type: 'PERCENT'; percent: string }

const percentDecimalPlaces = 2
// 100% sau khi nhân 10^2 cho phần lẻ
const wholePercentScaled = 10_000n

/** Giảm 0đ hoặc 0% không làm đổi giá, coi như không giảm (T38), giống ProductDiscount.IsZero của máy chủ. */
export function isZeroDiscount(discount: ProductDiscount): boolean {
  if (discount.type === 'AMOUNT') {
    return discount.amount === 0n
  }
  return parseScaledDecimal(discount.percent, percentDecimalPlaces) === 0n
}

/**
 * Giá sau giảm của một đơn vị (mục 6.1 quy tắc 1), giống ProductPricing.DiscountedPrice của máy chủ.
 * Giảm VNĐ: giá bán trừ mức giảm. Giảm %: làm tròn giá mới. Trả về null khi mức giảm không hợp lệ (mục 5.2).
 */
export function discountedPrice(
  salePrice: bigint,
  discount: ProductDiscount | null,
): bigint | null {
  if (discount === null) {
    return salePrice
  }

  if (discount.type === 'AMOUNT') {
    const isWithinPrice = discount.amount >= 0n && discount.amount <= salePrice
    return isWithinPrice ? salePrice - discount.amount : null
  }

  const percentScaled = parseScaledDecimal(discount.percent, percentDecimalPlaces)
  if (percentScaled === null || percentScaled > wholePercentScaled) {
    return null
  }

  return roundedDivision(salePrice * (wholePercentScaled - percentScaled), wholePercentScaled)
}
