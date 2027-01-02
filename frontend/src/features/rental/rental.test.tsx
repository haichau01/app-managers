import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { vietnamDateOf } from '../../shared/format/dateTime'
import { presetPeriod } from '../../shared/period/period'
import {
  fakeApi,
  jsonResponse,
  noContentResponse,
  problemResponse,
  sentBody,
} from '../../test/fakeApi'
import { renderApp } from '../../test/renderApp'

const blockA = { id: 1, code: 'KA', name: 'Khu A', underMaintenanceSince: null }
const blockB = { id: 2, code: 'KB', name: 'Khu B', underMaintenanceSince: null }
const maintainedA = { ...blockA, underMaintenanceSince: '2026-12-12T01:00:00Z' }

const managerAccess = { isSuperAdmin: false, properties: [blockA] }
const superAdminAccess = { isSuperAdmin: true, properties: [blockA, blockB] }

const rooms = [
  {
    id: 11,
    code: '101',
    floorOrWing: 'Tầng 1',
    rent: 3000000,
    maxOccupants: 3,
    status: 'OCCUPIED',
    lease: null,
    currentLease: null,
    pastLeases: [],
  },
  {
    id: 12,
    code: '102',
    floorOrWing: null,
    rent: 2500000,
    maxOccupants: 2,
    status: 'VACANT',
    lease: null,
    currentLease: null,
    pastLeases: [],
  },
]

const settingsOfA = {
  ...blockA,
  address: null,
  electricityPrice: 3500,
  waterPricing: 'PER_PERSON',
  waterPrice: 100000,
  billingDay: 25,
}

const summaryOfA = {
  ...blockA,
  address: '12 Lê Lợi',
  roomCount: 2,
  occupiedRoomCount: 1,
  managerNames: ['Trần Hoa'],
}

const propertyManager = {
  userId: 7,
  username: 'hoa.tran',
  lastName: 'Trần',
  firstName: 'Hoa',
  fullName: 'Trần Hoa',
  role: 'PROPERTY_MANAGER',
  status: 'ACTIVE',
  propertyId: 1,
  propertyName: 'Khu A',
}
const assignedOwner = {
  ...propertyManager,
  userId: 8,
  username: 'binh.le',
  firstName: 'Bình',
  fullName: 'Lê Bình',
  role: 'OWNER',
}

function type(label: RegExp | string, value: string) {
  fireEvent.change(screen.getByLabelText(label), { target: { value } })
}

/** Nhật ký mở ra là 7 ngày qua. */
function lastWeek(): string {
  const { from, to } = presetPeriod('LAST_7_DAYS', vietnamDateOf(new Date()))
  return `from=${from}&to=${to}`
}

