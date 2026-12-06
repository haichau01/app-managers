import { describe, expect, it } from 'vitest'
import type { PaymentOption, PaymentOptions } from '../salesApi'
import {
  addPart,
  canAddPart,
  canChooseMethod,
  checkPaymentForm,
  checkPaymentFormWithDebt,
  chooseMethod,
  exactAmountFor,
  removePart,
  selectPart,
  setAmount,
  startPaymentForm,
  toPaymentRequests,
  type PaymentForm,
} from './paymentForm'

const cash: PaymentOption = { id: 1, name: 'Tiền mặt', kind: 'CASH', defaultFundId: 10 }
const transfer: PaymentOption = {
  id: 2,
  name: 'Chuyển khoản',
  kind: 'BANK_TRANSFER',
  defaultFundId: null,
}
const momo: PaymentOption = { id: 3, name: 'Ví MoMo', kind: 'BANK_TRANSFER', defaultFundId: 30 }
const options: PaymentOptions = {
  paymentMethods: [cash, transfer, momo],
  accounts: [
    { id: 20, name: 'Tài khoản A', isDefault: true },
    { id: 30, name: 'Tài khoản MoMo', isDefault: false },
  ],
}

function started(amountDue: bigint): PaymentForm {
  const form = startPaymentForm(amountDue, options, 'p1')
  if (form === null) {
    throw new Error('Tiệm phải có hình thức thanh toán')
  }
  return form
}

function withTwoParts(): PaymentForm {
  return addPart(setAmount(started(1_500_000n), 'p1', '500000'), 1_500_000n, options, 'p2')
}

describe('mở M06', () => {
  it('điền sẵn tiền mặt bằng số phải trả', () => {
    expect(started(150_000n).parts).toEqual([
      expect.objectContaining({ methodId: 1, kind: 'CASH', fundId: null, amountDigits: '150000' }),
    ])
  })

  it('tiệm không có hình thức nào thì không mở được', () => {
    expect(startPaymentForm(150_000n, { paymentMethods: [], accounts: [] }, 'p1')).toBeNull()
  })
})

describe('nút hình thức', () => {
  it('một khoản: chạm Chuyển khoản là thay hình thức, điền lại số phải trả, chọn tài khoản mặc định', () => {
    const form = chooseMethod(
      setAmount(started(150_000n), 'p1', '200000'),
      transfer,
      150_000n,
      options,
    )

    expect(form.parts).toEqual([
      expect.objectContaining({ methodId: 2, fundId: 20, amountDigits: '150000' }),
    ])
  })

  it('hình thức có tài khoản riêng thì vào tài khoản đó (9.3)', () => {
    expect(chooseMethod(started(150_000n), momo, 150_000n, options).parts[0]?.fundId).toBe(30)
  })

  it('từ 2 khoản: đổi hình thức khoản đang chọn, giữ số tiền', () => {
    const form = chooseMethod(withTwoParts(), momo, 1_500_000n, options)

    expect(form.parts[1]).toEqual(
      expect.objectContaining({ methodId: 3, fundId: 30, amountDigits: '1000000' }),
    )
  })

  it('Tiền mặt mờ khi khoản khác đã là tiền mặt', () => {
    expect(canChooseMethod(withTwoParts(), cash)).toBe(false)
    expect(canChooseMethod(selectPart(withTwoParts(), 'p1'), cash)).toBe(true)
  })
})

describe('+ Thêm khoản', () => {
  it('đã có tiền mặt thì thêm chuyển khoản với số còn thiếu', () => {
    expect(withTwoParts().parts[1]).toEqual(
      expect.objectContaining({ methodId: 2, amountDigits: '1000000' }),
    )
    expect(withTwoParts().selectedKey).toBe('p2')
  })

  it('không còn thiếu thì không thêm được', () => {
    expect(canAddPart(started(150_000n), 150_000n, options)).toBe(false)
    expect(addPart(started(150_000n), 150_000n, options, 'p2').parts).toHaveLength(1)
  })
})

describe('Đúng số và xoá khoản', () => {
  it('Đúng số là phần còn lại sau các khoản khác', () => {
    expect(exactAmountFor(withTwoParts(), 'p1', 1_500_000n)).toBe(500_000n)
  })

  it('xoá khoản đang chọn thì chọn khoản đầu; khoản cuối không xoá được', () => {
    const form = removePart(withTwoParts(), 'p2')

    expect(form.parts).toHaveLength(1)
    expect(form.selectedKey).toBe('p1')
    expect(removePart(form, 'p1')).toBe(form)
  })
})

// Quy tắc 13–15, NT04
describe('kiểm tra trước Hoàn tất', () => {
  it('tiền mặt dư thì có tiền thối', () => {
    const check = checkPaymentForm(setAmount(started(150_000n), 'p1', '200000'), 150_000n)

    expect(check).toEqual({
      ok: true,
      settlement: { shortfall: 0n, changeAmount: 50_000n, cashKept: 150_000n },
    })
  })

  it('thiếu tiền và chưa bật Ghi nợ thì chưa hoàn tất được', () => {
    expect(checkPaymentForm(setAmount(started(150_000n), 'p1', '100000'), 150_000n)).toEqual({
      ok: false,
      reason: 'Khách trả chưa đủ.',
    })
  })

  it('khoản 0đ không hợp lệ', () => {
    expect(checkPaymentForm(setAmount(started(150_000n), 'p1', ''), 150_000n).ok).toBe(false)
  })

  it('chuyển khoản chưa có tài khoản nhận tiền thì báo', () => {
    const noAccounts: PaymentOptions = { paymentMethods: [transfer], accounts: [] }
    const form = startPaymentForm(150_000n, noAccounts, 'p1')

    expect(form && checkPaymentForm(form, 150_000n)).toEqual({
      ok: false,
      reason: 'Chưa có tài khoản nhận tiền.',
    })
  })

  it('gửi mỗi khoản với hình thức, tài khoản và số tiền', () => {
    expect(toPaymentRequests(withTwoParts())).toEqual([
      { paymentMethodId: 1, fundId: null, amount: 500_000 },
      { paymentMethodId: 2, fundId: 20, amount: 1_000_000 },
    ])
  })
})

// M06 Ghi nợ phần còn thiếu (F41)
describe('ghi nợ phần còn thiếu', () => {
  it('trả trước một phần thì phần còn lại là nợ (ví dụ 6.5)', () => {
    const form = setAmount(started(1_500_000n), 'p1', '500000')

    expect(checkPaymentFormWithDebt(form, 1_500_000n)).toEqual({
      ok: true,
      settlement: { shortfall: 1_000_000n, changeAmount: 0n, cashKept: 500_000n },
    })
  })

  it('nợ toàn bộ: xoá số tiền về 0, khoản 0đ không gửi', () => {
    const form = setAmount(started(150_000n), 'p1', '')

    expect(checkPaymentFormWithDebt(form, 150_000n).ok).toBe(true)
    expect(toPaymentRequests(form)).toEqual([])
  })

  it('đã trả đủ mà vẫn bật Ghi nợ thì báo tắt Ghi nợ', () => {
    expect(checkPaymentFormWithDebt(started(150_000n), 150_000n)).toEqual({
      ok: false,
      reason: 'Khách đã trả đủ, hãy tắt Ghi nợ.',
    })
  })
})
