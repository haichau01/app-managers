import { cleanup, act, fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  fakeApi,
  jsonResponse,
  noContentResponse,
  problemResponse,
  sentBody,
} from '../../../test/fakeApi'
import { renderApp } from '../../../test/renderApp'
import { maskIdNumber, maskPhone, occupancyOf } from './tenantLabels'

vi.mock('./shrinkPhoto', () => ({
  shrinkPhoto: (file: File) =>
    file.type === 'image/jpeg'
      ? Promise.resolve(new Blob(['nhỏ'], { type: 'image/jpeg' }))
      : Promise.reject(new Error('Không phải ảnh')),
}))

const api = '/api/rental/properties/1'
const page = '/rental/properties/1'
const access = {
  isSuperAdmin: false,
  properties: [{ id: 1, code: 'KA', name: 'Khu A', underMaintenanceSince: null }],
}
const settings = {
  ...access.properties[0],
  address: null,
  electricityPrice: 3500,
  waterPricing: 'PER_CUBIC_METER',
  waterPrice: 15000,
  billingDay: null,
}
const vacantRoom = {
  id: 14,
  code: '104',
  floorOrWing: 'Tầng 1',
  rent: 2500000,
  maxOccupants: 3,
  status: 'VACANT',
  currentLease: null,
  pastLeases: [],
  hasLeases: false,
}
const khoi = {
  id: 5,
  fullName: 'Võ Minh Khôi',
  phone: '0909123412',
  hasIdNumber: true,
  hasFrontPhoto: true,
  hasBackPhoto: true,
  currentRoomCode: null,
}
const hang = {
  ...khoi,
  id: 6,
  fullName: 'Nguyễn Thị Hằng',
  phone: null,
  hasBackPhoto: false,
  currentRoomCode: '104',
}
const lease = {
  id: 9,
  mainTenant: { ...khoi, currentRoomCode: '104' },
  coOccupants: [hang],
  startDate: '2026-06-01',
  endDate: '2027-05-31',
  rent: 2500000,
  depositAmount: 2500000,
  depositHeld: 2500000,
  occupantCount: 3,
  vehicleCount: 1,
  serviceFees: [{ id: 21, name: 'Wifi' }],
  moveInReading: { readOn: '2026-06-01', electricityReading: '1250', waterReading: '85.5' },
  latestReading: {
    readOn: '2026-06-01',
    electricityReading: '1250',
    waterReading: '85.5',
    electricityUsage: null,
    waterUsage: null,
  },
  debtAmount: 0,
  bills: [],
}
const leasedRoom = { ...vacantRoom, status: 'OCCUPIED', currentLease: lease, hasLeases: true }
const cash = {
  id: 31,
  kind: 'CASH',
  name: 'Tiền mặt Khu A',
  bankName: null,
  accountNumber: null,
  openingBalance: 0,
  startDate: '2026-12-01',
  isActive: true,
  balance: 0,
}
const bank = { ...cash, id: 32, kind: 'BANK_ACCOUNT', name: 'Vietcombank Khu A' }
const fees = [
  { id: 21, name: 'Wifi', basis: 'PER_ROOM', unitPrice: 50000, isActive: true },
  { id: 22, name: 'Giữ xe', basis: 'PER_VEHICLE', unitPrice: 100000, isActive: true },
  { id: 23, name: 'Phí cũ', basis: 'PER_ROOM', unitPrice: 1000, isActive: false },
]
const khoiDetail = {
  id: 5,
  fullName: 'Võ Minh Khôi',
  phone: '0909123412',
  birthDate: '1996-03-12',
  idNumber: '079096001234',
  frontPhotoUpdatedAt: '2026-12-12T01:00:00Z',
  backPhotoUpdatedAt: null,
}

const ok = (body: unknown) => () => jsonResponse(200, body)

const leaseFormApi = {
  'GET /api/rental/access': ok(access),
  [`GET ${api}`]: ok(settings),
  [`GET ${api}/rooms/14`]: ok(vacantRoom),
  [`GET ${api}/service-fees`]: ok(fees),
  [`GET ${api}/funds`]: ok([cash, bank]),
  [`GET ${api}/tenants`]: ok([khoi, hang]),
}

function type(label: RegExp | string, value: string) {
  fireEvent.change(screen.getByLabelText(label), { target: { value } })
}

beforeEach(() => {
  // Chỉ giả ngày, không giả bộ đếm giờ: ngày vào mặc định là hôm nay
  vi.useFakeTimers({ toFake: ['Date'], now: new Date('2026-12-10T03:00:00Z') })
})

