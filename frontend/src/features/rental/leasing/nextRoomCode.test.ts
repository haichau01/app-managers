import { describe, expect, it } from 'vitest'
import { nextRoomCode } from './nextRoomCode'

describe('mã gợi ý khi nhân đôi phòng', () => {
  it.each([
    ['101', '102'],
    ['Phòng 4', 'Phòng 5'],
    ['A09', 'A10'],
    ['Gác', 'Gác 2'],
  ])('%s thành %s', (code, expected) => {
    expect(nextRoomCode(code)).toBe(expected)
  })
})
