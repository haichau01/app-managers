import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import {
  fakeApi,
  jsonResponse,
  noContentResponse,
  problemResponse,
  sentBody,
} from '../../../test/fakeApi'
import { renderApp } from '../../../test/renderApp'
import type { FundSummary, PaymentMethodSummary } from './cashbookApi'

const cashFund: FundSummary = {
  id: 10,
  name: 'Tiền mặt',
  kind: 'CASH',
  bankName: null,
  accountNumber: null,
  isDefault: false,
  isActive: true,
  openingBalance: 0,
  startDate: '2026-12-01',
}
const accountA: FundSummary = {
  id: 20,
  name: 'Tài khoản A',
  kind: 'BANK_ACCOUNT',
  bankName: 'Vietcombank',
  accountNumber: '0123456789',
  isDefault: true,
  isActive: true,
  openingBalance: 0,
  startDate: '2026-12-01',
}
const accountB: FundSummary = { ...accountA, id: 30, name: 'Tài khoản B', isDefault: false }

const cash: PaymentMethodSummary = {
  id: 1,
  name: 'Tiền mặt',
  kind: 'CASH',
  defaultFundId: 10,
  sortOrder: 1,
  isActive: true,
  hasPayments: true,
}
const transfer: PaymentMethodSummary = {
  id: 2,
  name: 'Chuyển khoản',
  kind: 'BANK_TRANSFER',
  defaultFundId: null,
  sortOrder: 2,
  isActive: true,
  hasPayments: false,
}

const fundsPath = 'GET /api/car-wash/funds'
const methodsPath = 'GET /api/car-wash/payment-methods'

afterEach(() => {
  vi.unstubAllGlobals()
})

// M20 mục Hình thức thanh toán (F16)
describe('hình thức thanh toán', () => {
  it('hiện loại và tài khoản nhận tiền của từng hình thức', async () => {
    fakeApi({
      [methodsPath]: () => jsonResponse(200, [cash, transfer]),
      [fundsPath]: () => jsonResponse(200, [cashFund, accountA]),
    })
    renderApp('OWNER', '/settings/payment-methods')

    expect(await screen.findByText('Tiền mặt · Vào quỹ tiền mặt')).toBeInTheDocument()
    expect(screen.getByText('Chuyển khoản · Vào tài khoản mặc định lúc thu')).toBeInTheDocument()
  })

  it('ngừng dùng hình thức cuối cùng thì báo lỗi máy chủ', async () => {
    fakeApi({
      [methodsPath]: () => jsonResponse(200, [cash]),
      [fundsPath]: () => jsonResponse(200, [cashFund]),
      'POST /api/car-wash/payment-methods/1/deactivate': () =>
        problemResponse(409, 'LAST_PAYMENT_METHOD'),
    })
    renderApp('OWNER', '/settings/payment-methods')

    fireEvent.click(await screen.findByRole('button', { name: 'Ngừng dùng' }))

    expect(
      await screen.findByText('Phải còn ít nhất một hình thức thanh toán đang dùng'),
    ).toBeInTheDocument()
  })

  it('thêm hình thức chuyển khoản vào tài khoản riêng', async () => {
    const fetchMock = fakeApi({
      [methodsPath]: () => jsonResponse(200, [cash]),
      [fundsPath]: () => jsonResponse(200, [cashFund, accountA, accountB]),
      'POST /api/car-wash/payment-methods': () => jsonResponse(201, { id: 3 }),
    })
    renderApp('OWNER', '/settings/payment-methods')

    fireEvent.click(await screen.findByRole('button', { name: '+ Thêm hình thức' }))
    const sheet = screen.getByRole('dialog', { name: 'Thêm hình thức' })
    fireEvent.change(within(sheet).getByLabelText(/Tên/), { target: { value: 'Ví MoMo' } })
    fireEvent.change(within(sheet).getByLabelText('Tài khoản nhận tiền'), {
      target: { value: '30' },
    })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Lưu' }))

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/payment-methods')).toEqual({
      name: 'Ví MoMo',
      kind: 'BANK_TRANSFER',
      defaultFundId: 30,
    })
  })

  it('hình thức đã dùng thu tiền thì không đổi loại', async () => {
    fakeApi({
      [methodsPath]: () => jsonResponse(200, [cash]),
      [fundsPath]: () => jsonResponse(200, [cashFund]),
    })
    renderApp('OWNER', '/settings/payment-methods')

    fireEvent.click(await screen.findByRole('button', { name: 'Sửa' }))

    const sheet = screen.getByRole('dialog', { name: 'Sửa hình thức' })
    expect(within(sheet).getByRole('button', { name: 'Chuyển khoản' })).toBeDisabled()
  })
})

// M13 phần form, giai đoạn 2 (F17)
describe('tài khoản nhận tiền', () => {
  it('chỉ hiện 3 số cuối số tài khoản và nhãn Mặc định', async () => {
    fakeApi({ [fundsPath]: () => jsonResponse(200, [cashFund, accountA]) })
    renderApp('OWNER', '/settings/funds')

    expect(await screen.findByText('Vietcombank · •••789')).toBeInTheDocument()
    expect(screen.getByText('Mặc định')).toBeInTheDocument()
    expect(screen.queryByText(/0123456789/)).not.toBeInTheDocument()
  })

  it('đặt tài khoản khác làm mặc định', async () => {
    const fetchMock = fakeApi({
      [fundsPath]: () => jsonResponse(200, [cashFund, accountA, accountB]),
      'POST /api/car-wash/funds/30/set-default': () => noContentResponse(),
    })
    renderApp('OWNER', '/settings/funds')

    fireEvent.click(await screen.findByRole('button', { name: 'Đặt mặc định' }))

    await waitFor(() => {
      expect(
        fetchMock.mock.calls.some(([input]) => input === '/api/car-wash/funds/30/set-default'),
      ).toBe(true)
    })
  })

  it('thêm tài khoản và đặt làm mặc định', async () => {
    const fetchMock = fakeApi({
      [fundsPath]: () => jsonResponse(200, [cashFund]),
      'POST /api/car-wash/funds': () => jsonResponse(201, { id: 40 }),
    })
    renderApp('OWNER', '/settings/funds')

    fireEvent.click(await screen.findByRole('button', { name: '+ Thêm tài khoản' }))
    const sheet = screen.getByRole('dialog', { name: 'Thêm tài khoản' })
    fireEvent.change(within(sheet).getByLabelText(/Tên gợi nhớ/), {
      target: { value: 'Tài khoản C' },
    })
    fireEvent.click(within(sheet).getByLabelText('Đặt làm tài khoản mặc định'))
    fireEvent.click(within(sheet).getByRole('button', { name: 'Lưu' }))

    await waitFor(() => {
      expect(sentBody(fetchMock, 'POST', '/api/car-wash/funds')).toEqual({
        name: 'Tài khoản C',
        bankName: null,
        accountNumber: null,
        isDefault: true,
      })
    })
  })
})
