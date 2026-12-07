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
import type { PaymentOptions } from '../sales/salesApi'
import type { CustomerDetail, CustomerSummary } from './customersApi'

// Ví dụ 6.5: hoá đơn 1.500.000đ, trả trước 500.000đ, ghi nợ 1.000.000đ
const lan: CustomerSummary = {
  id: 5,
  name: 'Chị Lan',
  phone: '0901234567',
  licensePlate: '51A-123.45',
  canOweDebt: true,
  isActive: true,
  remainingDebt: 1_200_000,
  oldestDebtAt: '2026-12-01T06:46:00Z',
}
const lanDetail: CustomerDetail = {
  ...lan,
  owedInvoices: [
    {
      orderId: 7,
      invoiceCode: 'HD000001',
      completedAt: '2026-12-01T06:46:00Z',
      amountDue: 1_500_000,
      debtAmount: 1_000_000,
      remaining: 1_000_000,
    },
    {
      orderId: 9,
      invoiceCode: 'HD000003',
      completedAt: '2026-12-02T06:46:00Z',
      amountDue: 200_000,
      debtAmount: 200_000,
      remaining: 200_000,
    },
  ],
  debtReceipts: [
    {
      id: 3,
      code: 'TN000001',
      occurredAt: '2026-12-03T03:00:00Z',
      amount: 100_000,
      paymentMethodName: 'Tiền mặt',
      status: 'ACTIVE',
      cancelReason: null,
      createdByName: 'Thu ngân',
    },
  ],
}

const paymentOptions: PaymentOptions = {
  paymentMethods: [
    { id: 1, name: 'Tiền mặt', kind: 'CASH', defaultFundId: null },
    { id: 2, name: 'Chuyển khoản', kind: 'BANK_TRANSFER', defaultFundId: null },
  ],
  accounts: [{ id: 20, name: 'Tài khoản A', isDefault: true }],
}

function customerPage(items: readonly CustomerSummary[], totalDebt: number | null) {
  return { items, totalCount: items.length, page: 1, pageSize: 50, totalDebt }
}

const detailPath = 'GET /api/car-wash/customers/5'
const optionsPath = 'GET /api/car-wash/sales/payment-options'

afterEach(() => {
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})

