import { act, fireEvent, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, jsonResponse, sentBody } from '../../../test/fakeApi'
import { renderApp, signedInUserId } from '../../../test/renderApp'
import { createDraftOrder, newLineOf } from './domain/draftOrder'
import { draftOrderStore } from './infrastructure/draftOrderStore'
import { offlineOrderStore } from '../offline-sync/offlineOrderStore'
import type { CheckoutRequest } from './salesApi'
import { carWash, orderDetail, paymentOptions } from './salesTestData'

const optionsPath = 'GET /api/car-wash/sales/payment-options'
const checkoutPath = 'POST /api/car-wash/orders/checkout'
const checkoutUrl = '/api/car-wash/orders/checkout'

const paidOrder = orderDetail({
  status: 'COMPLETED',
  invoiceCode: 'HD000007',
  amountDue: 50_000,
  cashReceived: 100_000,
  changeAmount: 50_000,
  completedAt: '2026-12-06T06:46:00Z',
  payments: [
    { id: 1, paymentMethodName: 'Tiền mặt', fundId: 10, fundName: 'Tiền mặt', amount: 50_000 },
  ],
})

// Đơn đang nhập có một dòng Rửa xe máy 50.000đ
async function storeDraftWithOneLine() {
  await draftOrderStore.save({
    ...createDraftOrder(signedInUserId, 'client-1'),
    lines: [newLineOf(carWash, 'line-1')],
  })
}

// Nút Hoàn tất bấm được khi đã có mã lần thanh toán
async function completeButton(name = 'Hoàn tất') {
  const button = await screen.findByRole('button', { name })
  await waitFor(() => {
    expect(button).toBeEnabled()
  })
  return button
}

function hasSentCheckout(fetchMock: ReturnType<typeof fakeApi>): number {
  return fetchMock.mock.calls.filter(([input]) => input === checkoutUrl).length
}

beforeEach(async () => {
  await storeDraftWithOneLine()
})

afterEach(() => {
  vi.useRealTimers()
  vi.unstubAllGlobals()
})

