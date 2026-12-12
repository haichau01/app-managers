import { parseScaledDecimal, roundedDivision } from './money'

// Chỉ số có tối đa 1 chữ số lẻ (17.5, quy tắc 8) nên tính bằng số nguyên phần mười
const readingDecimalPlaces = 1
const maxReadingInTenths = 99_999_999n

/** Các số của một đồng hồ trong kỳ, dạng của API ("1370", "91.5"). */
export interface MeterSpan {
  /** null khi lần trước không chốt, ví dụ khu vừa đổi sang tính nước theo khối: chỉ tính từ `newMeterStart`. */
  readonly previous: string | null
  readonly current: string
  /** Số cuối đồng hồ cũ và số đầu đồng hồ mới; chỉ có khi thay đồng hồ trong kỳ. */
  readonly oldMeterFinal: string | null
  readonly newMeterStart: string | null
}

export function isValidMeterReading(text: string): boolean {
  const reading = parseScaledDecimal(text, readingDecimalPlaces)
  return reading !== null && reading <= maxReadingInTenths
}

/**
 * Tiêu thụ tính bằng phần mười (120 kWh là 1200n), như MeterUsage của máy chủ: thay đồng hồ thì cộng phần của đồng hồ cũ
 * và đồng hồ mới (17.5, quy tắc 8, 9). null khi có số nhỏ hơn số trước nó.
 */
export function meterUsage({
  previous,
  current,
  oldMeterFinal,
  newMeterStart,
}: MeterSpan): bigint | null {
  const oldMeterUsage =
    previous === null || oldMeterFinal === null ? 0n : toTenths(oldMeterFinal) - toTenths(previous)
  const start = newMeterStart ?? previous
  if (start === null) {
    return null
  }
  const currentMeterUsage = toTenths(current) - toTenths(start)
  return oldMeterUsage < 0n || currentMeterUsage < 0n ? null : oldMeterUsage + currentMeterUsage
}

/** Thành tiền = làm tròn(tiêu thụ × đơn giá), để xem trước ở PM08. */
export function meteredAmount(usageInTenths: bigint, unitPrice: number): bigint {
  return roundedDivision(usageInTenths * BigInt(unitPrice), 10n)
}

/** 65n thành "6.5", như JSON của API. */
export function usageText(usageInTenths: bigint): string {
  return `${String(usageInTenths / 10n)}.${String(usageInTenths % 10n)}`.replace(/\.0$/, '')
}

function toTenths(text: string): bigint {
  const reading = parseScaledDecimal(text, readingDecimalPlaces)
  if (reading === null) {
    throw new RangeError(`Chỉ số không hợp lệ: ${text}`)
  }
  return reading
}