/** Bật bố cục máy tính; mặc định của test là điện thoại. */
function showDesktopLayout() {
  vi.stubGlobal('matchMedia', () => Object.assign(new EventTarget(), { matches: true }))
}

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('vào phòng trọ', () => {
  it('quản lý khu mở app là vào thẳng tổng quan của khu mình, không có đường sang rửa xe (PNT09)', async () => {
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, managerAccess),
    })

    const router = renderApp('PROPERTY_MANAGER', '/orders')

    expect(await screen.findByRole('heading', { name: 'Tổng quan' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/rental/properties/1/overview')
    expect(screen.queryByRole('link', { name: 'Rửa xe' })).not.toBeInTheDocument()
    expect(screen.queryByLabelText('Nhà trọ đang xem')).not.toBeInTheDocument()
  })

  it('phòng đang nợ hiện số nợ, lọc được (PF06)', async () => {
    const lease = {
      mainTenantName: 'Phạm Văn Tùng',
      occupantCount: 1,
      vehicleCount: 0,
      startDate: '2026-01-01',
      debtAmount: 1187500,
    }
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, managerAccess),
      'GET /api/rental/properties/1/rooms': () =>
        jsonResponse(200, [{ ...rooms[0], lease }, rooms[1]]),
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/rooms')

    expect(await screen.findByText('Nợ 1.187.500đ')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Còn nợ 1' }))
    expect(screen.getByRole('link', { name: /^Phòng ?101/ })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: /^Phòng ?102/ })).not.toBeInTheDocument()
  })

  it('mở đường dẫn của khu không được giao thì báo không tìm thấy, không gọi API của khu đó (PNT09)', async () => {
    const fetchMock = fakeApi({ 'GET /api/rental/access': () => jsonResponse(200, managerAccess) })

    renderApp('PROPERTY_MANAGER', '/rental/properties/2/rooms')

    expect(
      await screen.findByRole('heading', { name: 'Không tìm thấy nhà trọ này' }),
    ).toBeInTheDocument()
    expect(fetchMock.mock.calls.map(([input]) => input)).not.toContain(
      '/api/rental/properties/2/rooms',
    )
  })

  it('quản lý khu mở trang quản trị phòng trọ thì báo không có quyền', async () => {
    fakeApi({ 'GET /api/rental/access': () => jsonResponse(200, managerAccess) })

    renderApp('PROPERTY_MANAGER', '/rental/admin')

    expect(await screen.findByRole('heading', { name: 'Không có quyền' })).toBeInTheDocument()
  })

  it('quản lý khu đổi được mật khẩu trong khung phòng trọ', async () => {
    fakeApi({ 'GET /api/rental/access': () => jsonResponse(200, managerAccess) })

    renderApp('PROPERTY_MANAGER', '/account/password')

    expect(screen.getByRole('heading', { name: 'Đổi mật khẩu' })).toBeInTheDocument()
    const menu = screen.getByRole('navigation', { name: 'Menu dưới' })
    expect(await within(menu).findByRole('link', { name: 'Phòng' })).toBeInTheDocument()
  })

  it('cấp cao nhất đổi khu ở ô chọn', async () => {
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'GET /api/rental/properties/1/rooms': () => jsonResponse(200, rooms),
      'GET /api/rental/properties/2/rooms': () => jsonResponse(200, []),
    })

    const router = renderApp('SUPER_ADMIN', '/rental/properties/1/rooms')
    await screen.findByRole('link', { name: /^Phòng ?101/ })
    const pageHeader = screen.getByRole('main')
    fireEvent.change(within(pageHeader).getByLabelText('Nhà trọ đang xem'), {
      target: { value: '2' },
    })

    expect(await screen.findByText('Chưa có phòng nào')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/rental/properties/2/rooms')
  })
})

describe('nút chuyển giữa rửa xe và phòng trọ (17.7)', () => {
  it('chủ tiệm được giao khu thấy ở menu ngang và trang Thêm', async () => {
    fakeApi({ 'GET /api/rental/access': () => jsonResponse(200, managerAccess) })

    renderApp('OWNER', '/more')

    const menu = screen.getByRole('navigation', { name: 'Menu ngang' })
    fireEvent.click(
      await within(menu).findByRole('button', { name: 'Đang ở phần Rửa xe. Đổi sang Nhà trọ' }),
    )
    // Dải nút đầu trang điện thoại, menu ngang, danh sách của trang Thêm
    expect(screen.getAllByRole('link', { name: 'Nhà trọ' })).toHaveLength(3)
  })

  it('ở phòng trọ cùng kiểu nút, dẫn về rửa xe', async () => {
    fakeApi({ 'GET /api/rental/access': () => jsonResponse(200, managerAccess) })

    renderApp('OWNER', '/rental/more')

    const menu = screen.getByRole('navigation', { name: 'Menu ngang' })
    fireEvent.click(
      within(menu).getByRole('button', { name: 'Đang ở phần Nhà trọ. Đổi sang Rửa xe' }),
    )
    expect(within(menu).getByRole('link', { name: 'Rửa xe' })).toHaveAttribute('href', '/')
    // Chờ quyền phòng trọ tải xong để không cập nhật sau khi test kết thúc
    expect(await within(menu).findByRole('link', { name: 'Báo cáo' })).toBeInTheDocument()
  })

  it('chủ tiệm chưa được giao khu thì không thấy', async () => {
    const access = vi.fn(() => jsonResponse(200, { isSuperAdmin: false, properties: [] }))
    fakeApi({ 'GET /api/rental/access': access })

    renderApp('OWNER', '/more')

    await waitFor(() => {
      expect(access).toHaveBeenCalled()
    })
    expect(screen.queryByRole('link', { name: 'Nhà trọ' })).not.toBeInTheDocument()
  })

  it('thu ngân không hỏi quyền phòng trọ và không mở được', () => {
    const access = vi.fn(() => jsonResponse(200, managerAccess))
    fakeApi({ 'GET /api/rental/access': access })

    renderApp('CASHIER', '/rental')

    expect(screen.getByRole('heading', { name: 'Không tìm thấy trang' })).toBeInTheDocument()
    expect(access).not.toHaveBeenCalled()
  })
})