// M21 phần nợ (F43)
describe('nợ của khách', () => {
  it('lọc Đang nợ hiện còn nợ, ngày nợ cũ nhất và tổng nợ cho chủ tiệm', async () => {
    fakeApi({
      'GET /api/car-wash/customers': () => jsonResponse(200, customerPage([], 1_200_000)),
      'GET /api/car-wash/customers?filter=OWING': () =>
        jsonResponse(200, customerPage([lan], 1_200_000)),
    })
    renderApp('OWNER', '/customers')

    fireEvent.click(await screen.findByRole('button', { name: 'Đang nợ' }))

    // "Còn nợ" chỉ ẩn trên máy tính (tiêu đề cột đã ghi), trình đọc màn hình vẫn đọc
    expect(await screen.findByText('1.200.000đ · từ 01/12/2026')).toHaveTextContent(
      'Còn nợ 1.200.000đ · từ 01/12/2026',
    )
    expect(screen.getByText('Tổng nợ').nextElementSibling).toHaveTextContent('1.200.000đ')
  })

  it('không ai nợ thì báo không có khách nào đang nợ', async () => {
    fakeApi({
      'GET /api/car-wash/customers': () => jsonResponse(200, customerPage([], 0)),
      'GET /api/car-wash/customers?filter=OWING': () => jsonResponse(200, customerPage([], 0)),
    })
    renderApp('CASHIER', '/customers')

    fireEvent.click(await screen.findByRole('button', { name: 'Đang nợ' }))

    expect(await screen.findByText('Không có khách nào đang nợ')).toBeInTheDocument()
  })

  it('chi tiết hiện hoá đơn còn nợ và lịch sử thu nợ', async () => {
    fakeApi({ [detailPath]: () => jsonResponse(200, lanDetail) })
    renderApp('CASHIER', '/customers/5')

    const invoices = await screen.findByRole('region', { name: 'Hoá đơn còn nợ' })
    expect(within(invoices).getByRole('link', { name: /HD000001/ })).toHaveAttribute(
      'href',
      '/orders/7',
    )
    expect(screen.getByRole('region', { name: 'Lịch sử thu nợ' })).toHaveTextContent('TN000001')
    expect(screen.getByRole('link', { name: 'Thu nợ' })).toHaveAttribute(
      'href',
      '/customers/5/collect',
    )
    // Huỷ phiếu thu nợ chỉ chủ tiệm (bảng 2.2)
    expect(screen.queryByRole('button', { name: 'Huỷ phiếu' })).not.toBeInTheDocument()
  })

  it('hoá đơn nợ ngày trước của thu ngân chỉ có mã, ngày, còn nợ và không mở được', async () => {
    const earlierInvoice = {
      ...lanDetail.owedInvoices[0],
      amountDue: null,
      debtAmount: null,
    }
    fakeApi({
      [detailPath]: () => jsonResponse(200, { ...lanDetail, owedInvoices: [earlierInvoice] }),
    })
    renderApp('CASHIER', '/customers/5')

    const invoices = await screen.findByRole('region', { name: 'Hoá đơn còn nợ' })
    expect(invoices).toHaveTextContent('HD000001 · 01/12/2026')
    expect(invoices).toHaveTextContent('Còn nợ 1.000.000đ')
    expect(invoices).not.toHaveTextContent('Phải trả')
    expect(within(invoices).queryByRole('link')).not.toBeInTheDocument()
  })

  it('chủ tiệm huỷ phiếu thu nợ kèm lý do', async () => {
    const fetchMock = fakeApi({
      [detailPath]: () => jsonResponse(200, lanDetail),
      'POST /api/car-wash/debt-receipts/3/cancel': () => noContentResponse(),
    })
    renderApp('OWNER', '/customers/5')

    fireEvent.click(await screen.findByRole('button', { name: 'Huỷ phiếu' }))
    const sheet = screen.getByRole('dialog', { name: 'Huỷ phiếu thu nợ' })
    fireEvent.change(within(sheet).getByLabelText(/Lý do huỷ/), {
      target: { value: 'Ghi nhầm khách' },
    })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Xác nhận huỷ' }))

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/debt-receipts/3/cancel')).toEqual({
      reason: 'Ghi nhầm khách',
    })
  })

  it('số điện thoại trùng khách khác thì cảnh báo, vẫn lưu được', async () => {
    fakeApi({
      'GET /api/car-wash/customers': () => jsonResponse(200, customerPage([], null)),
      'GET /api/car-wash/customers/phone-matches?phone=0901234567': () =>
        jsonResponse(200, [{ id: 5, name: 'Chị Lan' }]),
    })
    renderApp('CASHIER', '/customers')

    fireEvent.click(await screen.findByRole('button', { name: '+ Thêm khách' }))
    fireEvent.change(screen.getByLabelText('Số điện thoại'), { target: { value: '0901234567' } })

    expect(await screen.findByText(/Số này trùng với khách: Chị Lan/)).toBeInTheDocument()
  })
})

