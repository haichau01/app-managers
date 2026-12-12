import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  fakeApi,
  jsonResponse,
  noContentResponse,
  problemResponse,
  sentBody,
} from '../../../test/fakeApi'
import { renderApp } from '../../../test/renderApp'
import type { BillDetail, BillLine } from '../rentalApi'
import { billRowsOf } from './billLines'
import { shiftPeriod } from './billingPeriod'

const api = '/api/rental/properties/1'
const page = '/rental/properties/1'
const access = {
  isSuperAdmin: false,
  properties: [{ id: 1, code: 'KA', name: 'Khu A', underMaintenanceSince: null }],
}
const row101 = {
  leaseId: 9,
  roomId: 11,
  roomCode: '101',
  mainTenantName: 'Phạm Văn Tùng',
  previous: { readOn: '2026-11-30', electricityReading: '1250', waterReading: '85' },
  current: null,
  billId: null,
  isLocked: false,
}
const row203 = {
  ...row101,
  leaseId: 10,
  roomCode: '203',
  previous: { readOn: '2026-11-30', electricityReading: '9950', waterReading: '64' },
}
const row204 = { ...row101, leaseId: 12, roomCode: '204' }
const billedRow = {
  ...row101,
  leaseId: 13,
  roomCode: '205',
  current: {
    electricity: { reading: '1300', oldMeterFinal: null, newMeterStart: null },
    water: { reading: '86', oldMeterFinal: null, newMeterStart: null },
  },
  billId: 70,
  isLocked: true,
}
const sheet = {
  period: '2026-12',
  electricityPrice: 3500,
  waterPricing: 'PER_CUBIC_METER',
  waterPrice: 15000,
  rows: [row101, row203, row204, billedRow],
}
const emptyLine: BillLine = {
  kind: 'RENT',
  description: 'Tiền phòng',
  quantity: '31',
  unit: 'DAY',
  unitPrice: 2500000,
  lineAmount: 2500000,
  previousReading: null,
  currentReading: null,
  oldMeterFinal: null,
  newMeterStart: null,
}
// Ví dụ 1 mục 17.6
const bill: BillDetail = {
  id: 71,
  code: 'KA-HD00012',
  period: '2026-12',
  roomId: 11,
  roomCode: '101',
  mainTenantName: 'Phạm Văn Tùng',
  lines: [
    emptyLine,
    {
      ...emptyLine,
      kind: 'ELECTRICITY',
      description: 'Điện',
      quantity: '120',
      unit: 'KILOWATT_HOUR',
      unitPrice: 3500,
      lineAmount: 420000,
      previousReading: '1250',
      currentReading: '1370',
    },
    {
      ...emptyLine,
      kind: 'WATER',
      description: 'Nước',
      quantity: '6.5',
      unit: 'CUBIC_METER',
      unitPrice: 15000,
      lineAmount: 97500,
      previousReading: '85',
      currentReading: '91.5',
    },
    serviceLine('Wifi', '1', 'ROOM', 50000),
    serviceLine('Rác', '1', 'ROOM', 20000),
    serviceLine('Giữ xe', '1', 'VEHICLE', 100000),
  ],
  totalAmount: 3187500,
  status: 'ACTIVE',
  createdAt: '2026-12-31T01:15:00Z',
  createdByName: 'Trần Minh',
  cancelReason: null,
  cancelledByName: null,
  cancelledAt: null,
}

function serviceLine(
  description: string,
  quantity: string,
  unit: BillLine['unit'],
  unitPrice: number,
): BillLine {
  const lineAmount = unitPrice * Number(quantity)
  return { ...emptyLine, kind: 'SERVICE', description, quantity, unit, unitPrice, lineAmount }
}

const ok = (body: unknown) => () => jsonResponse(200, body)
const accessApi = { 'GET /api/rental/access': ok(access) }
const sheetApi = { ...accessApi, [`GET ${api}/meter-sheet?period=2026-12`]: ok(sheet) }
const listApi = {
  ...accessApi,
  [`GET ${api}/bills?period=2026-12`]: ok([bill]),
  [`GET ${api}/bills/71`]: ok(bill),
}

