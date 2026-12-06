import { describe, expect, it } from 'vitest'
import {
  formatDate,
  formatDateTime,
  formatTime,
  instantOfVietnamDateTimeInput,
  vietnamDateOf,
  vietnamDateTimeInputOf,
} from './dateTime'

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

describe('vietnamDateOf', () => {
  it('17:00 UTC đã sang ngày hôm sau ở Việt Nam', () => {
    expect(vietnamDateOf(new Date('2026-12-04T17:00:00Z'))).toBe('2026-12-05')
  })
})

describe('formatDate', () => {
  it('đổi ngày API sang ngày người Việt đọc', () => {
    expect(formatDate('2026-12-01')).toBe('01/12/2026')
  })
})

describe('ô ngày giờ theo giờ Việt Nam', () => {
  it('đổi thời điểm UTC sang giờ Việt Nam và ngược lại', () => {
    const instant = new Date('2026-12-01T17:30:00Z')

    const input = vietnamDateTimeInputOf(instant)

    expect(input).toBe('2026-12-02T00:30')
    expect(new Date(instantOfVietnamDateTimeInput(input)).getTime()).toBe(instant.getTime())
  })
})
