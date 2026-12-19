import { fireEvent, screen, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, jsonResponse } from '../../../test/fakeApi'
import { renderApp } from '../../../test/renderApp'
import type { AuditLogEntry } from './auditLogsApi'

const users = [
  {
    id: 1,
    username: 'chutiem',
    lastName: 'Nguyễn Thị',
    firstName: 'Lan',
    fullName: 'Nguyễn Thị Lan',
    role: 'OWNER',
    status: 'ACTIVE',
  },
  {
    id: 7,
    username: 'thungan',
    lastName: 'Trần',
    firstName: 'Bình',
    fullName: 'Trần Bình',
    role: 'OWNER',
    status: 'ACTIVE',
  },
]

const roleChange: AuditLogEntry = {
  id: 52,
  createdAt: '2026-12-05T06:46:00Z',
  actorType: 'USER',
  userFullName: 'Nguyễn Thị Lan',
  action: 'UPDATE_USER',
  entityType: 'users',
  entityId: 7,
  oldValues: { role: 'CASHIER' },
  newValues: { role: 'OWNER' },
}

const phoneAdded: AuditLogEntry = {
  id: 51,
  createdAt: '2026-12-05T02:00:00Z',
  actorType: 'USER',
  userFullName: 'Nguyễn Thị Lan',
  action: 'UPDATE_SHOP_SETTINGS',
  entityType: 'shop_settings',
  entityId: 1,
  oldValues: { phone: null },
  newValues: { phone: '0901 234 567' },
}

const adminReset: AuditLogEntry = {
  id: 3,
  createdAt: '2026-12-04T17:00:00Z',
  actorType: 'ADMIN',
  userFullName: null,
  action: 'RESET_PASSWORD',
  entityType: 'users',
  entityId: 1,
  oldValues: null,
  newValues: null,
}

const categoryMovedAndHidden: AuditLogEntry = {
  id: 60,
  createdAt: '2026-12-05T08:00:00Z',
  actorType: 'USER',
  userFullName: 'Nguyễn Thị Lan',
  action: 'UPDATE_CATEGORY',
  entityType: 'categories',
  entityId: 11,
  oldValues: { parentId: null, parentName: null, isHidden: false },
  newValues: { parentId: 1, parentName: 'Rửa xe', isHidden: true },
}

const loginThenLocked: readonly AuditLogEntry[] = [
  {
    id: 71,
    createdAt: '2026-12-05T08:05:00Z',
    actorType: 'SYSTEM',
    userFullName: null,
    action: 'TEMPORARILY_LOCK_USER',
    entityType: 'users',
    entityId: 2,
    oldValues: null,
    newValues: { lockedUntil: '2026-12-05T08:20:00Z' },
  },
  {
    id: 70,
    createdAt: '2026-12-05T08:00:00Z',
    actorType: 'USER',
    userFullName: 'Nguyễn Thị Lan',
    action: 'LOGIN',
    entityType: 'users',
    entityId: 2,
    oldValues: null,
    newValues: { deviceCode: 'TB000003', deviceName: 'Android, Chrome' },
  },
]

const productRepriced: AuditLogEntry = {
  id: 61,
  createdAt: '2026-12-05T08:00:00Z',
  actorType: 'USER',
  userFullName: 'Nguyễn Thị Lan',
  action: 'UPDATE_PRODUCT',
  entityType: 'products',
  entityId: 5,
  oldValues: { salePrice: 280000, discountType: null, discountPercent: null, costPrice: 185000.5 },
  newValues: {
    salePrice: 290000,
    discountType: 'PERCENT',
    discountPercent: 10.5,
    costPrice: 190000,
  },
}

const page = (items: readonly AuditLogEntry[], nextBefore: number | null) => () =>
  jsonResponse(200, { items, nextBefore })

afterEach(() => {
  vi.unstubAllGlobals()
})