describe('phòng (PF01)', () => {
  it('lọc phòng theo trạng thái, nút lọc có số phòng', async () => {
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, managerAccess),
      'GET /api/rental/properties/1/rooms': () => jsonResponse(200, rooms),
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/rooms')

    fireEvent.click(await screen.findByRole('button', { name: 'Trống 1' }))

    expect(screen.getByRole('link', { name: /^Phòng ?102/ })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: /^Phòng ?101/ })).not.toBeInTheDocument()
  })

  it('thêm phòng gửi tiền dạng số rồi về danh sách', async () => {
    const fetchMock = fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, managerAccess),
      'GET /api/rental/properties/1/rooms': () => jsonResponse(200, rooms),
      'POST /api/rental/properties/1/rooms': () => jsonResponse(201, { id: 13 }),
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/rooms/new')
    await screen.findByLabelText(/Mã phòng/)

    type(/Mã phòng/, '103')
    type(/Tầng hoặc dãy/, 'Tầng 1')
    type(/Giá thuê/, '3.200.000')
    type(/Số người tối đa/, '2')
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phòng' }))

    expect(await screen.findByText('Đã thêm phòng.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', '/api/rental/properties/1/rooms')).toEqual({
      code: '103',
      floorOrWing: 'Tầng 1',
      rent: 3200000,
      maxOccupants: 2,
      isUnderRepair: false,
    })
  })

  it('trùng mã phòng thì báo dưới ô mã phòng', async () => {
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, managerAccess),
      'GET /api/rental/properties/1/rooms/12': () => jsonResponse(200, rooms[1]),
      'PUT /api/rental/properties/1/rooms/12': () => problemResponse(409, 'ROOM_CODE_TAKEN'),
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/rooms/12/edit')
    await screen.findByLabelText(/Mã phòng/)

    fireEvent.click(screen.getByRole('button', { name: 'Lưu phòng' }))

    await waitFor(() => {
      expect(screen.getByLabelText(/Mã phòng/)).toHaveAccessibleDescription(
        /Đã có phòng dùng mã này/,
      )
    })
  })

  it('phòng đang thuê không có ô đổi sang đang sửa', async () => {
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, managerAccess),
      'GET /api/rental/properties/1/rooms/11': () => jsonResponse(200, rooms[0]),
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/rooms/11/edit')

    expect(await screen.findByText(/Trạng thái: Đang thuê/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Đang sửa' })).not.toBeInTheDocument()
  })
})

