import { fireEvent, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, jsonResponse } from '../../../test/fakeApi'
import { renderApp } from '../../../test/renderApp'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import { presetPeriod } from '../../../shared/period/period'
import { waitingTimeLabel, type Overview } from './overviewApi'

const today = vietnamDateOf(new Date())
const shopNamePath = 'GET /api/settings/shop-name'

function overviewPath(from: string, to = today): string {
  return `GET /api/car-wash/overview?from=${from}&to=${to}`
}

const overview: Overview = {
  from: today,
  to: today,
  netRevenue: 1_500_000,
  invoiceCount: 1,
  averageOrderValue: 1_500_000,
  draftCount: 1,
  oldestDrafts: [
    {
      id: 9,
      orderCode: 'DH000009',
      invoiceCode: null,
      status: 'DRAFT',
      licensePlate: '51A-123.45',
      customerName: null,
      amountDue: 200_000,
      createdAt: new Date().toISOString(),
      completedAt: null,
      cancelledAt: null,
      cancelReason: null,
      paymentMethodNames: [],
      remainingDebt: 0,
    },
  ],
}

afterEach(() => {
  vi.unstubAllGlobals()
})

// M02 (F35)
describe('tổng quan', () => {
  it('chủ tiệm thấy doanh thu, số hoá đơn, đơn chờ; thẻ doanh thu sang báo cáo', async () => {
    fakeApi({
      [shopNamePath]: () => jsonResponse(200, { name: 'Rửa xe Minh' }),
      [overviewPath(today)]: () => jsonResponse(200, overview),
    })
    renderApp('OWNER', '/')

    expect(await screen.findByRole('link', { name: /Doanh thu thuần/ })).toHaveAttribute(
      'href',
      '/reports?period=TODAY',
    )
    expect(screen.getByText('Giá trị đơn trung bình')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /51A-123.45/ })).toHaveAttribute('href', '/orders/9')
    expect(await screen.findByText('Rửa xe Minh')).toBeInTheDocument()
  })

  it('chủ tiệm chọn Tháng này thì tải số của tháng', async () => {
    const thisMonth = presetPeriod('THIS_MONTH', today)
    fakeApi({
      [shopNamePath]: () => jsonResponse(200, { name: null }),
      [overviewPath(today)]: () => jsonResponse(200, overview),
      [overviewPath(thisMonth.from)]: () =>
        jsonResponse(200, { ...overview, netRevenue: 9_000_000 }),
    })
    renderApp('OWNER', '/')
    await screen.findAllByText('1.500.000đ')

    fireEvent.click(screen.getByRole('button', { name: 'Tháng này' }))

    expect(await screen.findByText('9.000.000đ')).toBeInTheDocument()
  })

  it('thu ngân chỉ xem hôm nay; thẻ doanh thu sang danh sách đơn; chưa có hoá đơn thì báo', async () => {
    fakeApi({
      [shopNamePath]: () => jsonResponse(200, { name: null }),
      [overviewPath(today)]: () =>
        jsonResponse(200, { ...overview, netRevenue: 0, invoiceCount: 0, averageOrderValue: 0 }),
    })
    renderApp('CASHIER', '/')

    expect(await screen.findByText('Hôm nay chưa có hoá đơn')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Tuần này' })).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Doanh thu thuần/ })).toHaveAttribute('href', '/orders')
  })
})

describe('thời gian chờ', () => {
  const now = new Date('2026-12-01T10:00:00Z')

  it.each([
    ['2026-12-01T09:35:00Z', 'Chờ 25 phút'],
    ['2026-12-01T07:59:00Z', 'Chờ 2 giờ'],
    ['2026-11-28T10:00:00Z', 'Chờ 3 ngày'],
  ])('tạo lúc %s thì ghi "%s"', (createdAt, label) => {
    expect(waitingTimeLabel(createdAt, now)).toBe(label)
  })
})
