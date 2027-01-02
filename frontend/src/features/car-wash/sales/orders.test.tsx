import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  fakeApi,
  jsonResponse,
  noContentResponse,
  problemResponse,
  sentBody,
} from '../../../test/fakeApi'
import { renderApp, signedInUserId } from '../../../test/renderApp'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import { presetPeriod } from '../../../shared/period/period'
import { draftOrderStore } from './infrastructure/draftOrderStore'
import type { OrderLineDetail, OrderListItem, OrderListPage, OrderListTab } from './salesApi'
import { createDraftOrder, newLineOf } from './domain/draftOrder'
import { carWash, orderDetail, paymentOptions } from './salesTestData'

const today = vietnamDateOf(new Date())
const optionsPath = 'GET /api/car-wash/sales/payment-options'

function listPath(tab: OrderListTab, from = today, to = today): string {
  return `GET /api/car-wash/orders?tab=${tab}&from=${from}&to=${to}`
}

// Nhãn "Đang chờ (2)" chỉ xin số đơn, trang một dòng
function countPath(tab: OrderListTab, from = today, to = today): string {
  return `${listPath(tab, from, to)}&pageSize=1`
}

function listPage(items: OrderListItem[], amount = 0): OrderListPage {
  return {
    items,
    summary: {
      count: items.length,
      amount,
      paymentMethodAmount: null,
      isFiltered: false,
      remainingDebtAmount: 0,
    },
    page: 1,
    pageSize: 50,
  }
}

const invoiceItem: OrderListItem = {
  id: 7,
  orderCode: 'DH000007',
  invoiceCode: 'HD000007',
  status: 'COMPLETED',
  licensePlate: '51A-000.00',
  customerName: null,
  amountDue: 1_500_000,
  createdAt: new Date().toISOString(),
  completedAt: new Date().toISOString(),
  cancelledAt: null,
  cancelReason: null,
  paymentMethodNames: ['Tiền mặt', 'Chuyển khoản'],
  remainingDebt: 0,
}

const draftItem: OrderListItem = {
  ...invoiceItem,
  id: 8,
  orderCode: 'DH000008',
  invoiceCode: null,
  status: 'DRAFT',
  completedAt: null,
  paymentMethodNames: [],
  remainingDebt: 0,
}

const savedLine: OrderLineDetail = {
  id: 81,
  productId: 1,
  productCode: 'SP000001',
  productName: 'Rửa xe máy',
  unit: null,
  categoryName: 'Rửa xe',
  quantity: '2',
  unitPrice: 50_000,
  discountType: null,
  discountAmount: null,
  discountPercent: null,
  discountedPrice: 50_000,
  listAmount: 100_000,
  lineAmount: 100_000,
  allocatedOrderDiscount: 0,
  netRevenue: 100_000,
  note: null,
  allowsFractionalQuantity: false,
  requiresPriceAtSale: false,
}

const paidInvoice = orderDetail({
  status: 'COMPLETED',
  invoiceCode: 'HD000007',
  completedAt: new Date().toISOString(),
  lines: [savedLine],
  payments: [
    { id: 1, paymentMethodName: 'Tiền mặt', fundId: 10, fundName: 'Tiền mặt', amount: 100_000 },
  ],
})

beforeEach(async () => {
  await draftOrderStore.clear(signedInUserId)
})

afterEach(() => {
  vi.unstubAllGlobals()
})

