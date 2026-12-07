import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, jsonResponse, problemResponse, sentBody } from '../../../test/fakeApi'
import { renderApp } from '../../../test/renderApp'
import type { CustomerDetail, CustomerSummary } from './customersApi'

const lan: CustomerSummary = {
  id: 5,
  name: 'Chị Lan',
  phone: '0901234567',
  licensePlate: '51A-123.45',
  canOweDebt: true,
  isActive: true,
  remainingDebt: 0,
  oldestDebtAt: null,
}
const walkIn: CustomerSummary = {
  id: 6,
  name: 'Anh Minh',
  phone: null,
  licensePlate: null,
  canOweDebt: false,
  isActive: true,
  remainingDebt: 0,
  oldestDebtAt: null,
}

function detailOf(customer: CustomerSummary): CustomerDetail {
  return { ...customer, owedInvoices: [], debtReceipts: [] }
}

function customerPage(items: readonly CustomerSummary[]) {
  return { items, totalCount: items.length, page: 1, pageSize: 50, totalDebt: null }
}

afterEach(() => {
  vi.unstubAllGlobals()
})

// M21 phần không nợ (F40)
describe('khách hàng', () => {
  it('danh sách hiện số điện thoại, biển số và nhãn Được nợ', async () => {
    fakeApi({ 'GET /api/car-wash/customers': () => jsonResponse(200, customerPage([lan, walkIn])) })
    renderApp('CASHIER', '/customers')

    expect(await screen.findByText('Chị Lan')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Chị Lan/ })).toHaveTextContent(
      '0901234567 · 51A-123.45',
    )
    expect(screen.getByText('Được nợ')).toBeInTheDocument()
  })

  it('máy tính: thanh chuyển trang thay cho Xem thêm, bấm Sau thì tải trang 2', async () => {
    vi.stubGlobal('innerWidth', 1400)
    fakeApi({
      'GET /api/car-wash/customers': () =>
        jsonResponse(200, { ...customerPage([lan]), totalCount: 120 }),
      'GET /api/car-wash/customers?page=2': () =>
        jsonResponse(200, { ...customerPage([walkIn]), totalCount: 120, page: 2 }),
    })
    renderApp('CASHIER', '/customers')

    expect(await screen.findByText('Chị Lan')).toBeInTheDocument()
    expect(screen.getByText(/Đang xem/)).toHaveTextContent('Đang xem 1–50 trong 120 khách')
    expect(screen.queryByRole('button', { name: 'Xem thêm' })).not.toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Sau' }))

    expect(await screen.findByText('Anh Minh')).toBeInTheDocument()
    expect(screen.queryByText('Chị Lan')).not.toBeInTheDocument()
  })

  it('thêm khách: kiểm tra số điện thoại, gửi số đã bỏ dấu và biển số viết hoa', async () => {
    const fetchMock = fakeApi({
      'GET /api/car-wash/customers': () => jsonResponse(200, customerPage([])),
      'POST /api/car-wash/customers': () => jsonResponse(201, { id: 7 }),
      'GET /api/car-wash/customers/7': () =>
        jsonResponse(200, detailOf({ ...walkIn, id: 7, name: 'Chị Hoa' })),
    })
    const router = renderApp('CASHIER', '/customers')

    fireEvent.click(await screen.findByRole('button', { name: '+ Thêm khách' }))
    const sheet = screen.getByRole('dialog', { name: 'Thêm khách' })
    fireEvent.change(within(sheet).getByLabelText(/Tên khách/), { target: { value: 'Chị Hoa' } })
    fireEvent.change(within(sheet).getByLabelText('Số điện thoại'), { target: { value: '0901' } })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Lưu' }))
    expect(within(sheet).getByText('Số điện thoại gồm 9–11 chữ số')).toBeInTheDocument()

    fireEvent.change(within(sheet).getByLabelText('Số điện thoại'), {
      target: { value: '090 123.45-67' },
    })
    fireEvent.change(within(sheet).getByLabelText('Biển số'), { target: { value: '51a-999.99' } })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Lưu' }))

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/customers/7')
    })
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/customers')).toEqual({
      name: 'Chị Hoa',
      phone: '0901234567',
      licensePlate: '51A-999.99',
    })
  })

  it('thu ngân sửa được khách nhưng không có nút cho phép nợ, ngừng dùng', async () => {
    fakeApi({ 'GET /api/car-wash/customers/5': () => jsonResponse(200, detailOf(lan)) })
    renderApp('CASHIER', '/customers/5')

    expect(await screen.findByRole('button', { name: 'Sửa' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Không cho nợ nữa' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Ngừng dùng' })).not.toBeInTheDocument()
  })

  // Ngừng dùng là việc nguy hiểm: hỏi lại trước khi gửi (8.3, C17)
  it('Ngừng dùng hỏi lại, đồng ý mới gửi', async () => {
    const fetchMock = fakeApi({
      'GET /api/car-wash/customers/5': () => jsonResponse(200, detailOf(lan)),
      'POST /api/car-wash/customers/5/deactivate': () => new Response(null, { status: 204 }),
    })
    renderApp('OWNER', '/customers/5')

    fireEvent.click(await screen.findByRole('button', { name: 'Ngừng dùng' }))
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/customers/5/deactivate')).toBeUndefined()
    fireEvent.click(screen.getByRole('button', { name: 'Đồng ý ngừng dùng' }))

    await waitFor(() => {
      expect(sentBody(fetchMock, 'POST', '/api/car-wash/customers/5/deactivate')).toEqual({})
    })
  })

  it('cho phép nợ khách chưa có số điện thoại, biển số thì báo lỗi máy chủ', async () => {
    fakeApi({
      'GET /api/car-wash/customers/6': () => jsonResponse(200, detailOf(walkIn)),
      'POST /api/car-wash/customers/6/allow-debt': () =>
        problemResponse(400, 'DEBTOR_NOT_IDENTIFIABLE'),
    })
    renderApp('OWNER', '/customers/6')

    fireEvent.click(await screen.findByRole('button', { name: 'Cho phép nợ' }))

    expect(
      await screen.findByText(
        'Khách được phép nợ phải có số điện thoại hoặc biển số, để tìm lại được',
      ),
    ).toBeInTheDocument()
  })
})
