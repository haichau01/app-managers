import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { deletionImpact, trashItem } from '../../../shared/trash/trashTestData'
import { fakeApi, jsonResponse, noContentResponse, sentBody } from '../../../test/fakeApi'
import { renderApp } from '../../../test/renderApp'
import { orderDetail } from '../sales/salesTestData'

const trashPath = '/api/car-wash/trash'
const invoiceImpactPath = `GET ${trashPath}/deletion-impact?kind=INVOICE&entityId=7`
const invoice = orderDetail({
  status: 'COMPLETED',
  invoiceCode: 'HD000007',
  completedAt: '2027-01-01T03:00:00Z',
})
const invoiceApi = {
  'GET /api/car-wash/orders/7': () => jsonResponse(200, invoice),
  'GET /api/car-wash/orders/7/fund-entries': () => jsonResponse(200, []),
}

afterEach(() => {
  vi.unstubAllGlobals()
})

// F54, mục 4.12
describe('xoá ở rửa xe', () => {
  it('hiện ảnh hưởng trước, gõ lại mã mới xoá, xong thì về danh sách', async () => {
    const fetchMock = fakeApi({
      ...invoiceApi,
      [invoiceImpactPath]: () =>
        jsonResponse(
          200,
          deletionImpact({
            rows: [
              { type: 'orders', count: 1 },
              { type: 'fund_entries', count: 2 },
            ],
            funds: [{ name: 'Tiền mặt', before: 300_000, after: -200_000 }],
            revenue: { change: -1_500_000, fromMonth: '2026-12', toMonth: '2027-01' },
            debt: { name: '', before: 400_000, after: 0 },
            stock: [{ name: 'Nhớt', before: '24.5', after: '30' }],
          }),
        ),
      [`POST ${trashPath}`]: noContentResponse,
    })
    const router = renderApp('ADMINISTRATOR', '/orders/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Xoá hoá đơn' }))
    const sheet = await screen.findByRole('dialog', { name: 'Xoá hoá đơn' })
    expect(await within(sheet).findByText(/1 hoá đơn, đơn hàng, 2 phiếu/)).toBeInTheDocument()
    expect(sheet).toHaveTextContent('Tiền mặt: 300.000đ → −200.000đ (âm)')
    expect(sheet).toHaveTextContent('Doanh thu giảm 1.500.000đ, từ tháng 12/2026 đến 01/2027')
    expect(sheet).toHaveTextContent('Khách còn nợ: 400.000đ → 0đ')
    expect(sheet).toHaveTextContent('Tồn Nhớt: 24,5 → 30')
    fireEvent.change(within(sheet).getByLabelText('Gõ HD000007 để xác nhận'), {
      target: { value: 'HD000007' },
    })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Xoá hoá đơn' }))

    expect(await screen.findByText('Đã chuyển HD000007 vào Thùng rác.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/orders')
    expect(sentBody(fetchMock, 'POST', trashPath)).toEqual({
      kind: 'INVOICE',
      entityId: 7,
      confirmedName: 'HD000007',
      fingerprint: 'dấu-1',
    })
  })

  it('dữ liệu vừa đổi: báo, tính lại và hiện số mới', async () => {
    let cashAfter = 100_000
    fakeApi({
      ...invoiceApi,
      [invoiceImpactPath]: () =>
        jsonResponse(
          200,
          deletionImpact({ funds: [{ name: 'Tiền mặt', before: 500_000, after: cashAfter }] }),
        ),
      [`POST ${trashPath}`]: () => {
        cashAfter = 50_000
        return jsonResponse(409, { code: 'IMPACT_CHANGED' })
      },
    })
    renderApp('ADMINISTRATOR', '/orders/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Xoá hoá đơn' }))
    const sheet = await screen.findByRole('dialog', { name: 'Xoá hoá đơn' })
    fireEvent.click(await within(sheet).findByRole('button', { name: 'Xoá hoá đơn' }))

    expect(await within(sheet).findByText(/Dữ liệu vừa thay đổi/)).toBeInTheDocument()
    await waitFor(() => {
      expect(sheet).toHaveTextContent('Tiền mặt: 500.000đ → 50.000đ')
    })
  })

  it('chưa xoá được thì nói lý do của máy chủ, không có nút xoá', async () => {
    const reason = 'Phiếu thu nợ TN000003 trả chung cho hoá đơn khác. Xoá hoặc huỷ phiếu đó trước.'
    fakeApi({
      ...invoiceApi,
      [invoiceImpactPath]: () => jsonResponse(409, { code: 'NOT_DELETABLE', reason }),
    })
    renderApp('ADMINISTRATOR', '/orders/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Xoá hoá đơn' }))

    const sheet = await screen.findByRole('dialog', { name: 'Xoá hoá đơn' })
    expect(await within(sheet).findByText(reason)).toBeInTheDocument()
    expect(within(sheet).queryByRole('button', { name: 'Xoá hoá đơn' })).not.toBeInTheDocument()
  })

  it('chủ tiệm không thấy nút xoá hoá đơn (bảng 2.2)', async () => {
    fakeApi(invoiceApi)
    renderApp('OWNER', '/orders/7')

    expect(await screen.findByRole('button', { name: 'Huỷ đơn' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Xoá hoá đơn' })).not.toBeInTheDocument()
  })

  it('mục chưa dùng lần nào thì không phải gõ lại tên', async () => {
    fakeApi({
      'GET /api/car-wash/expense-types': () =>
        jsonResponse(200, [{ id: 4, name: 'Tiền điện', isActive: true }]),
      [`GET ${trashPath}/deletion-impact?kind=EXPENSE_TYPE&entityId=4`]: () =>
        jsonResponse(200, deletionImpact({ name: 'Tiền điện', isUsed: false })),
      [`POST ${trashPath}`]: noContentResponse,
    })
    renderApp('OWNER', '/settings/expense-types')

    fireEvent.click(await screen.findByRole('button', { name: 'Xoá Tiền điện' }))
    const sheet = await screen.findByRole('dialog', { name: 'Xoá Tiền điện' })
    fireEvent.click(await within(sheet).findByRole('button', { name: 'Xoá' }))

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
    expect(within(sheet).queryByLabelText(/để xác nhận/)).not.toBeInTheDocument()
  })
})

// M28
describe('Thùng rác rửa xe', () => {
  it('lọc theo loại, khôi phục, xoá hẳn phải gõ tên, khôi phục tài khoản', async () => {
    let items = [trashItem(), trashItem({ id: 4, kind: 'PRODUCT', name: 'Nhớt' })]
    const purge = vi.fn(noContentResponse)
    const deletedUser = {
      id: 9,
      username: 'thungan1',
      fullName: 'Trần Lan',
      role: 'CASHIER',
      deletedAt: '2027-01-02T03:00:00Z',
      deletedByName: 'Quản Trị',
      restorableUntil: '2027-02-01T03:00:00Z',
    }
    fakeApi({
      [`GET ${trashPath}`]: () => jsonResponse(200, items),
      'GET /api/users/trash': () =>
        jsonResponse(200, [
          deletedUser,
          { ...deletedUser, id: 10, username: 'quanly', role: 'PROPERTY_MANAGER' },
        ]),
      'POST /api/users/9/restore': noContentResponse,
      [`GET ${trashPath}/3/restore-impact`]: () =>
        jsonResponse(
          200,
          deletionImpact({ funds: [{ name: 'Tiền mặt', before: 0, after: 500_000 }] }),
        ),
      [`POST ${trashPath}/3/restore`]: () => {
        items = items.slice(1)
        return noContentResponse()
      },
      [`DELETE ${trashPath}/4?confirmedName=${encodeURIComponent('Nhớt')}`]: purge,
    })
    renderApp('ADMINISTRATOR', '/trash')

    fireEvent.click(await screen.findByRole('button', { name: 'Hoá đơn' }))
    expect(screen.queryByRole('article', { name: 'Hàng hoá Nhớt' })).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Khôi phục Hoá đơn HD000007' }))
    const sheet = await screen.findByRole('dialog', { name: 'Khôi phục Hoá đơn HD000007' })
    expect(await within(sheet).findByText(/Tiền mặt: 0đ/)).toBeInTheDocument()
    fireEvent.click(within(sheet).getByRole('button', { name: 'Khôi phục' }))
    expect(await screen.findByText('Đã khôi phục Hoá đơn HD000007.')).toBeInTheDocument()

    // Hết loại đang lọc thì hiện lại mọi mục
    const product = await screen.findByRole('article', { name: 'Hàng hoá Nhớt' })
    fireEvent.click(within(product).getByRole('button', { name: 'Xoá hẳn' }))
    fireEvent.change(within(product).getByLabelText('Gõ Nhớt để xác nhận'), {
      target: { value: 'Nhớt' },
    })
    fireEvent.click(within(product).getByRole('button', { name: 'Xoá hẳn' }))
    expect(await screen.findByText('Đã xoá hẳn Hàng hoá Nhớt.')).toBeInTheDocument()
    expect(purge).toHaveBeenCalledTimes(1)

    expect(screen.queryByRole('article', { name: 'Tài khoản quanly' })).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Khôi phục tài khoản thungan1' }))
    expect(await screen.findByText('Đã khôi phục tài khoản thungan1.')).toBeInTheDocument()
  })
})
