import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import { fakeApi, jsonResponse, problemResponse } from '../../../test/fakeApi'
import { renderApp } from '../../../test/renderApp'
import { formatPeriod, shiftPeriod } from '../billing/billingPeriod'

const blockA = { id: 1, code: 'KA', name: 'Khu A', underMaintenanceSince: null }
const blockB = { id: 2, code: 'KB', name: 'Khu B', underMaintenanceSince: null }
const managerAccess = { isSuperAdmin: false, properties: [blockA] }
const superAdminAccess = { isSuperAdmin: true, properties: [blockA, blockB] }

const thisMonth = vietnamDateOf(new Date()).slice(0, 7)

// Số của bản thiết kế PM13
const reportOfA = {
  propertyId: 1,
  propertyCode: 'KA',
  propertyName: 'Khu A',
  revenue: {
    rent: 24000000,
    electricity: 4200000,
    water: 950000,
    service: 1700000,
    other: 600000,
    total: 31450000,
  },
  billCount: 9,
  receivedAmount: 25262500,
  debtAmount: 6187500,
  expenseAmount: 2350000,
  depositHeld: 24500000,
  profit: 29100000,
}
const reportOfB = {
  propertyId: 2,
  propertyCode: 'KB',
  propertyName: 'Khu B',
  revenue: {
    rent: 21500000,
    electricity: 3200000,
    water: 900000,
    service: 1500000,
    other: 200000,
    total: 27300000,
  },
  billCount: 9,
  receivedAmount: 27300000,
  debtAmount: 0,
  expenseAmount: 1200000,
  depositHeld: 22000000,
  profit: 26100000,
}

const overviewOfA = {
  period: thisMonth,
  // Nợ của hoá đơn tháng (báo cáo) khác nợ của khách đang thuê (thẻ Còn nợ)
  report: { ...reportOfA, debtAmount: 900000 },
  occupiedRoomCount: 9,
  rentableRoomCount: 11,
  fundBalance: 31262500,
  unreadRoomCount: 3,
  billingDay: null,
  indebtedRooms: [
    { roomId: 11, roomCode: '101', debtAmount: 1187500 },
    { roomId: 12, roomCode: '102', debtAmount: 5000000 },
  ],
  expiringLeases: [
    { roomId: 13, roomCode: '103', endDate: '2020-01-05' },
    { roomId: 14, roomCode: '106', endDate: '2999-01-15' },
  ],
  vacantRooms: [{ roomId: 15, roomCode: '206' }],
}

/** Số tiền ghi bên phải một dòng hay trong một ô số. */
function valueOf(label: string): string {
  const term = screen.getByText(label, { selector: 'dt' })
  return term.nextElementSibling?.textContent ?? ''
}

