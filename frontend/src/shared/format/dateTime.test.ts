import { describe, expect, it } from 'vitest'
import { formatDateTime, formatTime } from './dateTime'

// Mục 8 và 16.2: giờ Việt Nam, giờ 24
describe('formatDateTime', () => {
  it('đổi giờ UTC sang giờ Việt Nam', () => {
    expect(formatDateTime('2026-12-02T06:46:00Z')).toBe('02/12/2026 13:46')
  })

  it('17:00 UTC là 00:00 ngày hôm sau ở Việt Nam', () => {
    expect(formatDateTime('2026-12-04T17:00:00Z')).toBe('05/12/2026 00:00')
  })
})

describe('formatTime', () => {
  it('chỉ lấy giờ phút theo giờ Việt Nam', () => {
    expect(formatTime('2026-12-02T06:46:00Z')).toBe('13:46')
  })
})