// M08 (F21, F22, NT08)
describe('danh sách đơn', () => {
  it('thu ngân xem hôm nay: tổng doanh thu, dòng theo ngày và hình thức kết hợp', async () => {
    fakeApi({
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      [listPath('INVOICES')]: () => jsonResponse(200, listPage([invoiceItem], 1_500_000)),
      [listPath('DRAFTS')]: () => jsonResponse(200, listPage([draftItem])),
      [countPath('DRAFTS')]: () => jsonResponse(200, listPage([draftItem])),
    })
    renderApp('CASHIER', '/orders')

    expect(await screen.findByText('HD000007')).toBeInTheDocument()
    expect(screen.getByText(/^HÔM NAY,/)).toBeInTheDocument()
    expect(screen.getByText('Tiền mặt + Chuyển khoản')).toBeInTheDocument()
    expect(screen.getByText('Doanh thu').nextSibling).toHaveTextContent('1.500.000đ')
    expect(screen.getByRole('button', { name: 'Đang chờ (1)' })).toBeInTheDocument()
    // Thu ngân không chọn được ngày khác (bảng 2.2)
    expect(screen.queryByRole('button', { name: /\d ▾$/ })).not.toBeInTheDocument()
  })

  it('chủ tiệm chọn Hôm qua thì tải đơn hôm qua', async () => {
    const yesterday = presetPeriod('YESTERDAY', today).from
    fakeApi({
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      [listPath('INVOICES')]: () => jsonResponse(200, listPage([])),
      [listPath('DRAFTS')]: () => jsonResponse(200, listPage([])),
      [countPath('DRAFTS')]: () => jsonResponse(200, listPage([])),
      [listPath('INVOICES', yesterday, yesterday)]: () =>
        jsonResponse(200, listPage([invoiceItem], 1_500_000)),
      [listPath('DRAFTS', yesterday, yesterday)]: () => jsonResponse(200, listPage([])),
      [countPath('DRAFTS', yesterday, yesterday)]: () => jsonResponse(200, listPage([])),
    })
    renderApp('OWNER', '/orders')

    expect(await screen.findByText('Không có hoá đơn trong thời gian này')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: /\d ▾$/ }))
    fireEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: /^Hôm qua/ }))

    expect(await screen.findByText('HD000007')).toBeInTheDocument()
  })

  it('gõ xong thì tìm trong khoảng thời gian đang chọn', async () => {
    fakeApi({
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      [listPath('INVOICES')]: () => jsonResponse(200, listPage([])),
      [listPath('DRAFTS')]: () => jsonResponse(200, listPage([])),
      [countPath('DRAFTS')]: () => jsonResponse(200, listPage([])),
      [`${listPath('INVOICES')}&search=51A`]: () =>
        jsonResponse(200, listPage([invoiceItem], 1_500_000)),
    })
    const router = renderApp('CASHIER', '/orders')

    fireEvent.change(await screen.findByLabelText('Tìm đơn'), { target: { value: '51A' } })

    expect(await screen.findByText('HD000007')).toBeInTheDocument()
    expect(router.state.location.search).toBe('?q=51A')
  })

  it('hoá đơn còn nợ ghi chữ đỏ, tổng có "Trong đó còn nợ", lọc Còn nợ gửi lên máy chủ', async () => {
    const owing = { ...invoiceItem, remainingDebt: 1_000_000 }
    const withDebt = listPage([owing], 1_500_000)
    const debtPage = {
      ...withDebt,
      summary: { ...withDebt.summary, remainingDebtAmount: 1_000_000 },
    }
    fakeApi({
      [optionsPath]: () => jsonResponse(200, paymentOptions),
      [listPath('INVOICES')]: () => jsonResponse(200, debtPage),
      [`${listPath('INVOICES')}&filter=OWING`]: () =>
        jsonResponse(200, { ...debtPage, summary: { ...debtPage.summary, isFiltered: true } }),
      [listPath('DRAFTS')]: () => jsonResponse(200, listPage([])),
      [countPath('DRAFTS')]: () => jsonResponse(200, listPage([])),
    })
    const router = renderApp('CASHIER', '/orders')

    expect(await screen.findByText('Còn nợ 1.000.000đ', { exact: false })).toHaveClass(
      'danger-amount',
    )
    expect(screen.getByText('Trong đó còn nợ').nextSibling).toHaveTextContent('1.000.000đ')
    fireEvent.click(screen.getByRole('button', { name: 'Còn nợ' }))

    expect(await screen.findByText('Doanh thu (tổng theo bộ lọc)')).toBeInTheDocument()
    expect(router.state.location.search).toBe('?owing=1')
  })

  it('bấm đơn đang chờ thì mở vào giỏ hàng', async () => {
    const draft = orderDetail({ id: 8, orderCode: 'DH000008', lines: [savedLine] })
    const router = renderAppWithDrafts(draft)

    fireEvent.click(await screen.findByRole('button', { name: /DH000008/ }))

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/orders/new/cart')
    })
    expect(await screen.findByRole('heading', { name: 'Đơn DH000008' })).toBeInTheDocument()
  })
})

