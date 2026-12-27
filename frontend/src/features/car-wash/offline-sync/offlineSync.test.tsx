import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, jsonResponse, testDeviceCode } from '../../../test/fakeApi'
import { renderApp, signedInUserId } from '../../../test/renderApp'
import { deviceCopies } from '../../../storage/deviceCopies'
import { createDraftOrder, newLineOf } from '../sales/domain/draftOrder'
import { draftOrderStore } from '../sales/infrastructure/draftOrderStore'
import type { CheckoutRequest } from '../sales/salesApi'
import { carWash, orderDetail, paymentOptions, salesCatalog } from '../sales/salesTestData'
import type { OfflineOrder } from './offlineOrder'
import { offlineOrderStore } from './offlineOrderStore'
import type { OfflineCheckoutRequest, PendingOrderSummary } from './offlineSyncApi'

const optionsPath = 'GET /api/car-wash/sales/payment-options'
const catalogPath = 'GET /api/car-wash/sales/catalog'
const offlineCheckoutUrl = '/api/car-wash/orders/offline-checkout'
const offlineCheckoutPath = `POST ${offlineCheckoutUrl}`
const pendingListPath = 'GET /api/car-wash/pending-orders'
const pendingCountPath = 'GET /api/car-wash/pending-orders/count'
const otherSellerId = 99

const checkout: CheckoutRequest = {
  order: {
    clientOrderId: 'client-1',
    version: null,
    licensePlate: '59A-12345',
    customerName: null,
    customerPhone: null,
    orderDiscountType: null,
    orderDiscountAmount: null,
    orderDiscountPercent: null,
    lines: [
      {
        lineId: null,
        productId: carWash.id,
        quantity: '1',
        unitPrice: 50_000,
        discountType: null,
        discountAmount: null,
        discountPercent: null,
        newPrice: null,
        note: null,
      },
    ],
  },
  paymentAttemptId: 'attempt-1',
  expectedAmountDue: 50_000,
  payments: [{ paymentMethodId: 1, fundId: null, amount: 50_000 }],
}

function offlineOrder(overrides: Partial<OfflineOrder> = {}): OfflineOrder {
  return {
    kind: 'OFFLINE_SALE',
    paymentAttemptId: 'attempt-1',
    sellerId: signedInUserId,
    sellerName: 'Nguyễn Thị Lan',
    temporaryCode: `T-${testDeviceCode}-0001`,
    soldAt: '2026-12-07T03:00:00.000Z',
    lastConnectedAt: '2026-12-07T02:00:00.000Z',
    checkout,
    paymentMethodNames: ['Tiền mặt'],
    lastError: null,
    ...overrides,
  }
}

function setOnline(isOnline: boolean) {
  vi.spyOn(navigator, 'onLine', 'get').mockReturnValue(isOnline)
}

function sentOfflineBodies(fetchMock: ReturnType<typeof fakeApi>): OfflineCheckoutRequest[] {
  return fetchMock.mock.calls
    .filter(([input]) => input === offlineCheckoutUrl)
    .map(([, init]) => JSON.parse(init?.body as string) as OfflineCheckoutRequest)
}

const invoiceResult = () =>
  jsonResponse(200, {
    outcome: 'INVOICE',
    orderId: 7,
    pendingOrderId: null,
    pendingStatus: null,
    blockReason: null,
  })

beforeEach(async () => {
  for (const order of await offlineOrderStore.list()) {
    await offlineOrderStore.remove(order.paymentAttemptId)
  }
  await draftOrderStore.clearAll()
})

afterEach(() => {
  vi.restoreAllMocks()
  vi.unstubAllGlobals()
})