// M06, M07 (F16–F20, NT04)
describe('thanh toán', () => {
  it('mở màn là điền sẵn tiền mặt bằng số phải trả', async () => {
    fakeApi({ [optionsPath]: () => jsonResponse(200, paymentOptions) })
    renderApp('CASHIER', '/orders/new/checkout')

    expect(await screen.findByLabelText('Khách đưa')).toHaveValue('50.000')
  })

  it('khách đưa 100.000đ: hiện tiền thối, hoàn tất thì mở M07 với hoá đơn máy chủ trả', async () => {
    const fetchMock = fakeApi({
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      [checkoutPath]: () => jsonResponse(200, paidOrder),
    })
    const router = renderApp('CASHIER', '/orders/new/checkout')

    fireEvent.click(await screen.findByRole('button', { name: '100.000đ' }))
    expect(screen.getByText('Tiền thối').nextSibling).toHaveTextContent('50.000đ')
    fireEvent.click(await completeButton())

    expect(
      await screen.findByRole('heading', { name: 'Thanh toán thành công' }),
    ).toBeInTheDocument()
    expect(screen.getByText('HD000007')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/orders/7/paid')
    expect(sentBody(fetchMock, 'POST', checkoutUrl)).toMatchObject({
      expectedAmountDue: 50_000,
      payments: [{ paymentMethodId: 1, fundId: null, amount: 100_000 }],
    })
    // Đơn đã thu: máy nhường chỗ cho đơn mới
    await waitFor(async () => {
      expect((await draftOrderStore.load(signedInUserId))?.lines).toEqual([])
    })
  })

  it('khách chuyển khoản toàn bộ chỉ cần chạm Chuyển khoản', async () => {
    fakeApi({ [optionsPath]: () => jsonResponse(200, paymentOptions) })
    renderApp('CASHIER', '/orders/new/checkout')

    fireEvent.click(await screen.findByRole('button', { name: 'Chuyển khoản' }))

    expect(screen.getByLabelText('Số tiền')).toHaveValue('50.000')
    expect(screen.getByLabelText('Vào tài khoản')).toHaveValue('20')
  })

  it('máy khác đã thu thì báo giờ thu và có nút Xem hoá đơn', async () => {
    fakeApi({
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      [checkoutPath]: () =>
        jsonResponse(409, {
          status: 409,
          code: 'ALREADY_PAID',
          orderId: 7,
          completedAt: '2026-12-06T06:46:00Z',
        }),
    })
    renderApp('CASHIER', '/orders/new/checkout')

    fireEvent.click(await completeButton())

    expect(
      await screen.findByText('Đơn đã được thu tiền trên máy khác lúc 13:46. Đừng thu thêm tiền.'),
    ).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Xem hoá đơn' })).toBeInTheDocument()
  })

  // 4.3: gửi lại bằng cùng mã lần thanh toán, máy chủ không ghi hai lần (T40)
  it('mất kết nối khi gửi thì tự hỏi lại bằng cùng mã và mở M07 khi có kết quả', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true })
    let calls = 0
    const fetchMock = fakeApi({
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      [checkoutPath]: () => {
        calls += 1
        if (calls === 1) {
          throw new TypeError('Failed to fetch')
        }
        return jsonResponse(200, paidOrder)
      },
    })
    renderApp('CASHIER', '/orders/new/checkout')

    fireEvent.click(await completeButton())
    await vi.advanceTimersByTimeAsync(3_000)

    expect(
      await screen.findByRole('heading', { name: 'Thanh toán thành công' }),
    ).toBeInTheDocument()
    expect(hasSentCheckout(fetchMock)).toBe(2)
    const attemptIds = fetchMock.mock.calls
      .filter(([input]) => input === checkoutUrl)
      .map(([, init]) =>
        typeof init?.body === 'string'
          ? (JSON.parse(init.body) as CheckoutRequest).paymentAttemptId
          : null,
      )
    expect(new Set(attemptIds).size).toBe(1)
  })

  it('mất kết nối thì dặn đừng thu lần nữa; 15 giây vẫn chưa rõ thì lưu chờ đồng bộ với cùng mã', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true })
    const fetchMock = fakeApi({
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      [checkoutPath]: () => {
        throw new TypeError('Failed to fetch')
      },
    })
    renderApp('CASHIER', '/orders/new/checkout')

    fireEvent.click(await completeButton())

    expect(
      await screen.findByText('Đang kiểm tra kết quả, đừng thu tiền lần nữa.'),
    ).toBeInTheDocument()
    await vi.advanceTimersByTimeAsync(15_000)
    expect(
      await screen.findByRole('heading', { name: 'Đã lưu trên máy, chờ đồng bộ' }),
    ).toBeInTheDocument()
    expect(screen.getByText(/^T-TB000001-\d{4}$/)).toBeInTheDocument()
    // Mục 4.10, quy tắc 1: giữ đúng mã lần thanh toán đã gửi
    const sent = sentBody(fetchMock, 'POST', checkoutUrl) as CheckoutRequest
    const [kept] = await offlineOrderStore.list()
    expect(kept?.paymentAttemptId).toBe(sent.paymentAttemptId)
    expect(kept?.kind).toBe('OFFLINE_SALE')
  })

  it('đang gửi thì không rời màn được, nên đơn đã thu vẫn vào hàng chờ đồng bộ', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true })
    fakeApi({
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      [checkoutPath]: () => {
        throw new TypeError('Failed to fetch')
      },
    })
    const router = renderApp('CASHIER', '/orders/new/checkout')

    fireEvent.click(await completeButton())
    await screen.findByText('Đang kiểm tra kết quả, đừng thu tiền lần nữa.')
    await act(() => router.navigate('/orders'))

    expect(router.state.location.pathname).toBe('/orders/new/checkout')
    await vi.advanceTimersByTimeAsync(15_000)
    expect(
      await screen.findByRole('heading', { name: 'Đã lưu trên máy, chờ đồng bộ' }),
    ).toBeInTheDocument()
  })
})

