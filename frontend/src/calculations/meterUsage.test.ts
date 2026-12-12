import { describe, expect, it } from 'vitest'
import { isValidMeterReading, meteredAmount, meterUsage, usageText } from './meterUsage'

const notReplaced = { oldMeterFinal: null, newMeterStart: null }

// Ví dụ mục 17.6 của tài liệu thiết kế, cùng số với BillingRulesTests ở máy chủ
describe('tiêu thụ điện, nước', () => {
  it('ví dụ 1: điện 120 kWh, nước 6,5 m³', () => {
    const electricity = meterUsage({ previous: '1250', current: '1370', ...notReplaced })
    const water = meterUsage({ previous: '85', current: '91.5', ...notReplaced })

    expect(electricity).toBe(1200n)
    expect(water).toBe(65n)
    expect(meteredAmount(1200n, 3500)).toBe(420_000n)
    expect(meteredAmount(65n, 15_000)).toBe(97_500n)
  })

  it('thay đồng hồ: 40 + 35 = 75 kWh, 262.500đ', () => {
    const usage = meterUsage({
      previous: '9950',
      current: '35',
      oldMeterFinal: '9990',
      newMeterStart: '0',
    })

    expect(usage).toBe(750n)
    expect(meteredAmount(750n, 3500)).toBe(262_500n)
  })

  it('số nhỏ hơn số trước nó thì không tính', () => {
    const replaced = { previous: '9950', current: '35', newMeterStart: '0' }

    expect(meterUsage({ previous: '9950', current: '9949.9', ...notReplaced })).toBeNull()
    expect(meterUsage({ ...replaced, oldMeterFinal: '9949' })).toBeNull()
    expect(meterUsage({ ...replaced, oldMeterFinal: '9990', newMeterStart: '36' })).toBeNull()
  })

  it('lần trước không chốt nước thì tính từ số đầu', () => {
    const span = { previous: null, current: '12.5', oldMeterFinal: null }

    expect(meterUsage({ ...span, newMeterStart: '10' })).toBe(25n)
    expect(meterUsage({ ...span, newMeterStart: null })).toBeNull()
  })

  it('chỉ số tối đa một chữ số lẻ', () => {
    expect(isValidMeterReading('9999999.9')).toBe(true)
    expect(isValidMeterReading('50.05')).toBe(false)
    expect(isValidMeterReading('10000000')).toBe(false)
  })

  it('viết lại như API', () => {
    expect(usageText(65n)).toBe('6.5')
    expect(usageText(1200n)).toBe('120')
    expect(usageText(0n)).toBe('0')
  })
})