// M06, M07 khi mất mạng (F48, mục 4.10)
describe('bán khi mất mạng', () => {
  it('mở Tạo đơn là đã giữ hình thức thanh toán, để mất mạng trước lần thu đầu tiên vẫn thu được', async () => {
    await deviceCopies.remove('payment-options')
    fakeApi({
      [catalogPath]: () => jsonResponse(200, salesCatalog),
      [optionsPath]: () => jsonResponse(200, paymentOptions),
    })
    renderApp('CASHIER', '/orders/new')

    await waitFor(async () => {
      expect(await deviceCopies.load('payment-options', 1)).toEqual(paymentOptions)
    })
  })

  it('máy báo mất mạng: Hoàn tất lưu ngay trên máy, có mã tạm, nút trên thanh đầu trang báo đơn chờ', async () => {
    await deviceCopies.save('sync-clock', 1, {
      deviceCode: testDeviceCode,
      serverTime: new Date().toISOString(),
      offsetMs: 0,
    })
    await draftOrderStore.save({
      ...createDraftOrder(signedInUserId, 'client-1'),
      lines: [newLineOf(carWash, 'line-1')],
    })
    setOnline(false)
    const fetchMock = fakeApi({ [optionsPath]: () => jsonResponse(200, paymentOptions) })
    renderApp('CASHIER', '/orders/new/checkout')

    const complete = await screen.findByRole('button', { name: 'Hoàn tất' })
    await waitFor(() => {
      expect(complete).toBeEnabled()
    })
    fireEvent.click(complete)

    expect(
      await screen.findByRole('heading', { name: 'Đã lưu trên máy, chờ đồng bộ' }),
    ).toBeInTheDocument()
    expect(screen.getByText(/^T-TB000001-\d{4}$/)).toBeInTheDocument()
    // Nút nhỏ trên thanh đầu trang (sửa ở 1.41); trình đọc màn hình đọc đủ câu
    const menu = within(screen.getByRole('navigation', { name: 'Menu ngang' }))
    expect(
      await menu.findByRole('link', {
        name: 'Đang ngoại tuyến. Đơn sẽ lưu trên máy này. 1 đơn chờ đồng bộ',
      }),
    ).toHaveTextContent('Ngoại tuyến · 1 chờ')
    expect(fetchMock.mock.calls.some(([input]) => input === '/api/car-wash/orders/checkout')).toBe(
      false,
    )
  })
})