describe('khu đang bảo trì (PF21)', () => {
  it('quản lý khu vẫn xem được, không có nút thêm và nút lưu bị khoá', async () => {
    fakeApi({
      'GET /api/rental/access': () =>
        jsonResponse(200, { isSuperAdmin: false, properties: [maintainedA] }),
      'GET /api/rental/properties/1/rooms': () => jsonResponse(200, rooms),
      'GET /api/rental/properties/1/rooms/12': () => jsonResponse(200, rooms[1]),
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/rooms')

    fireEvent.click(await screen.findByRole('link', { name: /^Phòng ?102/ }))

    fireEvent.click(await screen.findByRole('link', { name: /^Sửa ?phòng$/ }))
    expect(screen.queryByRole('link', { name: 'Tạo hợp đồng' })).not.toBeInTheDocument()

    expect(await screen.findByRole('button', { name: 'Lưu phòng' })).toBeDisabled()
    expect(screen.getByText(/Nhà trọ đang bảo trì từ/)).toBeInTheDocument()
  })

  it('cấp cao nhất vẫn ghi được', async () => {
    fakeApi({
      'GET /api/rental/access': () =>
        jsonResponse(200, { isSuperAdmin: true, properties: [maintainedA] }),
      'GET /api/rental/properties/1/rooms': () => jsonResponse(200, rooms),
    })
    renderApp('SUPER_ADMIN', '/rental/properties/1/rooms')

    expect(await screen.findByRole('link', { name: 'Thêm phòng' })).toBeInTheDocument()
  })

  it('cấp cao nhất xoá ảnh CCCD của khách không còn ở phòng nào', async () => {
    const tenant = {
      id: 5,
      fullName: 'Đỗ Thị Mai',
      phone: null,
      hasIdNumber: true,
      hasFrontPhoto: true,
      hasBackPhoto: false,
      currentRoomCode: null,
    }
    let hasPhoto = true
    const fetchMock = fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'GET /api/rental/properties/1/tenants': () =>
        jsonResponse(200, [
          { ...tenant, hasFrontPhoto: hasPhoto },
          { ...tenant, id: 6, fullName: 'Võ Minh Khôi', currentRoomCode: '101' },
        ]),
      'DELETE /api/rental/admin/properties/1/tenants/5/documents': () => {
        hasPhoto = false
        return noContentResponse()
      },
    })
    renderApp('SUPER_ADMIN', '/rental/properties/1/settings/former-tenants')

    const deleteButton = await screen.findByRole('button', { name: 'Xoá ảnh CCCD' })
    expect(screen.queryByText('Võ Minh Khôi')).not.toBeInTheDocument()
    fireEvent.click(deleteButton)
    expect(fetchMock.mock.calls.some(([, init]) => init?.method === 'DELETE')).toBe(false)
    fireEvent.click(screen.getByRole('button', { name: 'Xoá ảnh CCCD' }))

    expect(await screen.findByText('Đã xoá ảnh CCCD của Đỗ Thị Mai.')).toBeInTheDocument()
    expect(await screen.findByText('Không có khách cũ nào còn ảnh CCCD.')).toBeInTheDocument()
  })

  it('bật bảo trì phải xác nhận, gửi kèm lý do', async () => {
    const fetchMock = fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'GET /api/rental/admin/properties': () => jsonResponse(200, [summaryOfA]),
      'POST /api/rental/admin/properties/1/start-maintenance': noContentResponse,
    })
    renderApp('SUPER_ADMIN', '/rental/admin')

    fireEvent.click(await screen.findByRole('button', { name: 'Bật bảo trì Khu A' }))
    const sheet = screen.getByRole('dialog', { name: 'Bật bảo trì Khu A?' })
    fireEvent.change(within(sheet).getByLabelText('Lý do (ghi vào nhật ký)'), {
      target: { value: 'Sửa số liệu' },
    })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Xác nhận bật bảo trì' }))

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
    expect(sentBody(fetchMock, 'POST', '/api/rental/admin/properties/1/start-maintenance')).toEqual(
      { reason: 'Sửa số liệu' },
    )
  })
})

