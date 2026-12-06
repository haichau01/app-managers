import { describe, expect, it } from 'vitest'
import { previewDebtCollection } from './debtCollection'

// 6.5 quy tắc 3
describe('previewDebtCollection', () => {
  it('tiền mặt dư thì thối lại, chỉ trừ đúng số nợ', () => {
    expect(previewDebtCollection(500_000n, true, 400_000n, 1_000_000n)).toEqual({
      ok: true,
      collected: 400_000n,
      changeAmount: 100_000n,
      remainingAfter: 600_000n,
    })
  })

  it('chuyển khoản vượt nợ thì không cho thu', () => {
    expect(previewDebtCollection(500_000n, false, 400_000n, 400_000n)).toMatchObject({ ok: false })
  })

  it('ví dụ 6.5: nợ 1.000.000đ, thu 600.000đ chuyển khoản còn 400.000đ', () => {
    expect(previewDebtCollection(600_000n, false, 1_000_000n, 1_000_000n)).toEqual({
      ok: true,
      collected: 600_000n,
      changeAmount: 0n,
      remainingAfter: 400_000n,
    })
  })

  it('hoá đơn đã hết nợ thì không cho thu, kể cả tiền mặt', () => {
    expect(previewDebtCollection(100_000n, true, 0n, 200_000n)).toEqual({
      ok: false,
      reason: 'Không còn nợ để thu',
    })
  })

  it('số tiền 0 thì không cho thu', () => {
    expect(previewDebtCollection(0n, true, 400_000n, 400_000n)).toMatchObject({ ok: false })
  })
})