function type(label: string, value: string) {
  const input = screen.getByLabelText(label)
  fireEvent.focus(input)
  fireEvent.change(input, { target: { value } })
  fireEvent.blur(input)
}

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'], now: new Date('2026-12-31T03:00:00Z') })
})

afterEach(() => {
  vi.useRealTimers()
  vi.unstubAllGlobals()
})

describe('chốt chỉ số và tạo hoá đơn (PM08, PF03, PF04, PF20)', () => {
  it('chỉ gửi phòng đủ số, kèm thay đồng hồ, rồi sang hoá đơn của tháng', async () => {
    const fetchMock = fakeApi({
      ...sheetApi,
      ...listApi,
      [`POST ${api}/bills`]: ok([
        { id: 71, code: 'KA-HD00012' },
        { id: 72, code: 'KA-HD00013' },
      ]),
    })
    const router = renderApp('PROPERTY_MANAGER', `${page}/meter-readings`)
    expect(await screen.findByText(/đã nhập 1\/4 phòng/)).toBeInTheDocument()

    type('Số mới điện phòng 101', '1.370')
    type('Số mới nước phòng 101', '91,5')
    expect(screen.getByText('Dùng 120 kWh · 6,5 m³')).toBeInTheDocument()

    type('Số mới điện phòng 203', '35')
    type('Số mới nước phòng 203', '69,5')
    fireEvent.click(screen.getByRole('button', { name: 'Thay đồng hồ điện phòng 203' }))
    type('Số cuối đồng hồ cũ, điện phòng 203', '9.990')
    expect(screen.getByText('Dùng 75 kWh · 5,5 m³')).toBeInTheDocument()
    expect(screen.getByText(/đã nhập 3\/4 phòng/)).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Lưu và tạo hoá đơn' }))

    expect(await screen.findByText('Đã tạo 2 hoá đơn tháng 12/2026.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe(`${page}/bills`)
    expect(sentBody(fetchMock, 'POST', `${api}/bills`)).toEqual({
      period: '2026-12',
      readings: [
        {
          leaseId: 9,
          electricity: { reading: '1370', oldMeterFinal: null, newMeterStart: null },
          water: { reading: '91.5', oldMeterFinal: null, newMeterStart: null },
        },
        {
          leaseId: 10,
          electricity: { reading: '35', oldMeterFinal: '9990', newMeterStart: '0' },
          water: { reading: '69.5', oldMeterFinal: null, newMeterStart: null },
        },
      ],
    })
  })

  it('số nhỏ hơn số cũ chỉ báo khi đã rời ô, và chặn lưu', async () => {
    const fetchMock = fakeApi(sheetApi)
    renderApp('PROPERTY_MANAGER', `${page}/meter-readings`)
    const input = await screen.findByLabelText('Số mới điện phòng 101')

    fireEvent.focus(input)
    fireEvent.change(input, { target: { value: '13' } })
    expect(screen.queryByText(/Số mới nhỏ hơn số cũ/)).not.toBeInTheDocument()
    fireEvent.blur(input)
    expect(screen.getByText(/Số mới nhỏ hơn số cũ/)).toBeInTheDocument()

    fireEvent.change(input, { target: { value: '1370' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu và tạo hoá đơn' }))

    // Còn thiếu số nước
    expect(screen.getByText(/Nhập nốt số/)).toBeInTheDocument()
    expect(screen.getByLabelText('Số mới nước phòng 101')).toHaveFocus()
    expect(sentBody(fetchMock, 'POST', `${api}/bills`)).toBeUndefined()
  })

  it('phím Tiếp sang ô kế, bỏ qua phòng đã có hoá đơn', async () => {
    fakeApi(sheetApi)
    renderApp('PROPERTY_MANAGER', `${page}/meter-readings`)
    const electricity = await screen.findByLabelText('Số mới điện phòng 204')
    const water = screen.getByLabelText('Số mới nước phòng 204')

    electricity.focus()
    fireEvent.keyDown(electricity, { key: 'Enter' })
    expect(water).toHaveFocus()
    fireEvent.keyDown(water, { key: 'Enter' })
    expect(document.body).toHaveFocus()
    expect(screen.getByLabelText('Số mới điện phòng 205')).toHaveAttribute('readonly')
    expect(screen.getByRole('link', { name: 'Xem hoá đơn' })).toHaveAttribute(
      'href',
      `${page}/bills/70`,
    )
  })

  it('khu khoán nước thì chỉ nhập điện', async () => {
    const fetchMock = fakeApi({
      ...listApi,
      [`GET ${api}/meter-sheet?period=2026-12`]: ok({
        ...sheet,
        waterPricing: 'PER_ROOM',
        rows: [{ ...row101, previous: { ...row101.previous, waterReading: null } }],
      }),
      [`POST ${api}/bills`]: ok([{ id: 71, code: 'KA-HD00012' }]),
    })
    renderApp('PROPERTY_MANAGER', `${page}/meter-readings`)
    await screen.findByLabelText('Số mới điện phòng 101')
    expect(screen.queryByLabelText(/nước phòng/)).not.toBeInTheDocument()

    type('Số mới điện phòng 101', '1370')
    fireEvent.click(screen.getByRole('button', { name: 'Lưu và tạo hoá đơn' }))

    await waitFor(() => {
      expect(sentBody(fetchMock, 'POST', `${api}/bills`)).toMatchObject({
        readings: [{ leaseId: 9, water: null }],
      })
    })
  })

  it('máy khác vừa làm hoá đơn thì báo và giữ số đang gõ của phòng khác', async () => {
    fakeApi({
      ...sheetApi,
      [`POST ${api}/bills`]: () => problemResponse(409, 'METER_READING_LOCKED'),
    })
    renderApp('PROPERTY_MANAGER', `${page}/meter-readings`)
    await screen.findByLabelText('Số mới điện phòng 101')
    type('Số mới điện phòng 101', '1370')
    type('Số mới nước phòng 101', '91,5')

    fireEvent.click(screen.getByRole('button', { name: 'Lưu và tạo hoá đơn' }))

    expect(await screen.findByText(/Có phòng đã có hoá đơn tháng này/)).toBeInTheDocument()
    expect(screen.getByLabelText('Số mới điện phòng 101')).toHaveValue('1370')
  })
})

describe('hoá đơn tháng (PM09, PM10)', () => {
  it('danh sách có tổng, mở chi tiết ra đúng ví dụ 1', async () => {
    fakeApi(listApi)
    renderApp('PROPERTY_MANAGER', `${page}/bills?period=2026-12`)

    fireEvent.click(await screen.findByRole('link', { name: /Phòng ?101/ }))

    expect(await screen.findByRole('heading', { name: 'KA-HD00012' })).toBeInTheDocument()
    expect(screen.getByText('Phòng 101 · Tháng 12/2026')).toBeInTheDocument()
    expect(screen.getByText('1.250 → 1.370 = 120 kWh × 3.500')).toBeInTheDocument()
    expect(screen.getByText('85,0 → 91,5 = 6,5 m³ × 15.000')).toBeInTheDocument()
    expect(screen.getByText('Wifi 50.000 · Rác 20.000 · Giữ xe 100.000 × 1')).toBeInTheDocument()
    expect(screen.getByText('170.000đ')).toBeInTheDocument()
    expect(screen.getByText('3.187.500đ')).toBeInTheDocument()
  })

  it('thêm khoản cộng, thiếu số tiền thì chưa gửi', async () => {
    const fetchMock = fakeApi({
      ...listApi,
      [`PUT ${api}/bills/71/adjustments`]: () => noContentResponse(),
    })
    renderApp('PROPERTY_MANAGER', `${page}/bills/71`)
    fireEvent.click(await screen.findByRole('button', { name: 'Khoản cộng, trừ' }))
    const sheetDialog = screen.getByRole('dialog', { name: 'Khoản cộng, trừ' })
    fireEvent.change(within(sheetDialog).getByLabelText(/Nội dung/), {
      target: { value: ' Sửa khoá ' },
    })
    fireEvent.click(within(sheetDialog).getByRole('button', { name: 'Lưu khoản cộng, trừ' }))
    expect(within(sheetDialog).getByText('Nhập số tiền lớn hơn 0')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'PUT', `${api}/bills/71/adjustments`)).toBeUndefined()

    fireEvent.change(within(sheetDialog).getByLabelText(/Số tiền/), { target: { value: '200000' } })
    fireEvent.click(within(sheetDialog).getByRole('button', { name: 'Lưu khoản cộng, trừ' }))

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
    expect(sentBody(fetchMock, 'PUT', `${api}/bills/71/adjustments`)).toEqual({
      adjustments: [{ kind: 'ADDITION', description: 'Sửa khoá', amount: 200000 }],
    })
  })

  it('huỷ hoá đơn cần lý do; hoá đơn đã huỷ chỉ còn để xem', async () => {
    const cancelled = {
      ...bill,
      status: 'CANCELLED',
      cancelReason: 'Nhập sai số',
      cancelledByName: 'Trần Minh',
      cancelledAt: '2026-12-31T02:00:00Z',
    }
    let current: unknown = bill
    const fetchMock = fakeApi({
      ...accessApi,
      [`GET ${api}/bills/71`]: () => jsonResponse(200, current),
      [`POST ${api}/bills/71/cancel`]: () => {
        current = cancelled
        return noContentResponse()
      },
    })
    renderApp('PROPERTY_MANAGER', `${page}/bills/71`)
    fireEvent.click(await screen.findByRole('button', { name: 'Huỷ hoá đơn' }))
    fireEvent.change(screen.getByLabelText(/Lý do huỷ/), { target: { value: 'Nhập sai số' } })
    fireEvent.click(screen.getByRole('button', { name: 'Xác nhận huỷ' }))

    expect(await screen.findByText(/Hoá đơn đã huỷ lúc 31\/12\/2026 09:00/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Huỷ hoá đơn' })).not.toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', `${api}/bills/71/cancel`)).toEqual({ reason: 'Nhập sai số' })
  })

  it('tháng chưa có hoá đơn thì dẫn sang chốt chỉ số', async () => {
    fakeApi({ ...accessApi, [`GET ${api}/bills?period=2026-11`]: ok([]) })
    renderApp('PROPERTY_MANAGER', `${page}/bills?period=2026-11`)

    expect(await screen.findByRole('link', { name: 'Chốt chỉ số và tạo hoá đơn' })).toHaveAttribute(
      'href',
      `${page}/meter-readings/2026-11`,
    )
  })
})

describe('cách viết các dòng', () => {
  it('vào giữa tháng, thay đồng hồ, khoản trừ', () => {
    const rows = billRowsOf({
      ...bill,
      lines: [
        { ...emptyLine, quantity: '22', lineAmount: 1774194 },
        {
          ...emptyLine,
          kind: 'ELECTRICITY',
          description: 'Điện',
          quantity: '75',
          unit: 'KILOWATT_HOUR',
          unitPrice: 3500,
          lineAmount: 262500,
          previousReading: '9950',
          currentReading: '35',
          oldMeterFinal: '9990',
          newMeterStart: '0',
        },
        {
          ...emptyLine,
          kind: 'DEDUCTION',
          description: 'Bớt',
          quantity: null,
          unit: null,
          unitPrice: null,
          lineAmount: 50000,
        },
      ],
    })

    expect(rows.map((line) => line.note)).toEqual([
      '22/31 ngày × 2.500.000',
      '9.950 → 9.990, đồng hồ mới 0 → 35 = 75 kWh × 3.500',
      'Khoản trừ',
    ])
    expect(rows[2]?.amount).toBe(-50000)
  })

  it('tháng trước, tháng sau qua năm', () => {
    expect(shiftPeriod('2026-12', 1)).toBe('2027-01')
    expect(shiftPeriod('2027-01', -1)).toBe('2026-12')
  })
})