function showDesktopLayout() {
  vi.stubGlobal('matchMedia', () => Object.assign(new EventTarget(), { matches: true }))
}

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('tổng quan khu (PM01)', () => {
  it('hiện số của tháng và việc cần làm, mỗi việc dẫn tới chỗ làm (PF18, PF19)', async () => {
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, managerAccess),
      'GET /api/rental/properties/1/overview': () => jsonResponse(200, overviewOfA),
    })

    renderApp('PROPERTY_MANAGER', '/rental/properties/1')

    await screen.findByRole('heading', { name: 'Cần làm' })
    expect(valueOf('Doanh thu')).toBe('31.450.000đ')
    expect(valueOf('Đã thu trong tháng')).toBe('25.262.500đ')
    expect(valueOf('Còn nợ')).toBe('6.187.500đ')
    expect(valueOf('Lấp đầy')).toBe('9/11 phòng')
    expect(screen.getByText('82%, không tính phòng đang sửa')).toBeInTheDocument()
    expect(valueOf('Số dư quỹ')).toBe('31.262.500đ')

    const [year = 0, month = 0] = thisMonth.split('-').map(Number)
    const lastDay = new Date(Date.UTC(year, month, 0)).getUTCDate()
    expect(
      screen.getByRole('link', {
        name: `3 phòng chưa chốt chỉ số tháng ${formatPeriod(thisMonth)} (ngày làm hoá đơn: ${String(lastDay)}/${thisMonth.slice(5)})`,
      }),
    ).toHaveAttribute('href', '/rental/properties/1/meter-readings')
    expect(screen.getByRole('link', { name: 'Phòng 102 còn nợ 5.000.000đ' })).toHaveAttribute(
      'href',
      '/rental/properties/1/rooms/12',
    )
    expect(screen.getByRole('link', { name: /phòng 103 đã hết hạn từ 05\/01\/2020/ })).toBeVisible()
    expect(screen.getByRole('link', { name: /phòng 106 hết hạn 15\/01\/2999/ })).toBeVisible()
    expect(screen.getByRole('link', { name: /phòng trống: 206/ })).toBeVisible()
    expect(screen.queryByRole('heading', { name: 'Tất cả nhà trọ' })).not.toBeInTheDocument()
  })

  it('không còn việc gì thì nói rõ', async () => {
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, managerAccess),
      'GET /api/rental/properties/1/overview': () =>
        jsonResponse(200, {
          ...overviewOfA,
          unreadRoomCount: 0,
          indebtedRooms: [],
          expiringLeases: [],
          vacantRooms: [],
        }),
    })

    renderApp('PROPERTY_MANAGER', '/rental/properties/1/overview')

    expect(await screen.findByText('Không có việc nào cần làm.')).toBeInTheDocument()
  })

  it('cấp cao nhất có thêm dòng tổng các khu', async () => {
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'GET /api/rental/properties/1/overview': () => jsonResponse(200, overviewOfA),
      [`GET /api/rental/admin/report?period=${thisMonth}`]: () =>
        jsonResponse(200, { period: thisMonth, properties: [reportOfA, reportOfB] }),
    })

    renderApp('SUPER_ADMIN', '/rental/properties/1/overview')

    expect(await screen.findByText('58.750.000đ')).toBeInTheDocument()
    expect(screen.getByText('52.562.500đ')).toBeInTheDocument()
  })
})