// M06 Ghi nợ phần còn thiếu (F41, NT17)
describe('ghi nợ khi thanh toán', () => {
  const allowedDebtor = {
    id: 5,
    name: 'Chị Lan',
    phone: '0901234567',
    licensePlate: null,
    canOweDebt: true,
    isActive: true,
    remainingDebt: 100_000,
    oldestDebtAt: '2026-12-01T06:46:00Z',
  }
  const notAllowed = { ...allowedDebtor, id: 6, name: 'Anh Minh', canOweDebt: false }
  const customersPath = 'GET /api/car-wash/customers'

  function customerPage() {
    return {
      items: [allowedDebtor, notAllowed],
      totalCount: 2,
      page: 1,
      pageSize: 50,
      totalDebt: null,
    }
  }

  it('đã trả đủ thì không có Ghi nợ', async () => {
    fakeApi({ [optionsPath]: () => jsonResponse(200, paymentOptions) })
    renderApp('CASHIER', '/orders/new/checkout')

    await screen.findByLabelText('Khách đưa')

    expect(screen.queryByLabelText(/Ghi nợ phần còn thiếu/)).not.toBeInTheDocument()
  })

  it('thu ngân nợ toàn bộ cho khách được phép nợ: không gửi khoản 0đ', async () => {
    const fetchMock = fakeApi({
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      [customersPath]: () => jsonResponse(200, customerPage()),
      [checkoutPath]: () => jsonResponse(200, paidOrder),
    })
    const router = renderApp('CASHIER', '/orders/new/checkout')

    fireEvent.change(await screen.findByLabelText('Khách đưa'), { target: { value: '' } })
    expect(screen.getByRole('button', { name: 'Hoàn tất' })).toBeDisabled()
    fireEvent.click(screen.getByLabelText(/Ghi nợ phần còn thiếu/))
    expect(screen.getByText('Chọn khách nợ.')).toBeInTheDocument()

    // Thu ngân chỉ chọn được khách "Cho phép nợ"
    fireEvent.click(await screen.findByRole('button', { name: /Chị Lan/ }))
    expect(screen.queryByRole('button', { name: /Anh Minh/ })).not.toBeInTheDocument()
    expect(screen.getByText('Nợ sau đơn này').nextSibling).toHaveTextContent('150.000đ')
    fireEvent.click(await completeButton())

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/orders/7/paid')
    })
    expect(sentBody(fetchMock, 'POST', checkoutUrl)).toMatchObject({
      payments: [],
      debtCustomerId: 5,
    })
  })

  // 4.8: khách nợ phải tìm lại được; máy chủ sẽ từ chối khách thiếu cả số điện thoại lẫn biển số
  it('chủ tiệm không thấy khách thiếu số điện thoại và biển số; không còn ai thì báo', async () => {
    const unreachable = { ...allowedDebtor, id: 7, name: 'Anh Tư', phone: null }
    fakeApi({
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      [customersPath]: () =>
        jsonResponse(200, { ...customerPage(), items: [unreachable], totalCount: 1 }),
    })
    renderApp('OWNER', '/orders/new/checkout')

    fireEvent.change(await screen.findByLabelText('Khách đưa'), { target: { value: '' } })
    fireEvent.click(screen.getByLabelText(/Ghi nợ phần còn thiếu/))

    expect(await screen.findByText(/Không có khách phù hợp/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /Anh Tư/ })).not.toBeInTheDocument()
  })
})

// M07: ghi rõ "Còn nợ" nếu có, để người bán không tưởng khách đã trả đủ
describe('thanh toán thành công', () => {
  it('đơn ghi nợ hiện còn nợ kèm tên khách', async () => {
    const owedOrder = {
      ...paidOrder,
      customerId: 5,
      customerName: 'Chị Lan',
      debtAmount: 20_000,
      remainingDebt: 20_000,
    }
    fakeApi({ 'GET /api/car-wash/orders/7': () => jsonResponse(200, owedOrder) })
    renderApp('CASHIER', '/orders/7/paid')

    expect(await screen.findByText('Còn nợ (Chị Lan)')).toBeInTheDocument()
    expect(screen.getByText('Còn nợ (Chị Lan)').nextSibling).toHaveTextContent('20.000đ')
  })
})
