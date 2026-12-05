import { describe, expect, it } from 'vitest'
import { nameInitial } from './nameInitial'

describe('nameInitial', () => {
  it('lấy chữ cái đầu của tên và viết hoa', () => {
    expect(nameInitial('lan')).toBe('L')
  })

  it('giữ đúng chữ tiếng Việt có dấu', () => {
    expect(nameInitial('đức')).toBe('Đ')
    expect(nameInitial('ánh')).toBe('Á')
  })

  it('chữ gõ kiểu tổ hợp (chữ gốc và dấu rời) vẫn lấy đủ dấu', () => {
    const decomposedAnh = 'ánh'

    expect(nameInitial(decomposedAnh)).toBe('Á')
  })

  it('bỏ khoảng trắng ở đầu', () => {
    expect(nameInitial('  Na')).toBe('N')
  })
})