// M25 tab Trên máy này (F48, F49, NT21, NT25)
describe('đồng bộ đơn trên máy', () => {
  it('tự gửi đơn của mình theo thứ tự bán; máy chủ nhận thì xoá khỏi máy', async () => {
    await offlineOrderStore.save(
      offlineOrder({
        paymentAttemptId: 'attempt-later',
        temporaryCode: 'T-TB000001-0002',
        soldAt: '2026-12-07T04:00:00.000Z',
      }),
    )
    await offlineOrderStore.save(offlineOrder())
    const fetchMock = fakeApi({
      [catalogPath]: () => jsonResponse(200, salesCatalog),
      [offlineCheckoutPath]: invoiceResult,
    })
    renderApp('CASHIER', '/orders/sync')

    expect(await screen.findByText('Mọi đơn đã đồng bộ ✓')).toBeInTheDocument()
    const bodies = sentOfflineBodies(fetchMock)
    expect(bodies.map((body) => body.temporaryCode)).toEqual(['T-TB000001-0001', 'T-TB000001-0002'])
    expect(bodies[0]).toMatchObject({
      sellerId: signedInUserId,
      soldAt: '2026-12-07T03:00:00.000Z',
      lastConnectedAt: '2026-12-07T02:00:00.000Z',
      checkout: { paymentAttemptId: 'attempt-1' },
    })
    expect(await offlineOrderStore.list()).toEqual([])
  })

  it('chưa tới được máy chủ: đơn vẫn giữ, Đồng bộ ngay báo chưa gửi được', async () => {
    await offlineOrderStore.save(offlineOrder())
    fakeApi({
      [catalogPath]: () => jsonResponse(200, salesCatalog),
      [offlineCheckoutPath]: () => {
        throw new TypeError('Failed to fetch')
      },
    })
    renderApp('CASHIER', '/orders/sync')

    expect(await screen.findByText('T-TB000001-0001')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Đồng bộ ngay' }))

    expect(await screen.findByText(/Chưa gửi được lên máy chủ/)).toBeInTheDocument()
    expect(screen.getByText('T-TB000001-0001')).toBeInTheDocument()
    expect(await offlineOrderStore.list()).toHaveLength(1)
  })

  it('thu ngân không thấy đơn của người khác trên máy, chỉ biết số đơn để nhờ chủ tiệm', async () => {
    await offlineOrderStore.save(offlineOrder({ sellerId: otherSellerId }))
    const fetchMock = fakeApi({})
    renderApp('CASHIER', '/orders/sync')

    expect(await screen.findByText('Mọi đơn đã đồng bộ ✓')).toBeInTheDocument()
    expect(screen.getByText(/Còn 1 đơn của người khác trên máy/)).toBeInTheDocument()
    expect(sentOfflineBodies(fetchMock)).toEqual([])
  })

  it('chủ tiệm gửi hộ đơn của người khác; máy chủ đưa vào Chờ xử lý', async () => {
    await offlineOrderStore.save(
      offlineOrder({ sellerId: otherSellerId, sellerName: 'Trần Văn Bình' }),
    )
    const fetchMock = fakeApi({
      [catalogPath]: () => jsonResponse(200, salesCatalog),
      [pendingCountPath]: () => jsonResponse(200, { count: 0 }),
      [offlineCheckoutPath]: () =>
        jsonResponse(200, {
          outcome: 'PENDING',
          orderId: null,
          pendingOrderId: 3,
          pendingStatus: 'WAITING',
          blockReason: 'Chủ tiệm gửi hộ',
        }),
    })
    renderApp('OWNER', '/orders/sync')

    expect(await screen.findByText(/Người bán: Trần Văn Bình/)).toBeInTheDocument()
    expect(sentOfflineBodies(fetchMock)).toEqual([])
    fireEvent.click(screen.getByRole('button', { name: 'Gửi hộ' }))

    expect(await screen.findByText('Mọi đơn đã đồng bộ ✓')).toBeInTheDocument()
    expect(sentOfflineBodies(fetchMock)[0]).toMatchObject({ sellerId: otherSellerId })
  })

  it('đơn ghi nợ chờ xác nhận: gửi lại đúng thanh toán cũ, có hoá đơn thì xoá khỏi máy', async () => {
    const debtCheckout = { ...checkout, debtCustomerId: 5 }
    await offlineOrderStore.save(
      offlineOrder({
        kind: 'UNCONFIRMED_DEBT',
        temporaryCode: null,
        lastConnectedAt: null,
        checkout: debtCheckout,
      }),
    )
    const fetchMock = fakeApi({
      [catalogPath]: () => jsonResponse(200, salesCatalog),
      'POST /api/car-wash/orders/checkout': () =>
        jsonResponse(200, orderDetail({ status: 'COMPLETED', invoiceCode: 'HD000007' })),
    })
    renderApp('CASHIER', '/orders/sync')

    expect(await screen.findByText('Mọi đơn đã đồng bộ ✓')).toBeInTheDocument()
    const sent = fetchMock.mock.calls.find(([input]) => input === '/api/car-wash/orders/checkout')
    expect(JSON.parse(sent?.[1]?.body as string)).toEqual(debtCheckout)
  })

  it('bỏ đơn ghi nợ khỏi máy phải xác nhận trước (mục 8.3)', async () => {
    setOnline(false)
    await offlineOrderStore.save(
      offlineOrder({
        kind: 'UNCONFIRMED_DEBT',
        temporaryCode: null,
        lastConnectedAt: null,
        lastError: 'Khách không được ghi nợ',
      }),
    )
    fakeApi({ [catalogPath]: () => jsonResponse(200, salesCatalog) })
    renderApp('CASHIER', '/orders/sync')

    fireEvent.click(await screen.findByRole('button', { name: 'Bỏ khỏi máy' }))
    const sheet = screen.getByRole('dialog')
    expect(await offlineOrderStore.list()).toHaveLength(1)
    fireEvent.click(within(sheet).getByRole('button', { name: 'Bỏ khỏi máy' }))

    expect(await screen.findByText('Mọi đơn đã đồng bộ ✓')).toBeInTheDocument()
    expect(await offlineOrderStore.list()).toHaveLength(0)
  })
})

function pendingSummary(overrides: Partial<PendingOrderSummary> = {}): PendingOrderSummary {
  const original: OfflineCheckoutRequest = {
    checkout,
    sellerId: signedInUserId,
    temporaryCode: 'T-TB000001-0001',
    soldAt: '2026-12-01T03:00:00.000Z',
    lastConnectedAt: '2026-12-01T02:00:00.000Z',
  }
  return {
    id: 3,
    temporaryCode: 'T-TB000001-0001',
    status: 'WAITING',
    blockReason: 'Máy chủ tính ra số tiền khác',
    amountKept: 95_000,
    serverAmountDue: 90_000,
    sellerName: 'Nguyễn Thị Lan',
    senderName: 'Nguyễn Thị Lan',
    deviceCode: testDeviceCode,
    createdAt: new Date().toISOString(),
    orderId: null,
    note: null,
    payload: JSON.stringify(original),
    ...overrides,
  }
}

// M25 tab Chờ xử lý (F49, NT22, NT25)
// Lối vào M25 ở M08 luôn có (mục 4.10, ghi giấy bước 3) nhưng chỉ nổi bật khi còn đơn
describe('lối vào chờ đồng bộ', () => {
  // Sửa ở 1.41: điện thoại chỉ có biểu tượng và số ở góc phải thanh đầu trang
  it('thanh đầu trang có nút mất mạng ghi số đơn chờ, chạm mở M25', async () => {
    setOnline(false)
    await offlineOrderStore.save(offlineOrder())
    fakeApi({})
    renderApp('CASHIER', '/')

    const header = within(screen.getByRole('banner'))
    const status = await header.findByRole('link', {
      name: 'Đang ngoại tuyến. Đơn sẽ lưu trên máy này. 1 đơn chờ đồng bộ',
    })
    expect(status).toHaveTextContent(/^1$/)
    expect(status).toHaveAttribute('href', '/orders/sync')
  })

  it('M08 ghi nhạt "Đã đồng bộ hết" khi máy không còn đơn', async () => {
    fakeApi({})
    renderApp('CASHIER', '/orders')

    expect(await screen.findByRole('link', { name: 'Đã đồng bộ hết ✓' })).toHaveAttribute(
      'href',
      '/orders/sync',
    )
  })

  it('M08 ghi số đơn chờ đồng bộ khi máy còn đơn', async () => {
    setOnline(false)
    await offlineOrderStore.save(offlineOrder())
    fakeApi({})
    renderApp('CASHIER', '/orders')

    expect(await screen.findByRole('link', { name: '1 đơn chờ đồng bộ ›' })).toBeInTheDocument()
  })

  it('M02 của chủ tiệm nói rõ đơn chờ xử lý là đơn bán lúc mất mạng', async () => {
    fakeApi({ [pendingCountPath]: () => jsonResponse(200, { count: 2 }) })
    renderApp('OWNER', '/')

    expect(
      await screen.findByRole('link', { name: '2 đơn bán lúc mất mạng cần xử lý ›' }),
    ).toHaveAttribute('href', '/orders/sync?tab=PENDING')
  })
})

describe('đơn chờ xử lý', () => {
  it('ghi đơn thu dư: hiện trước hoá đơn và phần thu khác, ghi xong mở hoá đơn', async () => {
    const fetchMock = fakeApi({
      [catalogPath]: () => jsonResponse(200, salesCatalog),
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      [pendingListPath]: () => jsonResponse(200, [pendingSummary()]),
      [pendingCountPath]: () => jsonResponse(200, { count: 1 }),
      'POST /api/car-wash/pending-orders/3/record': () => jsonResponse(200, { orderId: 7 }),
      'GET /api/car-wash/orders/7': () => jsonResponse(200, orderDetail()),
    })
    const router = renderApp('OWNER', '/orders/sync?tab=PENDING')

    expect(await screen.findByText('Lý do: Máy chủ tính ra số tiền khác')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Ghi thành hoá đơn' }))
    const sheet = await screen.findByRole('dialog')

    expect(
      await within(sheet).findByText(/Hoá đơn 90.000đ, phần dư 5.000đ ghi phiếu thu khác/),
    ).toBeInTheDocument()
    fireEvent.click(within(sheet).getByRole('button', { name: 'Ghi thành hoá đơn' }))

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/orders/7')
    })
    const sent = fetchMock.mock.calls.find(
      ([input]) => input === '/api/car-wash/pending-orders/3/record',
    )
    expect(JSON.parse(sent?.[1]?.body as string)).toEqual({})
  })

  it('giờ bán ở sau giờ hiện tại thì báo và không cho ghi', async () => {
    fakeApi({
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      [pendingListPath]: () => jsonResponse(200, [pendingSummary()]),
      [pendingCountPath]: () => jsonResponse(200, { count: 1 }),
    })
    renderApp('OWNER', '/orders/sync?tab=PENDING')
    fireEvent.click(await screen.findByRole('button', { name: 'Ghi thành hoá đơn' }))
    const sheet = await screen.findByRole('dialog')

    fireEvent.change(await within(sheet).findByLabelText('Giờ bán'), {
      target: { value: '2099-01-01T08:00' },
    })

    expect(within(sheet).getByText(/Giờ bán ở sau giờ hiện tại/)).toBeInTheDocument()
    expect(within(sheet).getByRole('button', { name: 'Ghi thành hoá đơn' })).toBeDisabled()
  })

  it('bỏ đơn cần lý do 3–200 ký tự', async () => {
    const fetchMock = fakeApi({
      [catalogPath]: () => jsonResponse(200, salesCatalog),
      [pendingListPath]: () => jsonResponse(200, [pendingSummary()]),
      [pendingCountPath]: () => jsonResponse(200, { count: 1 }),
      'POST /api/car-wash/pending-orders/3/discard': () => new Response(null, { status: 204 }),
    })
    renderApp('OWNER', '/orders/sync?tab=PENDING')

    fireEvent.click(await screen.findByRole('button', { name: 'Bỏ' }))
    const sheet = await screen.findByRole('dialog')
    fireEvent.change(within(sheet).getByLabelText(/Lý do bỏ/), { target: { value: 'ab' } })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Bỏ đơn' }))
    expect(within(sheet).getByText('Lý do từ 3 đến 200 ký tự')).toBeInTheDocument()

    fireEvent.change(within(sheet).getByLabelText(/Lý do bỏ/), {
      target: { value: 'Đã trả lại tiền khách' },
    })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Bỏ đơn' }))

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
    const sent = fetchMock.mock.calls.find(
      ([input]) => input === '/api/car-wash/pending-orders/3/discard',
    )
    expect(JSON.parse(sent?.[1]?.body as string)).toEqual({ reason: 'Đã trả lại tiền khách' })
  })
})