afterEach(() => {
  vi.useRealTimers()
  vi.unstubAllGlobals()
})

describe('cho thuê và nhận cọc (PM07, PF09, PF10)', () => {
  it('chọn khách, điền chỉ số rồi gửi đúng hợp đồng, về lại phòng', async () => {
    const fetchMock = fakeApi({
      ...leaseFormApi,
      [`POST ${api}/rooms/14/leases`]: () => jsonResponse(201, { id: 9 }),
    })
    const router = renderApp('PROPERTY_MANAGER', `${page}/rooms/14`)
    fireEvent.click(await screen.findByRole('link', { name: 'Cho thuê' }))

    fireEvent.click(await screen.findByRole('button', { name: 'Chọn khách cũ' }))
    const picker = screen.getByRole('dialog', { name: 'Chọn khách cũ' })
    expect(within(picker).queryByText('Nguyễn Thị Hằng')).not.toBeInTheDocument()
    fireEvent.click(within(picker).getByRole('button', { name: /Võ Minh Khôi/ }))
    expect(screen.getByLabelText(/Tên khách/)).toHaveValue('Võ Minh Khôi')

    expect(screen.queryByLabelText(/Hết hạn/)).not.toBeInTheDocument()
    expect(screen.getByText(/luôn tính đủ 1 tháng/)).toBeInTheDocument()
    type(/Số người/, '2')
    type(/Số xe/, '1')
    type(/Điện lúc vào/, '2.000')
    type(/Nước lúc vào/, '50,5')
    fireEvent.click(screen.getByRole('checkbox', { name: 'Giữ xe' }))
    fireEvent.click(screen.getByRole('button', { name: 'Chuyển khoản' }))
    fireEvent.click(screen.getByRole('button', { name: 'Cho thuê, nhận cọc 2.500.000đ' }))

    expect(await screen.findByText('Đã cho thuê phòng 104.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe(`${page}/rooms/14`)
    expect(sentBody(fetchMock, 'POST', `${api}/rooms/14/leases`)).toEqual({
      idempotencyKey: expect.any(String) as string,
      mainTenantId: 5,
      mainTenantName: null,
      depositReceived: 2500000,
      depositFundId: 32,
      depositOccurredAt: null,
      startDate: '2026-12-10',
      rent: 2500000,
      depositAmount: 2500000,
      occupantCount: 2,
      vehicleCount: 1,
      serviceFeeIds: [21],
      electricityReading: '2000',
      waterReading: '50.5',
    })
  })

  it('nhận một phần cọc: không quá tiền cọc, nhận 0 thì không hỏi quỹ (quy tắc 16)', async () => {
    const fetchMock = fakeApi({
      ...leaseFormApi,
      [`POST ${api}/rooms/14/leases`]: () => jsonResponse(201, { id: 9 }),
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14/lease/new`)
    await screen.findByLabelText(/Tên khách/)
    type(/Tên khách/, 'Đỗ Thị Mai')
    type(/Điện lúc vào/, '2.000')
    type(/Nước lúc vào/, '50,5')

    type(/Nhận cọc lúc này/, '2500001')
    fireEvent.click(screen.getByRole('button', { name: /^Cho thuê/ }))
    expect(screen.getByText('Không quá tiền cọc 2.500.000đ')).toBeInTheDocument()

    type(/Nhận cọc lúc này/, '0')
    expect(screen.queryByRole('button', { name: 'Chuyển khoản' })).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Cho thuê' })).toBeInTheDocument()

    type(/Nhận cọc lúc này/, '1000000')
    fireEvent.click(screen.getByRole('button', { name: 'Cho thuê, nhận cọc 1.000.000đ' }))
    expect(await screen.findByText('Đã cho thuê phòng 104.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', `${api}/rooms/14/leases`)).toMatchObject({
      mainTenantId: null,
      mainTenantName: 'Đỗ Thị Mai',
      depositAmount: 2500000,
      depositReceived: 1000000,
    })
  })

  it('thiếu khách, thiếu hay sai chỉ số thì báo tại ô, không gửi', async () => {
    const fetchMock = fakeApi(leaseFormApi)
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14/lease/new`)
    await screen.findByLabelText(/Điện lúc vào/)

    type(/Nước lúc vào/, '50.5')
    fireEvent.click(screen.getByRole('button', { name: /^Cho thuê/ }))

    expect(screen.getByText('Nhập tên khách')).toBeInTheDocument()
    expect(screen.getByText('Nhập số điện lúc vào')).toBeInTheDocument()
    expect(screen.getByText(/Tối đa 1 số lẻ sau dấu phẩy/)).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', `${api}/rooms/14/leases`)).toBeUndefined()
  })

  it('khu không tính nước theo khối thì không hỏi số nước; cọc 0 thì không hỏi quỹ', async () => {
    fakeApi({ ...leaseFormApi, [`GET ${api}`]: ok({ ...settings, waterPricing: 'PER_PERSON' }) })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14/lease/new`)
    await screen.findByLabelText(/Điện lúc vào/)

    expect(screen.queryByLabelText(/Nước lúc vào/)).not.toBeInTheDocument()
    type(/Tiền cọc/, '0')
    expect(screen.queryByRole('button', { name: 'Tiền mặt' })).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Cho thuê' })).toBeInTheDocument()
  })

  it('đang điền mà rời trang thì hỏi lại, ở lại thì còn đủ các ô', async () => {
    fakeApi(leaseFormApi)
    const router = renderApp('PROPERTY_MANAGER', `${page}/rooms/14/lease/new`)
    await screen.findByLabelText(/Điện lúc vào/)
    type(/Điện lúc vào/, '2.000')
    await act(() => router.navigate(`${page}/rooms`))

    fireEvent.click(screen.getByRole('button', { name: 'Ở lại' }))
    expect(screen.getByLabelText(/Điện lúc vào/)).toHaveValue('2.000')
    expect(router.state.location.pathname).toBe(`${page}/rooms/14/lease/new`)
  })

  it('chọn khách cũ rồi sửa tên thì thành khách mới', async () => {
    const fetchMock = fakeApi({
      ...leaseFormApi,
      [`POST ${api}/rooms/14/leases`]: () => jsonResponse(201, { id: 9 }),
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14/lease/new`)
    fireEvent.click(await screen.findByRole('button', { name: 'Chọn khách cũ' }))
    fireEvent.click(screen.getByRole('button', { name: /Võ Minh Khôi/ }))
    type(/Tên khách/, 'Võ Minh Khoa')
    type(/Điện lúc vào/, '2.000')
    type(/Nước lúc vào/, '50,5')
    fireEvent.click(screen.getByRole('button', { name: /^Cho thuê/ }))

    expect(await screen.findByText('Đã cho thuê phòng 104.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', `${api}/rooms/14/leases`)).toMatchObject({
      mainTenantId: null,
      mainTenantName: 'Võ Minh Khoa',
    })
  })
})

describe('thêm phòng đang có người ở, nhân đôi, xoá phòng', () => {
  const flatWater = { ...settings, waterPricing: 'PER_ROOM', waterPrice: 100000 }

  it('ghi phòng, tên khách và tiền cọc trong một form', async () => {
    const fetchMock = fakeApi({
      ...leaseFormApi,
      [`GET ${api}`]: ok(flatWater),
      [`GET ${api}/rooms`]: ok([]),
      [`POST ${api}/rooms`]: () => jsonResponse(201, { id: 20 }),
      [`POST ${api}/rooms/20/leases`]: () => jsonResponse(201, { id: 9 }),
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/new`)
    await screen.findByLabelText(/Mã phòng/)
    expect(screen.queryByLabelText(/Tiền cọc/)).not.toBeInTheDocument()
    type(/Mã phòng/, 'Phòng 7')
    type(/Giá thuê/, '1.500.000')
    fireEvent.click(screen.getByRole('button', { name: 'Đang thuê' }))

    expect(await screen.findByLabelText(/Tiền cọc/)).toHaveValue('1.500.000')
    expect(screen.queryByLabelText(/Số nước/)).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phòng' }))
    expect(screen.getByText('Nhập tên khách')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', `${api}/rooms`)).toBeUndefined()

    type(/Tên khách/, 'Chị Lan')
    type(/Tiền cọc/, '1.000.000')
    type(/Số điện hiện tại/, '100')
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phòng' }))

    expect(await screen.findByText('Đã thêm phòng.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', `${api}/rooms`)).toMatchObject({
      code: 'Phòng 7',
      rent: 1500000,
      isUnderRepair: false,
    })
    expect(sentBody(fetchMock, 'POST', `${api}/rooms/20/leases`)).toEqual({
      idempotencyKey: expect.any(String) as string,
      mainTenantId: null,
      mainTenantName: 'Chị Lan',
      depositReceived: 1000000,
      depositFundId: 31,
      depositOccurredAt: null,
      startDate: '2026-12-10',
      rent: 1500000,
      depositAmount: 1000000,
      occupantCount: 1,
      vehicleCount: 0,
      serviceFeeIds: [21, 22],
      electricityReading: '100',
      waterReading: null,
    })
  })

  it('phòng đã thêm mà chưa ghi được khách: bấm lại không thêm phòng thứ hai', async () => {
    const leases = vi.fn(() => problemResponse(400, 'INVALID_DEPOSIT'))
    const createRoom = vi.fn(() => jsonResponse(201, { id: 20 }))
    fakeApi({
      ...leaseFormApi,
      [`GET ${api}`]: ok(flatWater),
      [`GET ${api}/rooms`]: ok([]),
      [`POST ${api}/rooms`]: createRoom,
      [`PUT ${api}/rooms/20`]: noContentResponse,
      [`POST ${api}/rooms/20/leases`]: leases,
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/new`)
    await screen.findByLabelText(/Mã phòng/)
    type(/Mã phòng/, '107')
    type(/Giá thuê/, '1.500.000')
    fireEvent.click(screen.getByRole('button', { name: 'Đang thuê' }))
    await screen.findByLabelText(/Tên khách/)
    type(/Tên khách/, 'Chị Lan')
    type(/Số điện hiện tại/, '100')
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phòng' }))
    expect(await screen.findByText(/Phòng đã thêm, nhưng chưa ghi được khách/)).toBeInTheDocument()

    leases.mockImplementation(() => jsonResponse(201, { id: 9 }))
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phòng' }))

    expect(await screen.findByText('Đã thêm phòng.')).toBeInTheDocument()
    expect(createRoom).toHaveBeenCalledTimes(1)
  })

  it('nhân đôi phòng điền sẵn giá và gợi ý mã kế tiếp', async () => {
    fakeApi({ ...leaseFormApi, [`GET ${api}/rooms/14`]: ok(leasedRoom) })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14`)
    fireEvent.click(await screen.findByRole('link', { name: 'Nhân đôi phòng' }))

    expect(await screen.findByLabelText(/Mã phòng/)).toHaveValue('105')
    expect(screen.getByLabelText(/Giá thuê/)).toHaveValue('2.500.000')
    expect(screen.queryByLabelText(/Tên khách/)).not.toBeInTheDocument()
  })

  it('chỉ phòng chưa từng cho thuê mới xoá được, có hỏi lại', async () => {
    const remove = vi.fn(noContentResponse)
    fakeApi({
      ...leaseFormApi,
      [`GET ${api}/rooms`]: ok([]),
      [`DELETE ${api}/rooms/14`]: remove,
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14`)
    fireEvent.click(await screen.findByRole('button', { name: 'Xoá phòng' }))
    expect(remove).not.toHaveBeenCalled()
    fireEvent.click(screen.getByRole('button', { name: 'Xoá phòng' }))

    expect(await screen.findByText('Đã xoá Phòng 104.')).toBeInTheDocument()
    expect(remove).toHaveBeenCalledTimes(1)
  })

  it('phòng đã từng cho thuê: quản lý không có nút xoá, cấp cao nhất xoá mềm được (PF24)', async () => {
    const softDelete = vi.fn(noContentResponse)
    const roomApi = {
      ...leaseFormApi,
      [`GET ${api}/rooms/14`]: ok({ ...vacantRoom, hasLeases: true }),
      [`GET ${api}/rooms`]: ok([]),
      [`POST ${api}/rooms/14/soft-delete`]: softDelete,
    }
    fakeApi(roomApi)
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14`)
    await screen.findByRole('link', { name: 'Nhân đôi phòng' })
    expect(screen.queryByRole('button', { name: 'Xoá phòng' })).not.toBeInTheDocument()
    cleanup()

    fakeApi({ ...roomApi, 'GET /api/rental/access': ok({ ...access, isSuperAdmin: true }) })
    renderApp('SUPER_ADMIN', `${page}/rooms/14`)
    fireEvent.click(await screen.findByRole('button', { name: 'Xoá phòng' }))
    expect(screen.getByRole('region', { name: 'Xác nhận xoá' })).toHaveTextContent(
      'hoá đơn và báo cáo cũ vẫn giữ nguyên',
    )
    fireEvent.click(screen.getByRole('button', { name: 'Xoá phòng' }))

    expect(await screen.findByText('Đã xoá Phòng 104.')).toBeInTheDocument()
    expect(softDelete).toHaveBeenCalledTimes(1)
  })

  it('phòng đang thuê không có nút xoá', async () => {
    fakeApi({ ...leaseFormApi, [`GET ${api}/rooms/14`]: ok(leasedRoom) })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14`)
    await screen.findByRole('link', { name: 'Nhân đôi phòng' })
    expect(screen.queryByRole('button', { name: 'Xoá phòng' })).not.toBeInTheDocument()
  })
})

describe('chi tiết phòng (PM03)', () => {
  it('phòng đang thuê: điện thoại khách bị che, có hợp đồng và chỉ số gần nhất', async () => {
    fakeApi({ ...leaseFormApi, [`GET ${api}/rooms/14`]: ok(leasedRoom) })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14`)

    expect(await screen.findByText(/0909 \*\*\* 412 · 3 người · 1 xe/)).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Chỉ số gần nhất · 01/06' })).toBeInTheDocument()
    expect(screen.queryByText('31/05/2027')).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /Nhận cọc/ })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Cho thuê' })).not.toBeInTheDocument()
  })

  it('đang nợ thì nút chính là thu tổng nợ, vẫn nhận cọc còn thiếu được', async () => {
    const bills = [
      { id: 72, code: 'KA-HD2', period: '2026-12', totalAmount: 3000000, debtAmount: 1187500 },
      { id: 71, code: 'KA-HD1', period: '2026-11', totalAmount: 3187500, debtAmount: 0 },
    ]
    fakeApi({
      ...leaseFormApi,
      [`GET ${api}/rooms/14`]: ok({
        ...leasedRoom,
        currentLease: { ...lease, depositHeld: 1000000, debtAmount: 1187500, bills },
      }),
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14`)

    expect(await screen.findByText('Nợ 1.187.500đ')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Tháng 12\/2026.*Còn nợ/ })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Tháng 11\/2026.*Đã thu đủ/ })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Nhận cọc 1.500.000đ' })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Thu 1.187.500đ' }))
    expect(screen.getByRole('dialog', { name: 'Thu tiền phòng 104' })).toBeInTheDocument()
  })

  it('cọc còn thiếu thì nhận nốt được, không quá số còn thiếu', async () => {
    const fetchMock = fakeApi({
      ...leaseFormApi,
      [`GET ${api}/rooms/14`]: ok({
        ...leasedRoom,
        currentLease: { ...lease, depositHeld: 1000000 },
      }),
      [`POST ${api}/leases/9/deposits`]: ok({ id: 1, code: 'KA-PT00002' }),
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14`)
    fireEvent.click(await screen.findByRole('button', { name: 'Nhận cọc 1.500.000đ' }))
    const sheet = screen.getByRole('dialog', { name: 'Nhận cọc' })
    await within(sheet).findByLabelText(/Số tiền/)

    type(/Số tiền/, '1.500.001')
    fireEvent.click(within(sheet).getByRole('button', { name: 'Nhận cọc' }))
    expect(screen.getByText(/tối đa 1.500.000đ còn thiếu/)).toBeInTheDocument()
    type(/Số tiền/, '1.500.000')
    fireEvent.click(within(sheet).getByRole('button', { name: 'Nhận cọc' }))

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
    expect(sentBody(fetchMock, 'POST', `${api}/leases/9/deposits`)).toMatchObject({
      amount: 1500000,
      fundId: 31,
    })
  })

  it('sửa hợp đồng điền sẵn số cũ và gửi lại dạng máy chủ đọc được', async () => {
    const fetchMock = fakeApi({
      ...leaseFormApi,
      [`GET ${api}/rooms/14`]: ok(leasedRoom),
      [`PUT ${api}/leases/9`]: noContentResponse,
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14`)
    const editLink = await screen.findByRole('link', { name: 'Sửa hợp đồng' })
    // Hợp đồng cũ còn ngày hết hạn ở máy chủ nhưng app không hiện nữa (D46)
    expect(screen.queryByText('Hết hạn')).not.toBeInTheDocument()
    fireEvent.click(editLink)
    expect(await screen.findByLabelText(/Nước lúc vào/)).toHaveValue('85,5')
    expect(screen.queryByLabelText(/Hết hạn/)).not.toBeInTheDocument()

    type(/Giá thuê/, '2.600.000')
    fireEvent.click(screen.getByRole('button', { name: 'Lưu hợp đồng' }))

    expect(await screen.findByText('Đã lưu hợp đồng.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'PUT', `${api}/leases/9`)).toMatchObject({
      rent: 2600000,
      electricityReading: '1250',
      waterReading: '85.5',
      serviceFeeIds: [21],
    })
  })

  it.each([
    { name: 'khu thôi tính nước theo khối', waterPricing: 'PER_PERSON', waterReading: '85.5' },
    { name: 'khu mới tính nước theo khối', waterPricing: 'PER_CUBIC_METER', waterReading: null },
  ])('$name: sửa hợp đồng đã có hoá đơn vẫn gửi đúng số nước lúc vào', async (changed) => {
    const billedLease = {
      ...lease,
      moveInReading: { ...lease.moveInReading, waterReading: changed.waterReading },
      bills: [{ id: 71, code: 'KA-HD00012', period: '2026-11', totalAmount: 3187500 }],
    }
    const fetchMock = fakeApi({
      ...leaseFormApi,
      [`GET ${api}`]: ok({ ...settings, waterPricing: changed.waterPricing }),
      [`GET ${api}/rooms/14`]: ok({ ...leasedRoom, currentLease: billedLease }),
      [`PUT ${api}/leases/9`]: noContentResponse,
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14/lease/edit`)
    fireEvent.click(await screen.findByRole('button', { name: 'Lưu hợp đồng' }))

    expect(await screen.findByText('Đã lưu hợp đồng.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'PUT', `${api}/leases/9`)).toMatchObject({
      waterReading: changed.waterReading,
    })
  })

  // Chỉ số gần nhất đã là của tháng 11, form sửa vẫn phải gửi chỉ số lúc vào
  it('có hoá đơn: hiện tiêu thụ và hoá đơn, sửa hợp đồng khoá ngày vào và chỉ số lúc vào', async () => {
    const billedLease = {
      ...lease,
      latestReading: {
        readOn: '2026-11-30',
        electricityReading: '1370',
        waterReading: '92',
        electricityUsage: '120',
        waterUsage: '6.5',
      },
      bills: [{ id: 71, code: 'KA-HD00012', period: '2026-11', totalAmount: 3187500 }],
    }
    const fetchMock = fakeApi({
      ...leaseFormApi,
      [`GET ${api}/rooms/14`]: ok({ ...leasedRoom, currentLease: billedLease }),
      [`PUT ${api}/leases/9`]: () => noContentResponse(),
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14`)

    expect(await screen.findByText('+120 kWh')).toBeInTheDocument()
    expect(screen.getByText('+6,5 m³')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Tháng 11\/2026/ })).toHaveAttribute(
      'href',
      `${page}/bills/71`,
    )

    fireEvent.click(screen.getByRole('link', { name: 'Sửa hợp đồng' }))
    expect(await screen.findByLabelText(/Ngày vào/)).toBeDisabled()
    expect(screen.getByLabelText(/Điện lúc vào/)).toBeDisabled()
    fireEvent.click(screen.getByRole('button', { name: 'Lưu hợp đồng' }))
    await waitFor(() => {
      expect(sentBody(fetchMock, 'PUT', `${api}/leases/9`)).toMatchObject({
        startDate: '2026-06-01',
        electricityReading: '1250',
        waterReading: '85.5',
      })
    })
  })
})