describe('quản trị khu (PF02)', () => {
  it('lưu cài đặt khu, ngày làm hoá đơn bỏ trống là cuối tháng', async () => {
    const fetchMock = fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, managerAccess),
      'GET /api/rental/properties/1': () => jsonResponse(200, settingsOfA),
      'GET /api/rental/properties/1/service-fees': () => jsonResponse(200, []),
      'PUT /api/rental/properties/1': noContentResponse,
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/settings')
    fireEvent.click(await screen.findByRole('button', { name: /^Giá điện/ }))
    expect(screen.getByLabelText(/Giá nước \(đ\/người\)/)).toHaveValue('100.000')

    type(/Giá điện/, '4.000')
    type(/Ngày làm hoá đơn/, '')
    fireEvent.click(screen.getByRole('button', { name: 'Lưu thay đổi' }))

    expect(await screen.findByText('Đã lưu cài đặt nhà trọ.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'PUT', '/api/rental/properties/1')).toEqual({
      name: 'Khu A',
      address: null,
      electricityPrice: 4000,
      waterPricing: 'PER_PERSON',
      waterPrice: 100000,
      billingDay: null,
    })
  })

  it('phí dịch vụ: bỏ trống đơn giá thì báo tại ô; nhập 0 vẫn gửi được', async () => {
    const fetchMock = fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, managerAccess),
      'GET /api/rental/properties/1': () => jsonResponse(200, settingsOfA),
      'GET /api/rental/properties/1/service-fees': () => jsonResponse(200, []),
      'POST /api/rental/properties/1/service-fees': () => jsonResponse(201, { id: 5 }),
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/settings')
    fireEvent.click(await screen.findByRole('button', { name: '+ Thêm phí' }))

    type(/Tên phí/, 'Rác')
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }))
    expect(screen.getByText('Nhập đơn giá')).toBeInTheDocument()

    fireEvent.click(screen.getByLabelText('Người'))
    type(/Đơn giá \(đ\/người\)/, '0')
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }))

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
    expect(sentBody(fetchMock, 'POST', '/api/rental/properties/1/service-fees')).toEqual({
      name: 'Rác',
      basis: 'PER_PERSON',
      unitPrice: 0,
      isActive: true,
    })
  })

  it('quản lý khu không xem được nhật ký khu (1.46)', async () => {
    const fetchMock = fakeApi({ 'GET /api/rental/access': () => jsonResponse(200, managerAccess) })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/settings/audit-logs')

    expect(await screen.findByText(/không có quyền/i)).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: /Nhật ký/ })).not.toBeInTheDocument()
    expect(fetchMock.mock.calls.map(([input]) => input)).not.toContainEqual(
      expect.stringContaining('audit-logs'),
    )
  })

  it('nhật ký khu không có ô lọc theo người', async () => {
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      [`GET /api/rental/properties/1/audit-logs?${lastWeek()}`]: () =>
        jsonResponse(200, {
          items: [
            {
              id: 1,
              createdAt: '2026-12-12T01:00:00Z',
              propertyName: 'Khu A',
              userFullName: 'Trần Hoa',
              action: 'ROOM_CREATED',
              entityType: 'rooms',
              entityId: 12,
              oldValues: null,
              newValues: { code: '102' },
            },
          ],
          nextBefore: null,
        }),
    })
    renderApp('SUPER_ADMIN', '/rental/properties/1/settings/audit-logs')

    expect(await screen.findByText(/Trần Hoa/)).toBeInTheDocument()
    expect(screen.queryByLabelText('Người')).not.toBeInTheDocument()
  })
})