// Mục 4.10, quy tắc 7: khung phòng trọ cũng phải biết đơn chờ đồng bộ của rửa xe
describe('đăng xuất từ phòng trọ', () => {
  it('còn đơn chờ đồng bộ thì không đăng xuất được', async () => {
    await offlineOrderStore.save(offlineOrder())
    const fetchMock = fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, { isSuperAdmin: true, properties: [] }),
      [offlineCheckoutPath]: () => {
        throw new TypeError('Failed to fetch')
      },
    })
    renderApp('SUPER_ADMIN', '/more')
    await screen.findByText(/1 đơn chờ đồng bộ/)
    const moduleTabs = await screen.findByRole('navigation', { name: 'Chuyển phần' })
    fireEvent.click(within(moduleTabs).getByRole('link', { name: 'Nhà trọ' }))
    await screen.findByRole('heading', { name: 'Tất cả nhà trọ' })

    const menu = screen.getByRole('navigation', { name: 'Menu dưới' })
    fireEvent.click(within(menu).getByRole('link', { name: 'Thêm' }))
    const main = within(screen.getByRole('main'))
    fireEvent.click(main.getByRole('button', { name: 'Đăng xuất' }))

    expect(main.getByRole('alert')).toHaveTextContent('Còn 1 đơn chờ đồng bộ')
    expect(fetchMock.mock.calls.map(([input]) => input)).not.toContain('/api/auth/logout')
  })
})
