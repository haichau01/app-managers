import { describe, expect, it } from 'vitest'
import { recordEffectOf } from './recordEffect'

// Ví dụ ở mục 4.10, quy tắc 8
describe('recordEffectOf', () => {
  it('thu dư: hoá đơn theo số máy chủ tính, phần dư thành thu khác', () => {
    expect(recordEffectOf(95_000, 90_000)).toEqual({
      kind: 'EXCESS',
      invoiceAmount: 90_000n,
      excess: 5_000n,
    })
  })

  it('thu thiếu: giảm thêm phần thiếu, hoá đơn bằng số thực giữ', () => {
    expect(recordEffectOf(85_000, 90_000)).toEqual({
      kind: 'SHORTFALL',
      invoiceAmount: 85_000n,
      extraDiscount: 5_000n,
    })
  })

  it('khớp: hoá đơn bằng số thực giữ', () => {
    expect(recordEffectOf(90_000, 90_000)).toEqual({ kind: 'EXACT', invoiceAmount: 90_000n })
  })
})