describe('báo cáo khu (PM13)', () => {
  it('hiện doanh thu theo khoản, chi phí, lợi nhuận; đổi được tháng (PF07, PF17)', async () => {
    const previousMonth = shiftPeriod(thisMonth, -1)
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, managerAccess),
      [`GET /api/rental/properties/1/report?period=${thisMonth}`]: () =>
        jsonResponse(200, reportOfA),
      [`GET /api/rental/properties/1/report?period=${previousMonth}`]: () =>
        jsonResponse(200, { ...reportOfA, expenseAmount: 41450000, profit: -10000000 }),
    })

    renderApp('PROPERTY_MANAGER', '/rental/properties/1/report')

    await screen.findByRole('heading', { name: 'Doanh thu theo khoản' })
    expect(valueOf('Tiền phòng')).toBe('24.000.000đ')
    expect(valueOf('Khác (bồi thường, bớt)')).toBe('600.000đ')
    expect(valueOf('Doanh thu')).toBe('31.450.000đ')
    expect(valueOf('Chi phí (phiếu chi)')).toBe('2.350.000đ')
    expect(valueOf('Lợi nhuận')).toBe('29.100.000đ')
    expect(valueOf('Cọc đang giữ hiện nay')).toBe('24.500.000đ')
    expect(screen.queryByRole('link', { name: 'Báo cáo tất cả nhà trọ' })).not.toBeInTheDocument()

    fireEvent.change(screen.getByRole('combobox', { name: 'Tháng' }), {
      target: { value: previousMonth },
    })

    await waitFor(() => {
      expect(valueOf('Lợi nhuận')).toBe('−10.000.000đ')
    })
  })

  it('xuất Excel đúng tháng đang xem; lỗi thì báo và bấm lại được (PF23)', async () => {
    vi.stubGlobal(
      'URL',
      Object.assign(URL, { createObjectURL: vi.fn(() => 'blob:x'), revokeObjectURL: vi.fn() }),
    )
    const clickLink = vi
      .spyOn(HTMLAnchorElement.prototype, 'click')
      .mockImplementation(() => undefined)
    let attempts = 0
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, managerAccess),
      'GET /api/rental/properties/1/report?period=2026-11': () => jsonResponse(200, reportOfA),
      'GET /api/rental/properties/1/report/excel?period=2026-11': () => {
        attempts += 1
        return attempts === 1 ? problemResponse(500, 'UNEXPECTED') : new Response('xlsx')
      },
    })

    renderApp('PROPERTY_MANAGER', '/rental/properties/1/report?period=2026-11')
    fireEvent.click(await screen.findByRole('button', { name: 'Xuất Excel' }))
    expect(await screen.findByRole('alert')).toBeInTheDocument()
    expect(clickLink).not.toHaveBeenCalled()
    fireEvent.click(screen.getByRole('button', { name: 'Xuất Excel' }))

    await waitFor(() => {
      expect(clickLink).toHaveBeenCalledOnce()
    })
    clickLink.mockRestore()
  })

  it('máy tính có bảng tỉ lệ từng khoản', async () => {
    showDesktopLayout()
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, managerAccess),
      [`GET /api/rental/properties/1/report?period=${thisMonth}`]: () =>
        jsonResponse(200, reportOfA),
    })

    renderApp('PROPERTY_MANAGER', '/rental/properties/1/report')

    expect(
      await screen.findByRole('row', { name: 'Tiền phòng 24.000.000đ 76,3%' }),
    ).toBeInTheDocument()
    expect(screen.getByRole('row', { name: 'Điện 4.200.000đ 13,4%' })).toBeInTheDocument()
  })
})

describe('báo cáo tất cả nhà trọ (PM13, cấp cao nhất)', () => {
  it('dòng tổng bằng cộng từng khu (PNT07)', async () => {
    showDesktopLayout()
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      [`GET /api/rental/admin/report?period=${thisMonth}`]: () =>
        jsonResponse(200, { period: thisMonth, properties: [reportOfA, reportOfB] }),
    })

    renderApp('SUPER_ADMIN', '/rental/admin/report')

    expect(
      await screen.findByRole('row', {
        name: 'Tổng 2 nhà trọ 58.750.000đ 52.562.500đ 6.187.500đ 3.550.000đ 55.200.000đ 46.500.000đ',
      }),
    ).toBeInTheDocument()
    expect(
      screen.getByRole('row', { name: 'Tiền phòng 24.000.000đ 21.500.000đ 45.500.000đ' }),
    ).toBeInTheDocument()
    expect(within(screen.getByRole('main')).getByRole('link', { name: 'Khu B' })).toHaveAttribute(
      'href',
      `/rental/properties/2/report?period=${thisMonth}`,
    )

    fireEvent.change(screen.getByLabelText('Tìm nhà trọ'), { target: { value: 'khu b' } })
    expect(screen.queryByRole('link', { name: 'Khu A' })).not.toBeInTheDocument()
    expect(screen.getByRole('row', { name: /^Tổng 1 nhà trọ/ })).toBeInTheDocument()
  })

  it('quản lý khu mở thẳng đường dẫn thì báo không có quyền, không gọi API', async () => {
    const fetchMock = fakeApi({ 'GET /api/rental/access': () => jsonResponse(200, managerAccess) })

    renderApp('PROPERTY_MANAGER', '/rental/admin/report')

    expect(await screen.findByRole('heading', { name: 'Không có quyền' })).toBeInTheDocument()
    expect(fetchMock.mock.calls.map(([input]) => input)).not.toContainEqual(
      expect.stringContaining('/admin/report'),
    )
  })
})
