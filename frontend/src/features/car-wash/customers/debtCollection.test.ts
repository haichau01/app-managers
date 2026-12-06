import { describe, expect, it } from 'vitest'
import { previewDebtCollection } from './debtCollection'

// 6.5 quy tắc 3
describe('previewDebtCollection', () => {
  it('tiền mặt dư thì thối lại, chỉ trừ đúng số nợ', () => {
    expect(previewDebtCollection(500_000, true, 400_000, 1_000_000)).toEqual({
      ok: true,
      collected: 400_000,
      changeAmount: 100_000,
      remainingAfter: 600_000,
    })
  })

  it('chuyển khoản vượt nợ thì không cho thu', () => {
    expect(previewDebtCollection(500_000, false, 400_000, 400_000)).toMatchObject({ ok: false })
  })

  it('ví dụ 6.5: nợ 1.000.000đ, thu 600.000đ chuyển khoản còn 400.000đ', () => {
    expect(previewDebtCollection(600_000, false, 1_000_000, 1_000_000)).toEqual({
      ok: true,
      collected: 600_000,
      changeAmount: 0,
      remainingAfter: 400_000,
    })
  })

  it('hoá đơn đã hết nợ thì không cho thu, kể cả tiền mặt', () => {
    expect(previewDebtCollection(100_000, true, 0, 200_000)).toEqual({
      ok: false,
      reason: 'Không còn nợ để thu',
    })
  })

  it('số tiền 0 thì không cho thu', () => {
    expect(previewDebtCollection(0, true, 400_000, 400_000)).toMatchObject({ ok: false })
  })
})