describe('xoá hợp đồng tạo nhầm (17.5 quy tắc 23a)', () => {
  it('nói rõ phiếu cọc bị huỷ, gõ đúng số phòng và lý do mới xoá, rồi về phòng trống', async () => {
    let current: object = leasedRoom
    const cancelPath = `${api}/leases/9/cancel`
    const fetchMock = fakeApi({
      ...leaseFormApi,
      [`GET ${api}/rooms/14`]: () => jsonResponse(200, current),
      [`POST ${cancelPath}`]: () => {
        current = vacantRoom
        return noContentResponse()
      },
    })
    const router = renderApp('PROPERTY_MANAGER', `${page}/rooms/14/lease/edit`)
    fireEvent.click(await screen.findByRole('button', { name: 'Xoá hợp đồng' }))
    const dialog = screen.getByRole('dialog', { name: 'Xoá hợp đồng phòng 104' })
    expect(within(dialog).getByText('2.500.000đ')).toBeInTheDocument()
    const submit = within(dialog).getByRole('button', { name: 'Xác nhận xoá' })

    fireEvent.click(submit)
    expect(within(dialog).getByText('Nhập lý do xoá')).toBeInTheDocument()
    type(/Lý do xoá/, 'Chọn nhầm phòng')
    type(/Gõ lại số phòng/, '103')
    fireEvent.click(submit)
    expect(within(dialog).getByText('Số phòng chưa đúng. Gõ 104')).toBeInTheDocument()
    expect(within(dialog).getByLabelText(/Gõ lại số phòng/)).toHaveFocus()
    expect(sentBody(fetchMock, 'POST', cancelPath)).toBeUndefined()

    type(/Gõ lại số phòng/, ' 104 ')
    fireEvent.click(submit)

    expect(await screen.findByText('Đã xoá hợp đồng. Phòng 104 đang trống.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe(`${page}/rooms/14`)
    expect(sentBody(fetchMock, 'POST', cancelPath)).toEqual({ reason: 'Chọn nhầm phòng' })
    expect(await screen.findByRole('link', { name: 'Cho thuê' })).toBeInTheDocument()
  })

  it('đã có hoá đơn thì không có nút xoá, nhắc huỷ hoá đơn trước', async () => {
    const bills = [{ id: 71, code: 'KA-HD00012', period: '2026-11', totalAmount: 1, debtAmount: 0 }]
    fakeApi({
      ...leaseFormApi,
      [`GET ${api}/rooms/14`]: ok({ ...leasedRoom, currentLease: { ...lease, bills } }),
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14/lease/edit`)

    expect(await screen.findByText(/Huỷ hết hoá đơn của hợp đồng trước/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Xoá hợp đồng' })).not.toBeInTheDocument()
  })
})

describe('khách thuê và CCCD (PM06, PF08, mục 17.8)', () => {
  const tenantApi = {
    ...leaseFormApi,
    [`GET ${api}/rooms/14`]: ok(leasedRoom),
    [`GET ${api}/tenants/5`]: ok(khoiDetail),
  }

  it('số CCCD bị che đến khi bấm Hiện; ảnh lấy từ đường dẫn có kiểm tra quyền', async () => {
    fakeApi(tenantApi)
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14/tenants/5`)

    const idNumber = await screen.findByLabelText('Số CCCD')
    expect(idNumber).toHaveValue('079 096 ••• •••')
    fireEvent.click(screen.getByRole('button', { name: 'Hiện số CCCD' }))
    expect(idNumber).toHaveValue('079096001234')
    expect(screen.getByRole('img', { name: 'Ảnh mặt trước' }).getAttribute('src')).toContain(
      `${api}/tenants/5/documents/FRONT?v=`,
    )
    expect(screen.getByText('Chưa có ảnh')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Nguyễn Thị Hằng.*Thiếu CCCD/ })).toBeInTheDocument()
  })

  it('không sửa số CCCD thì gửi lại đúng số cũ, không gửi số đã che', async () => {
    const fetchMock = fakeApi({ ...tenantApi, [`PUT ${api}/tenants/5`]: noContentResponse })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14/tenants/5`)
    await screen.findByLabelText('Số CCCD')

    type('Điện thoại', '0909 000 111')
    fireEvent.click(screen.getByRole('button', { name: 'Lưu khách thuê' }))

    expect(await screen.findByText('Đã lưu khách thuê.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'PUT', `${api}/tenants/5`)).toEqual({
      fullName: 'Võ Minh Khôi',
      phone: '0909 000 111',
      birthDate: '1996-03-12',
      idNumber: '079096001234',
    })
  })

  it('ảnh gửi lỗi sau khi đã thêm khách: bấm lại không thêm người thứ hai', async () => {
    const photo = vi.fn(() => problemResponse(400, 'DOCUMENT_IMAGE_TOO_LARGE'))
    const fetchMock = fakeApi({
      ...tenantApi,
      [`POST ${api}/tenants`]: () => jsonResponse(201, { id: 7 }),
      [`PUT ${api}/tenants/7`]: noContentResponse,
      [`PUT ${api}/tenants/7/documents/BACK`]: photo,
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14/tenants/5`)
    fireEvent.click(await screen.findByRole('link', { name: '+ Thêm người ở cùng' }))
    await screen.findByRole('heading', { name: 'Thêm người ở cùng' })
    type(/Họ tên/, 'Lê Văn Ba')
    fireEvent.change(screen.getByLabelText('Chọn ảnh mặt sau'), {
      target: { files: [new File(['ảnh'], 'sau.jpg', { type: 'image/jpeg' })] },
    })
    await screen.findByText('Đã chọn, bấm Lưu để gửi')

    fireEvent.click(screen.getByRole('button', { name: 'Lưu khách thuê' }))
    expect(await screen.findByText('Ảnh quá 2 MB. Chọn ảnh khác')).toBeInTheDocument()
    photo.mockImplementation(noContentResponse)
    fireEvent.click(screen.getByRole('button', { name: 'Lưu khách thuê' }))

    expect(await screen.findByRole('heading', { name: 'Khách thuê' })).toBeInTheDocument()
    const created = fetchMock.mock.calls.filter(([, init]) => init?.method === 'POST')
    expect(created).toHaveLength(1)
    expect(sentBody(fetchMock, 'POST', `${api}/tenants`)).toMatchObject({ coOccupantOfLeaseId: 9 })
  })

  it('chưa rõ đã lưu khách chưa: bấm lại gửi đúng mã cũ', async () => {
    const create = vi.fn((): Response => {
      // Đã hỏi lại quá 15 giây
      vi.setSystemTime(Date.now() + 16_000)
      return problemResponse(503, 'SERVICE_UNAVAILABLE')
    })
    const fetchMock = fakeApi({ ...tenantApi, [`POST ${api}/tenants`]: create })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14/tenants/5`)
    fireEvent.click(await screen.findByRole('link', { name: '+ Thêm người ở cùng' }))
    await screen.findByRole('heading', { name: 'Thêm người ở cùng' })
    type(/Họ tên/, 'Lê Văn Ba')

    fireEvent.click(screen.getByRole('button', { name: 'Lưu khách thuê' }))
    expect(await screen.findByText(/Chưa rõ khách thuê đã lưu chưa/)).toBeInTheDocument()
    create.mockImplementation(() => jsonResponse(201, { id: 7 }))
    fireEvent.click(screen.getByRole('button', { name: 'Lưu khách thuê' }))

    expect(await screen.findByRole('heading', { name: 'Khách thuê' })).toBeInTheDocument()
    const keys = fetchMock.mock.calls
      .filter(([, init]) => init?.method === 'POST')
      .map(
        ([, init]) =>
          (JSON.parse(init?.body as string) as { idempotencyKey: string }).idempotencyKey,
      )
    expect(keys.length).toBeGreaterThan(1)
    expect(new Set(keys).size).toBe(1)
  })

  it('file không phải ảnh thì báo, không gửi', async () => {
    fakeApi(tenantApi)
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14/tenants/5`)

    fireEvent.change(await screen.findByLabelText('Đổi ảnh mặt trước'), {
      target: { files: [new File(['x'], 'a.pdf', { type: 'application/pdf' })] },
    })

    expect(await screen.findByText(/Không đọc được ảnh này/)).toBeInTheDocument()
  })

  it('bỏ người ở cùng phải xác nhận', async () => {
    const remove = vi.fn(noContentResponse)
    fakeApi({
      ...tenantApi,
      [`GET ${api}/tenants/6`]: ok({ ...khoiDetail, id: 6, fullName: 'Nguyễn Thị Hằng' }),
      [`DELETE ${api}/leases/9/occupants/6`]: remove,
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/14/tenants/6`)

    fireEvent.click(await screen.findByRole('button', { name: 'Không ở phòng này nữa' }))
    expect(remove).not.toHaveBeenCalled()
    fireEvent.click(screen.getByRole('button', { name: 'Bỏ khỏi phòng' }))

    expect(await screen.findByText(/Hằng không còn ở phòng 104/)).toBeInTheDocument()
  })
})

describe('danh sách phòng có khách (PM02)', () => {
  it('tìm theo tên khách không dấu; hợp đồng cũ có ngày hết hạn thì không báo nữa', async () => {
    const summary = {
      mainTenantName: 'Bùi Đức Long',
      occupantCount: 1,
      vehicleCount: 0,
      startDate: '2026-01-16',
      endDate: '2027-01-05',
    }
    fakeApi({
      'GET /api/rental/access': ok(access),
      [`GET ${api}/rooms`]: ok([
        { ...vacantRoom, lease: null },
        { ...vacantRoom, id: 16, code: '106', status: 'OCCUPIED', lease: summary },
      ]),
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms`)

    expect(await screen.findByRole('link', { name: /Bùi Đức Long/ })).toBeInTheDocument()
    expect(screen.queryByText(/Hết hạn/)).not.toBeInTheDocument()
    type('Tìm phòng, tên khách', 'duc long')
    expect(screen.queryByRole('link', { name: /Phòng 104/ })).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Bùi Đức Long/ })).toBeInTheDocument()
  })
})

describe('cách hiện ngày, số của khách thuê', () => {
  it('che số điện thoại, số CCCD; không có xe thì không ghi xe', () => {
    expect(maskPhone('0909123412')).toBe('0909 *** 412')
    expect(maskIdNumber('079096001234')).toBe('079 096 ••• •••')
    expect(maskIdNumber('123456789')).toBe('123 456 •••')
    expect(occupancyOf({ occupantCount: 3, vehicleCount: 0 })).toBe('3 người')
  })
})