// M20, Nhật ký (F36, T31)
describe('AuditLogsPage', () => {
  it('hiện giờ Việt Nam, việc, người làm và "cũ → mới" bằng chữ', async () => {
    fakeApi({
      'GET /api/users': () => jsonResponse(200, users),
      'GET /api/audit-logs': page([roleChange, phoneAdded], null),
    })
    renderApp('SUPER_ADMIN', '/settings/audit-logs')

    const [roleCard, phoneCard] = await screen.findAllByRole('article')
    if (!roleCard || !phoneCard) {
      throw new Error('Cần đủ hai dòng nhật ký')
    }
    expect(roleCard).toHaveTextContent('05/12/2026 13:46')
    expect(roleCard).toHaveTextContent('Sửa người dùng · Nguyễn Thị Lan')
    expect(await within(roleCard).findByText('Người dùng: Trần Bình')).toBeInTheDocument()
    expect(roleCard).toHaveTextContent('Vai trò: Thu ngân → Chủ tiệm')
    expect(phoneCard).toHaveTextContent('Số điện thoại: (trống) → 0901 234 567')
  })

  // M10: danh mục cha trống nghĩa là danh mục cấp 1; ẩn, hiện ghi bằng chữ
  it('việc với danh mục ghi tên danh mục cha và trạng thái bằng chữ', async () => {
    fakeApi({
      'GET /api/users': () => jsonResponse(200, users),
      'GET /api/audit-logs': page([categoryMovedAndHidden], null),
    })
    renderApp('SUPER_ADMIN', '/settings/audit-logs')

    const card = await screen.findByRole('article')
    expect(card).toHaveTextContent('Sửa danh mục · Nguyễn Thị Lan')
    expect(card).toHaveTextContent('Danh mục cha: Không có, là danh mục cấp 1 → Rửa xe')
    expect(card).toHaveTextContent('Trạng thái: Đang hiện → Đã ẩn')
  })

  it('việc hàng hoá hiện tiền, phần trăm, trạng thái bằng chữ (M11)', async () => {
    fakeApi({
      'GET /api/users': () => jsonResponse(200, users),
      'GET /api/audit-logs': page([productRepriced], null),
    })
    renderApp('SUPER_ADMIN', '/settings/audit-logs')

    const card = await screen.findByRole('article')
    expect(card).toHaveTextContent('Sửa hàng hoá · Nguyễn Thị Lan')
    expect(card).toHaveTextContent('Giá bán: 280.000đ → 290.000đ')
    expect(card).toHaveTextContent('Kiểu giảm: Không giảm → %')
    expect(card).toHaveTextContent('Giảm %: Không có → 10,5%')
    expect(card).toHaveTextContent('Giá vốn: 185.000,5đ → 190.000đ')
  })

  it('phiếu kho hiện chữ, đếm dòng hàng, không hiện mã nội bộ hay JSON (M24, mục 11.5)', async () => {
    const stockPurchase: AuditLogEntry = {
      id: 80,
      createdAt: '2026-12-07T16:08:00Z',
      actorType: 'USER',
      userFullName: 'Nguyễn Thị Lan',
      action: 'CREATE_STOCK_DOCUMENT',
      entityType: 'stock_documents',
      entityId: 3,
      oldValues: null,
      newValues: {
        code: 'NK000001',
        kind: 'PURCHASE',
        totalAmount: 3090000,
        fundId: 1,
        lines: [
          { productId: 17, quantity: '10', bookQuantity: null, unitPrice: 95000 },
          { productId: 19, quantity: '4', bookQuantity: null, unitPrice: 540000 },
        ],
      },
    }
    fakeApi({
      'GET /api/users': () => jsonResponse(200, users),
      'GET /api/audit-logs': page([stockPurchase], null),
    })
    renderApp('SUPER_ADMIN', '/settings/audit-logs')

    const card = await screen.findByRole('article')
    expect(card).toHaveTextContent('Tạo phiếu kho · Nguyễn Thị Lan')
    expect(card).toHaveTextContent('Loại phiếu: Nhập hàng')
    expect(card).toHaveTextContent('Tổng tiền: 3.090.000đ')
    expect(card).toHaveTextContent('Hàng: 2 dòng hàng')
    expect(card).not.toHaveTextContent('fundId')
    expect(card).not.toHaveTextContent('productId')
  })

  it('đăng nhập ghi máy; khoá tạm ghi giờ hết khoá, người làm là hệ thống (mục 11.5)', async () => {
    fakeApi({
      'GET /api/users': () => jsonResponse(200, users),
      'GET /api/audit-logs': page(loginThenLocked, null),
    })
    renderApp('SUPER_ADMIN', '/settings/audit-logs')

    const [locked, login] = await screen.findAllByRole('article')
    expect(locked).toHaveTextContent('Khoá tạm vì sai mật khẩu 5 lần · Hệ thống')
    expect(locked).toHaveTextContent('Khoá đến: 05/12/2026 15:20')
    expect(login).toHaveTextContent('Đăng nhập · Nguyễn Thị Lan')
    expect(login).toHaveTextContent('Máy: Android, Chrome')
    expect(login).toHaveTextContent('Mã máy: TB000003')
  })

  it('việc của admin trên máy chủ ghi là Quản trị máy chủ', async () => {
    fakeApi({
      'GET /api/users': () => jsonResponse(200, users),
      'GET /api/audit-logs': page([adminReset], null),
    })
    renderApp('SUPER_ADMIN', '/settings/audit-logs')

    expect(await screen.findByRole('article')).toHaveTextContent(
      'Đặt lại mật khẩu · Quản trị máy chủ',
    )
  })

  it('Xem thêm lấy tiếp dưới dòng cuối, không lấy lại trang đầu', async () => {
    const fetchMock = fakeApi({
      'GET /api/users': () => jsonResponse(200, users),
      'GET /api/audit-logs': page([roleChange, phoneAdded], 51),
      'GET /api/audit-logs?before=51': page([adminReset], null),
    })
    renderApp('SUPER_ADMIN', '/settings/audit-logs')

    fireEvent.click(await screen.findByRole('button', { name: 'Xem thêm' }))

    await vi.waitFor(() => {
      expect(screen.getAllByRole('article')).toHaveLength(3)
    })
    expect(screen.queryByRole('button', { name: 'Xem thêm' })).not.toBeInTheDocument()
    const firstPageCalls = fetchMock.mock.calls.filter(([path]) => path === '/api/audit-logs')
    expect(firstPageCalls).toHaveLength(1)
  })

  it('lọc theo ngày và người thì gửi đúng tham số', async () => {
    fakeApi({
      'GET /api/users': () => jsonResponse(200, users),
      'GET /api/audit-logs': page([roleChange], null),
      'GET /api/audit-logs?from=2026-12-05&to=2026-12-05&userId=7': page([], null),
    })
    renderApp('SUPER_ADMIN', '/settings/audit-logs')
    await screen.findByRole('article')
    await screen.findByRole('option', { name: 'Trần Bình' })

    fireEvent.change(screen.getByLabelText('Từ ngày'), { target: { value: '2026-12-05' } })
    fireEvent.change(screen.getByLabelText('Đến ngày'), { target: { value: '2026-12-05' } })
    fireEvent.change(screen.getByLabelText('Người'), { target: { value: '7' } })

    expect(
      await screen.findByText('Không có dòng nhật ký nào trong khoảng này.'),
    ).toBeInTheDocument()
  })

  it('tìm không dấu: gửi chữ tìm kèm mã các việc có tên khớp', async () => {
    fakeApi({
      'GET /api/users': () => jsonResponse(200, users),
      'GET /api/audit-logs': page([roleChange], null),
      'GET /api/audit-logs?search=huy+hoa+don&action=CANCEL_INVOICE&action=CANCEL_BILL': page(
        [],
        null,
      ),
    })
    renderApp('SUPER_ADMIN', '/settings/audit-logs')
    await screen.findByRole('article')

    fireEvent.change(screen.getByRole('searchbox', { name: /Tìm việc/ }), {
      target: { value: ' huy hoa don ' },
    })

    expect(
      await screen.findByText('Không tìm thấy "huy hoa don" trong khoảng này.'),
    ).toBeInTheDocument()
  })

  it('ngày bắt đầu sau ngày kết thúc thì báo, không gọi máy chủ', async () => {
    const fetchMock = fakeApi({
      'GET /api/users': () => jsonResponse(200, users),
      'GET /api/audit-logs': page([roleChange], null),
    })
    renderApp('SUPER_ADMIN', '/settings/audit-logs')
    await screen.findByRole('article')
    const callsBefore = fetchMock.mock.calls.length

    fireEvent.change(screen.getByLabelText('Từ ngày'), { target: { value: '2026-12-06' } })
    fireEvent.change(screen.getByLabelText('Đến ngày'), { target: { value: '2026-12-05' } })

    expect(screen.getByRole('alert')).toHaveTextContent(
      'Ngày bắt đầu phải trước hoặc bằng ngày kết thúc',
    )
    expect(screen.queryByRole('article')).not.toBeInTheDocument()
    expect(fetchMock.mock.calls.length).toBe(callsBefore + 1)
  })
})