// M22 (F42, 6.5)
describe('thu nợ', () => {
  it('mở từ hoá đơn thì điền nợ của hoá đơn đó, xong về lại hoá đơn', async () => {
    const fetchMock = fakeApi({
      [detailPath]: () => jsonResponse(200, lanDetail),
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      'POST /api/car-wash/debt-receipts': () =>
        jsonResponse(200, { id: 4, code: 'TN000002', amount: 1_000_000, changeAmount: 0 }),
    })
    const router = renderApp('CASHIER', '/customers/5/collect?orderId=7')

    expect(await screen.findByLabelText(/Khách đưa/)).toHaveValue('1.000.000')
    fireEvent.click(screen.getByRole('button', { name: 'Thu nợ' }))

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/orders/7')
    })
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/debt-receipts')).toEqual({
      idempotencyKey: expect.stringMatching(/^[0-9a-f-]{36}$/) as unknown,
      customerId: 5,
      paymentMethodId: 1,
      fundId: null,
      received: 1_000_000,
      allocationMode: 'SINGLE_INVOICE',
      orderId: 7,
    })
  })

  it('tiền mặt dư thì hiện tiền thối, chỉ trừ đúng số nợ', async () => {
    fakeApi({
      [detailPath]: () => jsonResponse(200, lanDetail),
      [optionsPath]: () => jsonResponse(200, paymentOptions),
    })
    renderApp('CASHIER', '/customers/5/collect')

    fireEvent.change(await screen.findByLabelText(/Khách đưa/), {
      target: { value: '1.500.000' },
    })

    expect(screen.getByText('Trừ nợ').nextElementSibling).toHaveTextContent('1.200.000đ')
    expect(screen.getByText('Tiền thối').nextElementSibling).toHaveTextContent('300.000đ')
    expect(screen.getByText('Còn nợ sau khi thu').nextElementSibling).toHaveTextContent('0đ')
  })

  it('chuyển khoản vượt nợ thì không cho thu', async () => {
    fakeApi({
      [detailPath]: () => jsonResponse(200, lanDetail),
      [optionsPath]: () => jsonResponse(200, paymentOptions),
    })
    renderApp('CASHIER', '/customers/5/collect')

    fireEvent.click(await screen.findByRole('button', { name: 'Chuyển khoản' }))
    fireEvent.change(screen.getByLabelText(/Số tiền/), { target: { value: '1.500.000' } })

    expect(screen.getByText('Chuyển khoản không được vượt số còn nợ')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Thu nợ' })).toBeDisabled()
  })

  // Bảng 4.10: thu nợ chỉ làm khi có mạng; không gửi để khỏi báo nhầm "Chưa rõ đã thu nợ chưa"
  it('mất mạng thì làm mờ Thu nợ và báo lý do', async () => {
    fakeApi({
      [detailPath]: () => jsonResponse(200, lanDetail),
      [optionsPath]: () => jsonResponse(200, paymentOptions),
    })
    vi.spyOn(navigator, 'onLine', 'get').mockReturnValue(false)
    renderApp('CASHIER', '/customers/5/collect')

    expect(await screen.findByRole('button', { name: 'Thu nợ' })).toBeDisabled()
    expect(screen.getByText(/Mất mạng: chưa lưu được/)).toBeInTheDocument()
  })

  it('nợ vừa đổi trên máy khác thì báo và tải lại số nợ', async () => {
    let detailCalls = 0
    fakeApi({
      [detailPath]: () => {
        detailCalls += 1
        return jsonResponse(200, lanDetail)
      },
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      'POST /api/car-wash/debt-receipts': () => problemResponse(409, 'DEBT_EXCEEDED'),
    })
    renderApp('CASHIER', '/customers/5/collect')

    fireEvent.click(await screen.findByRole('button', { name: 'Thu nợ' }))

    expect(await screen.findByText(/Số nợ đã thay đổi/)).toBeInTheDocument()
    await waitFor(() => {
      expect(detailCalls).toBe(2)
    })
  })

  it('hoá đơn đang chọn vừa hết nợ thì chuyển sang hoá đơn còn lại, không thu 0đ', async () => {
    let detailCalls = 0
    const afterOtherDevice: CustomerDetail = {
      ...lanDetail,
      remainingDebt: 200_000,
      owedInvoices: lanDetail.owedInvoices.slice(1),
    }
    fakeApi({
      [detailPath]: () => {
        detailCalls += 1
        return jsonResponse(200, detailCalls === 1 ? lanDetail : afterOtherDevice)
      },
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      'POST /api/car-wash/debt-receipts': () => problemResponse(409, 'DEBT_EXCEEDED'),
    })
    renderApp('CASHIER', '/customers/5/collect?orderId=7')

    fireEvent.click(await screen.findByRole('button', { name: 'Thu nợ' }))

    await waitFor(() => {
      expect(screen.getByLabelText('Hoá đơn')).toHaveValue('9')
    })
    // Tiền mặt 1.000.000đ khách đưa chỉ trừ đúng 200.000đ của hoá đơn còn lại, không phải 0đ của hoá đơn đã hết nợ
    expect(screen.getByText('Trừ nợ').nextSibling).toHaveTextContent('200.000đ')
  })
})
