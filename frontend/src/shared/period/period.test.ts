import { describe, expect, it } from 'vitest'
import {
  customPeriod,
  periodDates,
  periodFromParams,
  periodLabel,
  presetPeriod,
  writePeriodParams,
} from './period'

const today = '2026-12-03'

// Bảng khoảng thời gian của M18
describe('mục nhanh', () => {
  it.each([
    ['TODAY', '2026-12-03', '2026-12-03'],
    ['YESTERDAY', '2026-12-02', '2026-12-02'],
    ['LAST_7_DAYS', '2026-11-27', '2026-12-03'],
    ['THIS_WEEK', '2026-11-30', '2026-12-03'],
    ['THIS_MONTH', '2026-12-01', '2026-12-03'],
    ['LAST_MONTH', '2026-11-01', '2026-11-30'],
    ['ALL_TIME', '2000-01-01', '2026-12-03'],
  ] as const)('%s từ %s đến %s', (preset, from, to) => {
    expect(presetPeriod(preset, today)).toEqual({ preset, from, to })
  })

  it('hôm qua của ngày 1 là ngày cuối tháng trước', () => {
    expect(presetPeriod('YESTERDAY', '2026-03-01').from).toBe('2026-02-28')
  })

  it('tuần này vào Chủ nhật bắt đầu từ thứ Hai trước đó', () => {
    expect(presetPeriod('THIS_WEEK', '2026-12-06').from).toBe('2026-11-30')
  })

  it('tháng trước của tháng 1 là tháng 12 năm trước', () => {
    expect(presetPeriod('LAST_MONTH', '2027-01-15')).toEqual({
      preset: 'LAST_MONTH',
      from: '2026-12-01',
      to: '2026-12-31',
    })
  })

  it('toàn thời gian chỉ ghi tên, không ghi ngày', () => {
    expect(periodLabel(presetPeriod('ALL_TIME', today))).toBe('Toàn thời gian')
  })

  // Dòng phụ của mục nhanh chỉ ghi ngày, không lặp tên mục
  it('phần ngày không có tên mục; toàn thời gian không có ngày', () => {
    expect(periodDates(presetPeriod('YESTERDAY', '2026-12-07'))).toBe('06/12/2026')
    expect(periodDates(presetPeriod('LAST_MONTH', '2026-12-07'))).toBe('01/11/2026 – 30/11/2026')
    expect(periodDates(presetPeriod('ALL_TIME', '2026-12-07'))).toBe('')
  })
})

describe('tuỳ chỉnh', () => {
  it('từ ngày sau đến ngày thì báo', () => {
    expect(customPeriod('2026-12-03', '2026-12-01', today).ok).toBe(false)
  })

  it('không chọn ngày tương lai', () => {
    expect(customPeriod('2026-12-01', '2026-12-04', today).ok).toBe(false)
  })

  it('khoảng hợp lệ', () => {
    expect(customPeriod('2026-11-01', '2026-11-30', today)).toEqual({
      ok: true,
      period: { preset: 'CUSTOM', from: '2026-11-01', to: '2026-11-30' },
    })
  })
})

describe('nhãn và địa chỉ trang', () => {
  it('hiện tên mục kèm ngày cụ thể', () => {
    expect(periodLabel(presetPeriod('TODAY', today))).toBe('Hôm nay 03/12/2026')
    expect(periodLabel(presetPeriod('LAST_7_DAYS', today))).toBe(
      '7 ngày qua 27/11/2026 – 03/12/2026',
    )
  })

  it('ghi rồi đọc lại kỳ tuỳ chỉnh từ địa chỉ trang', () => {
    const params = new URLSearchParams()
    writePeriodParams(params, { preset: 'CUSTOM', from: '2026-11-01', to: '2026-11-30' })

    expect(periodFromParams(params, today)).toEqual({
      preset: 'CUSTOM',
      from: '2026-11-01',
      to: '2026-11-30',
    })
  })

  it('địa chỉ sai thì về Hôm nay', () => {
    expect(periodFromParams(new URLSearchParams('period=SOMEDAY'), today).preset).toBe('TODAY')
  })
})