describe('quản trị phòng trọ (PM14, PF13)', () => {
  it('xoá nhà trọ: gõ lại mã, vào Thùng rác rồi về danh sách (PF25)', async () => {
    const remove = vi.fn(noContentResponse)
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'GET /api/rental/properties/1': () => jsonResponse(200, settingsOfA),
      'GET /api/rental/properties/1/service-fees': () => jsonResponse(200, []),
      'GET /api/rental/admin/properties': () => jsonResponse(200, [summaryOfA]),
      'DELETE /api/rental/admin/properties/1?confirmedCode=KA': remove,
    })
    renderApp('SUPER_ADMIN', '/rental/properties/1/settings')

    fireEvent.click(await screen.findByRole('button', { name: 'Xoá nhà trọ' }))
    expect(screen.getByText(/Khôi phục được trong 30 ngày/)).toBeInTheDocument()
    expect(screen.getByText(/Đang có 1 phòng có người thuê/)).toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Gõ mã KA để xác nhận'), { target: { value: 'KA' } })
    fireEvent.click(screen.getByRole('button', { name: 'Xoá nhà trọ' }))

    expect(await screen.findByText('Đã chuyển Khu A vào Thùng rác.')).toBeInTheDocument()
    expect(remove).toHaveBeenCalledTimes(1)
  })

  it('Thùng rác: khôi phục nhà trọ, xoá hẳn phải gõ mã, phòng trùng số thì báo cách làm (PF24, PF25)', async () => {
    let properties = [
      {
        id: 1,
        code: 'KA',
        name: 'Khu A',
        deletedAt: '2027-01-02T08:00:00Z',
        deletedByName: 'Chủ Nhà',
        permanentlyDeletedAt: '2027-02-01T08:00:00Z',
      },
    ]
    const deletePermanently = vi.fn(noContentResponse)
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'GET /api/rental/admin/trash': () =>
        jsonResponse(200, {
          properties,
          rooms: [
            {
              id: 12,
              code: '102',
              propertyId: 2,
              propertyName: 'Khu B',
              deletedAt: '2027-01-02T08:00:00Z',
            },
          ],
          bills: [
            {
              id: 71,
              code: 'KB-HD00012',
              roomCode: '101',
              period: '2026-12',
              totalAmount: 2_500_000,
              propertyId: 2,
              propertyName: 'Khu B',
              deletedAt: '2027-01-02T08:00:00Z',
              deletedByName: 'Chủ Nhà',
              restorableUntil: '2027-02-01T08:00:00Z',
            },
          ],
        }),
      'POST /api/rental/properties/2/bills/71/restore': () =>
        problemResponse(409, 'BILL_PERIOD_TAKEN'),
      'DELETE /api/rental/admin/trash/1?confirmedCode=KA': deletePermanently,
      'POST /api/rental/admin/trash/1/restore': () => {
        properties = []
        return noContentResponse()
      },
      'POST /api/rental/properties/2/rooms/12/restore': () =>
        problemResponse(409, 'ROOM_CODE_TAKEN'),
    })
    renderApp('SUPER_ADMIN', '/rental/admin/trash')

    fireEvent.click(await screen.findByRole('button', { name: 'Khôi phục Phòng 102, Khu B' }))
    expect(await screen.findByText(/Số phòng 102 đang dùng cho phòng khác/)).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Khôi phục KB-HD00012' }))
    expect(await screen.findByText(/hoá đơn khác của tháng này/)).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Xoá hẳn' }))
    type('Gõ mã KA để xác nhận', 'KA')
    fireEvent.click(screen.getByRole('button', { name: 'Xoá hẳn' }))
    expect(await screen.findByText('Đã xoá hẳn Khu A.')).toBeInTheDocument()
    expect(deletePermanently).toHaveBeenCalledTimes(1)

    fireEvent.click(screen.getByRole('button', { name: 'Khôi phục Khu A' }))
    expect(await screen.findByText('Đã khôi phục Khu A.')).toBeInTheDocument()
    expect(screen.queryByRole('article', { name: 'Khu A' })).not.toBeInTheDocument()
  })

  it('quản lý có nhà trọ đã bị xoá: còn trong danh sách, chỉ có việc giao nhà trọ (PF25)', async () => {
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'GET /api/rental/admin/managers': () =>
        jsonResponse(200, [{ ...propertyManager, propertyId: null, propertyName: null }]),
    })
    renderApp('SUPER_ADMIN', '/rental/admin/managers/7')

    expect(await screen.findByText('Chưa giao nhà trọ')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Giao nhà trọ' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /Khoá/ })).not.toBeInTheDocument()
  })

  it('thêm khu: mã trùng thì báo dưới ô mã ngắn', async () => {
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'POST /api/rental/admin/properties': () => problemResponse(409, 'PROPERTY_CODE_TAKEN'),
    })
    renderApp('SUPER_ADMIN', '/rental/admin/properties/new')
    await screen.findByLabelText(/Mã ngắn/)

    type(/Mã ngắn/, 'ka')
    expect(screen.getByLabelText(/Mã ngắn/)).toHaveValue('KA')
    type(/Tên nhà trọ/, 'Khu C')
    type(/Giá điện/, '3500')
    type(/Giá nước/, '20000')
    fireEvent.click(screen.getByRole('button', { name: 'Thêm nhà trọ' }))

    expect(await screen.findByText(/Đã có nhà trọ dùng mã này/)).toBeInTheDocument()
  })

  it('tạo quản lý khu kèm khu được giao', async () => {
    const fetchMock = fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'GET /api/rental/admin/properties': () => jsonResponse(200, [summaryOfA]),
      'GET /api/rental/admin/managers': () => jsonResponse(200, [propertyManager]),
      'POST /api/rental/admin/managers': () => jsonResponse(201, { id: 7 }),
    })
    renderApp('SUPER_ADMIN', '/rental/admin/managers/new')
    await screen.findByLabelText(/Nhà trọ được giao/)

    type(/Nhà trọ được giao/, '1')
    type(/Họ và tên đệm/, 'Trần')
    type(/^Tên \*/, 'Hoa')
    type(/Tên đăng nhập/, 'hoa.tran')
    type(/^Mật khẩu/, 'matkhau-123')
    type(/Nhập lại/, 'matkhau-123')
    fireEvent.click(screen.getByRole('button', { name: 'Tạo tài khoản' }))

    expect(await screen.findByText('Đã thêm quản lý nhà trọ.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', '/api/rental/admin/managers')).toEqual({
      propertyId: 1,
      username: 'hoa.tran',
      lastName: 'Trần',
      firstName: 'Hoa',
      password: 'matkhau-123',
    })
  })

  it('chủ tiệm được giao khu: không khoá hay đặt lại mật khẩu ở đây, chỉ đổi khu và bỏ giao', async () => {
    const unassign = vi.fn(noContentResponse)
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'GET /api/rental/admin/managers': () =>
        jsonResponse(200, unassign.mock.calls.length > 0 ? [] : [assignedOwner]),
      'DELETE /api/rental/admin/owners/8/property': unassign,
    })
    renderApp('SUPER_ADMIN', '/rental/admin/managers/8')

    fireEvent.click(await screen.findByRole('button', { name: 'Bỏ giao nhà trọ' }))
    expect(screen.queryByRole('button', { name: 'Khoá' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Đặt lại mật khẩu' })).not.toBeInTheDocument()
    expect(unassign).not.toHaveBeenCalled()
    fireEvent.click(screen.getByRole('button', { name: 'Xác nhận bỏ giao' }))

    expect(await screen.findByText('Đã bỏ giao nhà trọ cho Lê Bình.')).toBeInTheDocument()
    expect(await screen.findByText('Chưa giao nhà trọ cho ai')).toBeInTheDocument()
  })

  it('giao khu cho chủ tiệm', async () => {
    const fetchMock = fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'GET /api/rental/admin/properties': () => jsonResponse(200, [summaryOfA]),
      'GET /api/rental/admin/managers': () => jsonResponse(200, [assignedOwner]),
      'GET /api/rental/admin/assignable-owners': () =>
        jsonResponse(200, [{ userId: 8, username: 'binh.le', fullName: 'Lê Bình' }]),
      'PUT /api/rental/admin/owners/8/property': noContentResponse,
    })
    renderApp('SUPER_ADMIN', '/rental/admin/managers/assign-owner')
    await screen.findByLabelText(/Chủ tiệm/)

    type(/Chủ tiệm/, '8')
    fireEvent.change(screen.getByRole('combobox', { name: /Nhà trọ/ }), { target: { value: '1' } })
    fireEvent.click(screen.getByRole('button', { name: 'Giao nhà trọ' }))

    expect(await screen.findByText('Đã giao nhà trọ cho chủ tiệm.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'PUT', '/api/rental/admin/owners/8/property')).toEqual({
      propertyId: 1,
    })
  })

  it('nhật ký phòng trọ lọc theo khu', async () => {
    const fetchMock = fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'GET /api/rental/admin/properties': () => jsonResponse(200, [summaryOfA]),
      'GET /api/rental/admin/managers': () => jsonResponse(200, [propertyManager]),
      [`GET /api/rental/admin/audit-logs?${lastWeek()}`]: () =>
        jsonResponse(200, { items: [], nextBefore: null }),
      [`GET /api/rental/admin/audit-logs?propertyId=1&${lastWeek()}`]: () =>
        jsonResponse(200, { items: [], nextBefore: null }),
      [`GET /api/rental/admin/audit-logs?propertyId=1&${lastWeek()}&search=KA-PT00001`]: () =>
        jsonResponse(200, { items: [], nextBefore: null }),
    })
    renderApp('SUPER_ADMIN', '/rental/admin/audit-logs')
    await screen.findByRole('option', { name: 'Khu A' })

    type('Nhà trọ', '1')

    await waitFor(() => {
      expect(fetchMock.mock.calls.map(([input]) => input)).toContain(
        `/api/rental/admin/audit-logs?propertyId=1&${lastWeek()}`,
      )
    })

    type(/Tìm việc/, 'KA-PT00001')

    expect(await screen.findByText(/Không tìm thấy "KA-PT00001"/)).toBeInTheDocument()
  })
})