describe('đơn đang chờ vừa được thu ở máy khác', () => {
  it('không mở vào giỏ mà báo đơn không còn lưu tạm', async () => {
    const router = renderAppWithDrafts(
      orderDetail({ id: 8, status: 'COMPLETED', invoiceCode: 'HD000008' }),
    )

    fireEvent.click(await screen.findByRole('button', { name: /DH000008/ }))

    expect(await screen.findByText(/Đơn không còn lưu tạm/)).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/orders')
  })
})

function renderAppWithDrafts(draft: ReturnType<typeof orderDetail>) {
  fakeApi({
    [optionsPath]: () => jsonResponse(200, paymentOptions),
    [listPath('DRAFTS')]: () => jsonResponse(200, listPage([draftItem])),
    [countPath('DRAFTS')]: () => jsonResponse(200, listPage([draftItem])),
    [`GET /api/car-wash/orders/${String(draft.id)}`]: () => jsonResponse(200, draft),
  })
  return renderApp('CASHIER', '/orders?tab=DRAFTS')
}

// M09 (F23, F24, NT09, NT13)
describe('chi tiết và huỷ hoá đơn', () => {
  it('thu ngân xem hoá đơn không có nút huỷ', async () => {
    fakeApi({ 'GET /api/car-wash/orders/7': () => jsonResponse(200, paidInvoice) })
    renderApp('CASHIER', '/orders/7')

    expect(await screen.findByRole('heading', { name: 'HD000007' })).toBeInTheDocument()
    expect(screen.getByText('Đã thu đủ')).toBeInTheDocument()
    expect(screen.getByText('Từ đơn DH000007')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Huỷ đơn' })).not.toBeInTheDocument()
  })

  it('hoá đơn có ghi nợ hiện phần nợ, còn nợ và nút Thu nợ mở M22 kèm hoá đơn', async () => {
    const owedInvoice = {
      ...paidInvoice,
      customerId: 5,
      customerName: 'Chị Lan',
      debtAmount: 1_000_000,
      remainingDebt: 400_000,
    }
    fakeApi({ 'GET /api/car-wash/orders/7': () => jsonResponse(200, owedInvoice) })
    renderApp('CASHIER', '/orders/7')

    expect(await screen.findByText('Ghi nợ (Chị Lan)')).toBeInTheDocument()
    expect(screen.getByText('Còn nợ').nextSibling).toHaveTextContent('400.000đ')
    expect(screen.getByRole('link', { name: 'Thu nợ' })).toHaveAttribute(
      'href',
      '/customers/5/collect?orderId=7',
    )
  })

  it('hoá đơn đã thu hết nợ không còn nút Thu nợ', async () => {
    const settledInvoice = {
      ...paidInvoice,
      customerId: 5,
      customerName: 'Chị Lan',
      debtAmount: 1_000_000,
      remainingDebt: 0,
    }
    fakeApi({ 'GET /api/car-wash/orders/7': () => jsonResponse(200, settledInvoice) })
    renderApp('CASHIER', '/orders/7')

    expect(await screen.findByText('Ghi nợ (Chị Lan)')).toBeInTheDocument()
    expect(screen.queryByText('Còn nợ')).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Thu nợ' })).not.toBeInTheDocument()
  })

  it('chủ tiệm huỷ hoá đơn: lý do từ 3 ký tự, hiện số hoàn theo quỹ rồi gửi', async () => {
    const fetchMock = fakeApi({
      'GET /api/car-wash/orders/7': () => jsonResponse(200, paidInvoice),
      'GET /api/car-wash/orders/7/fund-entries': () => jsonResponse(200, []),
      'POST /api/car-wash/orders/7/cancel-invoice': () => noContentResponse(),
    })
    renderApp('OWNER', '/orders/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Huỷ đơn' }))
    const sheet = screen.getByRole('dialog', { name: 'Huỷ hoá đơn' })
    expect(within(sheet).getByText('Hoàn từ Tiền mặt').nextSibling).toHaveTextContent('100.000đ')
    fireEvent.change(within(sheet).getByLabelText(/Lý do/), { target: { value: 'ab' } })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Xác nhận huỷ' }))
    expect(within(sheet).getByText('Lý do huỷ hoá đơn từ 3 đến 200 ký tự')).toBeInTheDocument()

    fireEvent.change(within(sheet).getByLabelText(/Lý do/), { target: { value: 'Nhập sai' } })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Xác nhận huỷ' }))

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/orders/7/cancel-invoice')).toEqual({
      reason: 'Nhập sai',
    })
  })

  // Ví dụ 6.5, ngày 04/12: trả trước 500.000đ tiền mặt, thu nợ 600.000đ vào tài khoản; huỷ hoàn cả hai (6.5 quy tắc 5)
  it('huỷ hoá đơn đã thu nợ hiện cả tiền thu nợ sẽ hoàn ở quỹ đã nhận', async () => {
    const collectedInvoice = {
      ...paidInvoice,
      customerId: 5,
      customerName: 'Chị Lan',
      amountDue: 1_500_000,
      debtAmount: 1_000_000,
      payments: [
        { id: 1, paymentMethodName: 'Tiền mặt', fundId: 10, fundName: 'Tiền mặt', amount: 500_000 },
      ],
      debtCollections: [{ fundId: 20, fundName: 'Tài khoản A', amount: 600_000 }],
    }
    fakeApi({
      'GET /api/car-wash/orders/7': () => jsonResponse(200, collectedInvoice),
      'GET /api/car-wash/orders/7/fund-entries': () => jsonResponse(200, []),
    })
    renderApp('OWNER', '/orders/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Huỷ đơn' }))

    const sheet = screen.getByRole('dialog', { name: 'Huỷ hoá đơn' })
    expect(within(sheet).getByText('Hoàn từ Tiền mặt').nextSibling).toHaveTextContent('500.000đ')
    expect(within(sheet).getByText('Hoàn từ Tài khoản A').nextSibling).toHaveTextContent('600.000đ')
  })

  it('huỷ hoá đơn mà quỹ không đủ tiền hoàn thì cảnh báo, vẫn cho xác nhận (M09)', async () => {
    fakeApi({
      'GET /api/car-wash/orders/7': () => jsonResponse(200, paidInvoice),
      'GET /api/car-wash/orders/7/fund-entries': () => jsonResponse(200, []),
      [`GET /api/car-wash/funds/balances?from=${today}&to=${today}`]: () =>
        jsonResponse(200, { funds: [{ fund: { id: 10 }, balance: { closing: 50_000 } }] }),
    })
    renderApp('OWNER', '/orders/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Huỷ đơn' }))

    const sheet = screen.getByRole('dialog', { name: 'Huỷ hoá đơn' })
    expect(
      await within(sheet).findByText('Tiền mặt đang còn 50.000đ. Sau khi hoàn quỹ sẽ âm.'),
    ).toBeInTheDocument()
    expect(within(sheet).getByRole('button', { name: 'Xác nhận huỷ' })).toBeEnabled()
  })

  it('quản trị xoá hoá đơn: gõ lại mã, vào Thùng rác rồi về danh sách (F54)', async () => {
    const remove = vi.fn(noContentResponse)
    fakeApi({
      'GET /api/car-wash/orders/7': () => jsonResponse(200, paidInvoice),
      'GET /api/car-wash/orders/7/fund-entries': () => jsonResponse(200, []),
      'DELETE /api/car-wash/orders/7?confirmedCode=HD000007': remove,
    })
    const router = renderApp('ADMINISTRATOR', '/orders/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Xoá hoá đơn' }))
    fireEvent.change(screen.getByLabelText('Gõ mã HD000007 để xác nhận'), {
      target: { value: 'HD000007' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Xoá hoá đơn' }))

    expect(await screen.findByText('Đã chuyển HD000007 vào Thùng rác.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/orders')
    expect(remove).toHaveBeenCalledTimes(1)
  })

  it('phiếu thu nợ trả chung: báo đúng mã phiếu phải huỷ (F54)', async () => {
    fakeApi({
      'GET /api/car-wash/orders/7': () => jsonResponse(200, paidInvoice),
      'GET /api/car-wash/orders/7/fund-entries': () => jsonResponse(200, []),
      'DELETE /api/car-wash/orders/7?confirmedCode=': () =>
        jsonResponse(409, { code: 'INVOICE_SHARES_RECEIPT', receiptCode: 'TN000003' }),
    })
    renderApp('ADMINISTRATOR', '/orders/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Xoá hoá đơn' }))
    fireEvent.click(screen.getByRole('button', { name: 'Xoá hoá đơn' }))

    expect(await screen.findByText(/^TN000003: Có phiếu thu nợ trả chung/)).toBeInTheDocument()
  })

  it('chủ tiệm không thấy nút xoá hoá đơn (bảng 2.2)', async () => {
    fakeApi({
      'GET /api/car-wash/orders/7': () => jsonResponse(200, paidInvoice),
      'GET /api/car-wash/orders/7/fund-entries': () => jsonResponse(200, []),
    })
    renderApp('OWNER', '/orders/7')

    expect(await screen.findByRole('button', { name: 'Huỷ đơn' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Xoá hoá đơn' })).not.toBeInTheDocument()
  })

  it('Thùng rác hoá đơn: khôi phục, hết hạn thì báo (M28)', async () => {
    const deleted = {
      id: 7,
      invoiceCode: 'HD000007',
      licensePlate: '51A-000.00',
      customerName: null,
      amountDue: 1_500_000,
      completedAt: '2027-01-01T03:00:00Z',
      deletedAt: '2027-01-02T03:00:00Z',
      deletedByName: 'Quản Trị',
      restorableUntil: '2027-02-01T03:00:00Z',
    }
    let invoices = [deleted, { ...deleted, id: 8, invoiceCode: 'HD000008' }]
    fakeApi({
      'GET /api/car-wash/orders/trash': () => jsonResponse(200, invoices),
      'POST /api/car-wash/orders/7/restore': () => {
        invoices = invoices.slice(1)
        return noContentResponse()
      },
      'POST /api/car-wash/orders/8/restore': () => problemResponse(409, 'INVOICE_TRASH_EXPIRED'),
    })
    renderApp('ADMINISTRATOR', '/orders/trash')

    fireEvent.click(await screen.findByRole('button', { name: 'Khôi phục HD000008' }))
    expect(await screen.findByText(/đã xoá quá 30 ngày/)).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Khôi phục HD000007' }))

    expect(await screen.findByText('Đã khôi phục HD000007.')).toBeInTheDocument()
    await waitFor(() => {
      expect(screen.queryByRole('article', { name: 'HD000007' })).not.toBeInTheDocument()
    })
  })

  it('Huỷ và tạo lại mở đơn lưu tạm mới ở giỏ hàng', async () => {
    const recreated = orderDetail({ id: 9, orderCode: 'DH000009', lines: [savedLine] })
    fakeApi({
      'GET /api/car-wash/orders/7': () => jsonResponse(200, paidInvoice),
      'GET /api/car-wash/orders/7/fund-entries': () => jsonResponse(200, []),
      'POST /api/car-wash/orders/7/cancel-and-recreate': () => jsonResponse(200, recreated),
    })
    const router = renderApp('OWNER', '/orders/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Huỷ và tạo lại' }))
    const sheet = screen.getByRole('dialog', { name: 'Huỷ và tạo lại' })
    fireEvent.change(within(sheet).getByLabelText(/Lý do/), { target: { value: 'Sai giá' } })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Xác nhận huỷ' }))

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/orders/new/cart')
    })
    expect(await screen.findByRole('heading', { name: 'Đơn DH000009' })).toBeInTheDocument()
  })

  it('Nhân đôi đơn: đơn mới theo giá đang bán, bỏ hàng đã ngừng bán', async () => {
    const stopped = { ...savedLine, id: 82, productId: 999, productName: 'Hàng đã ngừng' }
    fakeApi({
      'GET /api/car-wash/orders/7': () =>
        jsonResponse(200, { ...paidInvoice, lines: [savedLine, stopped] }),
      'GET /api/car-wash/orders/7/fund-entries': () => jsonResponse(200, []),
      'GET /api/car-wash/sales/catalog': () =>
        jsonResponse(200, { categories: [], products: [{ ...carWash, id: 1, salePrice: 60_000 }] }),
    })
    const router = renderApp('OWNER', '/orders/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Nhân đôi đơn' }))

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/orders/new/cart')
    })
    expect(await screen.findByRole('heading', { name: 'Đơn mới' })).toBeInTheDocument()
    expect(screen.queryByText('Hàng đã ngừng')).not.toBeInTheDocument()
    await waitFor(async () => {
      const draft = await draftOrderStore.load(signedInUserId)
      expect(draft).toMatchObject({ saved: null, lines: [{ quantity: '2', unitPrice: 60_000 }] })
    })
  })

  it('Xem trước hoá đơn như khách sẽ thấy', async () => {
    fakeApi({
      'GET /api/car-wash/orders/7': () => jsonResponse(200, paidInvoice),
      'GET /api/car-wash/orders/7/fund-entries': () => jsonResponse(200, []),
    })
    renderApp('OWNER', '/orders/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Xem trước' }))

    const sheet = screen.getByRole('dialog', { name: 'Xem trước hoá đơn' })
    expect(within(sheet).getByText(/HD000007/)).toBeInTheDocument()
    expect(within(sheet).getByText('Rửa xe máy')).toBeInTheDocument()
    expect(within(sheet).getByRole('button', { name: 'Gửi cho khách' })).toBeEnabled()
  })

  it('Huỷ và tạo lại bắt sửa số lượng lẻ khi hàng hoá nay chỉ bán số nguyên', async () => {
    const fractionalLine = { ...savedLine, quantity: '5.5', allowsFractionalQuantity: false }
    const recreated = orderDetail({ id: 9, orderCode: 'DH000009', lines: [fractionalLine] })
    fakeApi({
      'GET /api/car-wash/orders/7': () => jsonResponse(200, paidInvoice),
      'GET /api/car-wash/orders/7/fund-entries': () => jsonResponse(200, []),
      'POST /api/car-wash/orders/7/cancel-and-recreate': () => jsonResponse(200, recreated),
    })
    renderApp('OWNER', '/orders/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Huỷ và tạo lại' }))
    const sheet = screen.getByRole('dialog', { name: 'Huỷ và tạo lại' })
    fireEvent.change(within(sheet).getByLabelText(/Lý do/), { target: { value: 'Sai giá' } })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Xác nhận huỷ' }))

    expect(
      await screen.findByText('Hàng hoá này chỉ bán số lượng nguyên. Bấm tên hàng để sửa.'),
    ).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Thanh toán' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Lưu tạm' })).toBeDisabled()
  })

  it('Huỷ và tạo lại báo trước khi máy đang có đơn khác chưa xong', async () => {
    await draftOrderStore.save({
      ...createDraftOrder(signedInUserId, 'client-other'),
      lines: [newLineOf(carWash, 'line-1')],
    })
    fakeApi({
      'GET /api/car-wash/orders/7': () => jsonResponse(200, paidInvoice),
      'GET /api/car-wash/orders/7/fund-entries': () => jsonResponse(200, []),
    })
    renderApp('OWNER', '/orders/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Huỷ và tạo lại' }))

    const sheet = screen.getByRole('dialog', { name: 'Huỷ và tạo lại' })
    expect(await within(sheet).findByText(/Đơn tạo lại sẽ thay đơn đó/)).toBeInTheDocument()
  })
})