describe('bố cục máy tính (17.7)', () => {
  it('cài đặt khu là một form có cả phí dịch vụ', async () => {
    showDesktopLayout()
    const fetchMock = fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, managerAccess),
      'GET /api/rental/properties/1': () => jsonResponse(200, settingsOfA),
      'GET /api/rental/properties/1/service-fees': () => jsonResponse(200, []),
      'PUT /api/rental/properties/1': noContentResponse,
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/settings')
    await screen.findByLabelText(/Giá điện/)
    expect(screen.getByText('KA · không đổi được')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: '+ Thêm phí' })).toBeInTheDocument()

    type(/Tên nhà trọ/, 'Khu A1')
    const save = screen.getByRole('button', { name: 'Lưu thay đổi' })
    expect(save).toHaveAttribute('form', screen.getByLabelText(/Tên nhà trọ/).closest('form')?.id)
    fireEvent.click(save)

    expect(await screen.findByText('Đã lưu cài đặt nhà trọ.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'PUT', '/api/rental/properties/1')).toMatchObject({
      name: 'Khu A1',
      billingDay: 25,
    })
  })

  it('bảng khu trọ có nút tắt bảo trì và báo khu đang bảo trì', async () => {
    showDesktopLayout()
    const end = vi.fn(noContentResponse)
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'GET /api/rental/admin/properties': () =>
        jsonResponse(200, [
          end.mock.calls.length > 0 ? summaryOfA : { ...summaryOfA, ...maintainedA },
        ]),
      'POST /api/rental/admin/properties/1/end-maintenance': end,
    })
    renderApp('SUPER_ADMIN', '/rental/admin')

    expect(await screen.findByText('Khu A đang bảo trì')).toBeInTheDocument()
    const table = screen.getByRole('table')
    fireEvent.click(within(table).getByRole('button', { name: 'Tắt bảo trì Khu A' }))

    expect(await screen.findByText('Đang hoạt động')).toBeInTheDocument()
    expect(screen.queryByText('Khu A đang bảo trì')).not.toBeInTheDocument()
  })

  it('bảng quản lý khu: mỗi vai trò, trạng thái có đúng việc được làm', async () => {
    showDesktopLayout()
    const locked = { ...propertyManager, userId: 9, fullName: 'Lý An', status: 'LOCKED' }
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'GET /api/rental/admin/properties': () => jsonResponse(200, [summaryOfA]),
      'GET /api/rental/admin/managers': () =>
        jsonResponse(200, [propertyManager, assignedOwner, locked]),
    })
    renderApp('SUPER_ADMIN', '/rental/admin/managers')

    const managerRow = await screen.findByRole('row', { name: /Trần Hoa/ })
    const ownerRow = screen.getByRole('row', { name: /Lê Bình/ })
    const lockedRow = screen.getByRole('row', { name: /Lý An/ })
    expect(within(managerRow).getByRole('link', { name: 'Đặt lại mật khẩu' })).toBeInTheDocument()
    expect(within(ownerRow).getByText('Thấy cả rửa xe')).toBeInTheDocument()
    expect(within(ownerRow).queryByRole('link', { name: 'Đặt lại mật khẩu' })).toBeNull()
    expect(within(lockedRow).getByRole('button', { name: 'Mở khoá' })).toBeInTheDocument()
    // Form thêm ở trang riêng để bảng đủ rộng
    expect(screen.getByRole('link', { name: '+ Thêm quản lý nhà trọ' })).toHaveAttribute(
      'href',
      '/rental/admin/managers/new',
    )
  })
})
