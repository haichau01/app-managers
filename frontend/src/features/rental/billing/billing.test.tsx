import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  fakeApi,
  jsonResponse,
  noContentResponse,
  problemResponse,
  sentBody,
} from '../../../test/fakeApi'
import { showOnDesktop } from '../../../test/showOnDesktop'
import { renderApp } from '../../../test/renderApp'
import type { BillDetail, BillLine } from '../rentalApi'
import { createBillImage, drawBillCanvas, wrapText } from './billImage'
import { billRowsOf } from './billLines'
import { shiftPeriod } from './billingPeriod'

// jsdom không có canvas: hình vẽ kiểm tra bằng mắt trên trình duyệt thật
vi.mock('./billImage', async (importOriginal) => ({
  ...(await importOriginal<typeof import('./billImage')>()),
  createBillImage: vi.fn(() => Promise.resolve(new Blob(['ảnh'], { type: 'image/png' }))),
  drawBillCanvas: vi.fn(() => Promise.resolve(document.createElement('canvas'))),
}))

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
  paidAmount: 0,
  debtAmount: 3187500,
  previousDebt: 0,
  leaseDebt: 3187500,
  leaseId: 9,
  isFinal: false,
  isLeaseEnded: false,
  depositDeducted: 0,
  status: 'ACTIVE',
  createdAt: '2026-12-31T01:15:00Z',
  createdByName: 'Trần Minh',
  cancelReason: null,
  cancelledByName: null,
  cancelledAt: null,
}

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
    expect(await screen.findByText(/đã nhập 1\/4/)).toBeInTheDocument()

    type('Số mới điện phòng 101', '1.370')
    type('Số mới nước phòng 101', '91,5')
    expect(screen.getByText('Dùng 120 kWh · 6,5 m³')).toBeInTheDocument()

    type('Số mới điện phòng 203', '35')
    type('Số mới nước phòng 203', '69,5')
    fireEvent.click(screen.getByRole('button', { name: 'Thay đồng hồ điện phòng 203' }))
    type('Số cuối đồng hồ cũ, điện phòng 203', '9.990')
    expect(screen.getByText('Dùng 75 kWh · 5,5 m³')).toBeInTheDocument()
    expect(screen.getByText(/đã nhập 3\/4/)).toBeInTheDocument()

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

  it('tìm phòng chỉ ẩn bớt dòng: lưu vẫn tính phòng đang ẩn, phòng sai bị ẩn thì hiện lại', async () => {
    const fetchMock = fakeApi({
      ...sheetApi,
      ...listApi,
      [`POST ${api}/bills`]: ok([{ id: 71, code: 'KA-HD00012' }]),
    })
    renderApp('PROPERTY_MANAGER', `${page}/meter-readings`)
    await screen.findByLabelText('Số mới điện phòng 101')
    type('Số mới điện phòng 101', '1370')

    type('Tìm phòng, tên khách', '203')
    expect(screen.queryByLabelText('Số mới điện phòng 101')).not.toBeInTheDocument()
    expect(screen.getByText(/đã nhập 1\/4/)).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Lưu và tạo hoá đơn' }))
    expect(screen.getByLabelText('Số mới nước phòng 101')).toHaveFocus()
    expect(sentBody(fetchMock, 'POST', `${api}/bills`)).toBeUndefined()

    type('Số mới nước phòng 101', '91,5')
    type('Tìm phòng, tên khách', '203')
    expect(screen.getByText(/cả những phòng đủ số đang ẩn/)).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Lưu và tạo hoá đơn' }))
    expect(await screen.findByText('Đã tạo 1 hoá đơn tháng 12/2026.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', `${api}/bills`)).toMatchObject({
      readings: [{ leaseId: 9 }],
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

  it('xem trước: hiện hoá đơn máy chủ tính, chưa ghi gì; bấm Tạo mới ghi', async () => {
    const fetchMock = fakeApi({
      ...sheetApi,
      ...listApi,
      [`POST ${api}/bills/preview`]: ok([
        { leaseId: 9, roomCode: '101', lines: bill.lines, totalAmount: bill.totalAmount },
      ]),
      [`POST ${api}/bills`]: ok([{ id: 71, code: 'KA-HD00012' }]),
    })
    renderApp('PROPERTY_MANAGER', `${page}/meter-readings`)
    await screen.findByLabelText('Số mới điện phòng 101')
    type('Số mới điện phòng 101', '1370')
    type('Số mới nước phòng 101', '91,5')

    fireEvent.click(screen.getByRole('button', { name: 'Xem trước' }))

    const preview = await screen.findByRole('dialog', { name: /Xem trước hoá đơn/ })
    expect(within(preview).getByText('3.187.500đ')).toBeInTheDocument()
    const createCalls = () => fetchMock.mock.calls.filter(([url]) => url === `${api}/bills`)
    expect(createCalls()).toHaveLength(0)

    fireEvent.click(within(preview).getByRole('button', { name: 'Tạo 1 hoá đơn' }))
    await waitFor(() => {
      expect(sentBody(fetchMock, 'POST', `${api}/bills`)).toMatchObject({
        readings: [{ leaseId: 9 }],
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
    // Tổng và Còn nợ
    expect(screen.getAllByText('3.187.500đ')).toHaveLength(2)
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
      totalAmount: 3187500,
      adjustments: [{ kind: 'ADDITION', description: 'Sửa khoá', amount: 200000 }],
    })
  })

  it('quản trị xoá hoá đơn đã thu tiền: gõ lại mã rồi về danh sách tháng (PF26)', async () => {
    const remove = vi.fn(noContentResponse)
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, { ...access, isSuperAdmin: true }),
      [`GET ${api}/bills/71`]: () => jsonResponse(200, bill),
      [`GET ${api}/bills?period=2026-12`]: () => jsonResponse(200, []),
      [`DELETE ${api}/bills/71?confirmedCode=KA-HD00012`]: remove,
    })
    renderApp('SUPER_ADMIN', `${page}/bills/71`)

    fireEvent.click(await screen.findByRole('button', { name: 'Xoá hoá đơn' }))
    fireEvent.change(screen.getByLabelText('Gõ mã KA-HD00012 để xác nhận'), {
      target: { value: 'KA-HD00012' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Xoá hoá đơn' }))

    expect(await screen.findByText('Đã chuyển KA-HD00012 vào Thùng rác.')).toBeInTheDocument()
    expect(remove).toHaveBeenCalledTimes(1)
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

  // Ví dụ 4 mục 17.6
  it('không cho thu quá nợ; thu một phần gửi đúng hợp đồng, đúng quỹ', async () => {
    const owed = { ...bill, totalAmount: 3000000, debtAmount: 3000000, previousDebt: 1187500 }
    const receiptPath = `${api}/leases/9/rent-receipts`
    const fetchMock = fakeApi({
      ...accessApi,
      [`GET ${api}/bills/71`]: ok({ ...owed, leaseDebt: 4187500 }),
      [`GET ${api}/funds`]: ok([cash, bank]),
      [`POST ${receiptPath}`]: ok({ id: 5, code: 'KA-PT00001' }),
    })
    renderApp('PROPERTY_MANAGER', `${page}/bills/71`)
    expect(await screen.findByText('Nợ các tháng trước')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Thu tiền' }))
    const dialog = screen.getByRole('dialog', { name: 'Thu tiền phòng 101' })
    const amount = await within(dialog).findByLabelText(/Số tiền thu/)
    expect(amount).toHaveValue('4.187.500')

    fireEvent.change(amount, { target: { value: '4187501' } })
    fireEvent.click(within(dialog).getByRole('button', { name: /^Ghi phiếu thu/ }))
    expect(within(dialog).getByText(/tối đa 4\.187\.500đ còn nợ/)).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', receiptPath)).toBeUndefined()

    fireEvent.change(amount, { target: { value: '2000000' } })
    expect(within(dialog).getByText(/Thu một phần: còn nợ 2\.187\.500đ/)).toBeInTheDocument()
    fireEvent.click(within(dialog).getByRole('button', { name: 'Chuyển khoản' }))
    expect(within(dialog).getByText('Tiền vào quỹ Vietcombank Khu A.')).toBeInTheDocument()
    fireEvent.click(within(dialog).getByRole('button', { name: 'Ghi phiếu thu 2.000.000đ' }))

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
    expect(sentBody(fetchMock, 'POST', receiptPath)).toEqual({
      idempotencyKey: expect.any(String) as string,
      amount: 2000000,
      fundId: 32,
      occurredAt: null,
    })
  })

  // PNT10: đóng bảng rồi thu lại sau lần chưa rõ kết quả mà gửi mã mới thì khách bị ghi hai phiếu
  it('chưa rõ kết quả: đóng, mở lại bảng rồi thu thì gửi đúng mã cũ', async () => {
    const receiptPath = `${api}/leases/9/rent-receipts`
    const receipt = vi.fn((): Response => {
      // Đã hỏi lại quá 15 giây
      vi.setSystemTime(Date.now() + 16_000)
      return problemResponse(503, 'SERVICE_UNAVAILABLE')
    })
    const fetchMock = fakeApi({
      ...accessApi,
      [`GET ${api}/bills/71`]: ok(bill),
      [`GET ${api}/funds`]: ok([cash, bank]),
      [`POST ${receiptPath}`]: receipt,
    })
    renderApp('PROPERTY_MANAGER', `${page}/bills/71`)
    fireEvent.click(await screen.findByRole('button', { name: 'Thu tiền' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Ghi phiếu thu 3.187.500đ' }))
    expect(await screen.findByText(/Chưa rõ phiếu thu đã lưu chưa/)).toBeInTheDocument()

    receipt.mockImplementation(ok({ id: 5, code: 'KA-PT00001' }))
    fireEvent.click(screen.getByRole('button', { name: 'Đóng' }))
    fireEvent.click(screen.getByRole('button', { name: 'Thu tiền' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Ghi phiếu thu 3.187.500đ' }))

    expect(await screen.findByText('Đã ghi phiếu thu 3.187.500đ.')).toBeInTheDocument()
    const keys = fetchMock.mock.calls
      .filter(([input]) => input === receiptPath)
      .map(
        ([, init]) =>
          (JSON.parse(init?.body as string) as { idempotencyKey: string }).idempotencyKey,
      )
    expect(keys).toHaveLength(2)
    expect(new Set(keys).size).toBe(1)
  })

  it('đang gửi phiếu thu thì không đóng bảng được', async () => {
    let finish: (response: Response) => void = () => undefined
    fakeApi({
      ...accessApi,
      [`GET ${api}/bills/71`]: ok(bill),
      [`GET ${api}/funds`]: ok([cash, bank]),
      [`POST ${api}/leases/9/rent-receipts`]: () =>
        new Promise<Response>((resolve) => {
          finish = resolve
        }),
    })
    renderApp('PROPERTY_MANAGER', `${page}/bills/71`)
    fireEvent.click(await screen.findByRole('button', { name: 'Thu tiền' }))
    const submit = await screen.findByRole('button', { name: 'Ghi phiếu thu 3.187.500đ' })
    fireEvent.click(submit)
    await waitFor(() => {
      expect(submit).toBeDisabled()
    })
    fireEvent.click(screen.getByRole('button', { name: 'Đóng' }))
    expect(screen.getByRole('dialog')).toBeInTheDocument()

    finish(jsonResponse(200, { id: 5, code: 'KA-PT00001' }))
    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
  })

  it('máy khác vừa thu thì báo và hiện số nợ mới', async () => {
    let current = bill
    fakeApi({
      ...accessApi,
      [`GET ${api}/bills/71`]: () => jsonResponse(200, current),
      [`GET ${api}/funds`]: ok([cash, bank]),
      [`POST ${api}/leases/9/rent-receipts`]: () => {
        current = { ...bill, paidAmount: 3000000, debtAmount: 187500, leaseDebt: 187500 }
        return problemResponse(409, 'DEBT_EXCEEDED')
      },
    })
    renderApp('PROPERTY_MANAGER', `${page}/bills/71`)
    fireEvent.click(await screen.findByRole('button', { name: 'Thu tiền' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Ghi phiếu thu 3.187.500đ' }))

    expect(await screen.findByText(/Số nợ đã thay đổi/)).toBeInTheDocument()
    expect(await screen.findByRole('button', { name: 'Thu đủ 187.500đ' })).toBeInTheDocument()
  })

  it('đã thu đủ thì hết nút thu, không huỷ thẳng được mà chỉ sang Sổ quỹ', async () => {
    const paid = { ...bill, paidAmount: 3187500, debtAmount: 0, leaseDebt: 0 }
    fakeApi({ ...accessApi, [`GET ${api}/bills/71`]: ok(paid) })
    renderApp('PROPERTY_MANAGER', `${page}/bills/71`)

    expect(await screen.findByText(/Muốn huỷ hoá đơn thì huỷ phiếu thu/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Huỷ hoá đơn' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Thu tiền' })).not.toBeInTheDocument()
  })

  it('hoá đơn cuối: tách phần trừ cọc, chỉ huỷ cùng lần trả phòng', async () => {
    fakeApi({
      ...listApi,
      [`GET ${api}/bills/71`]: ok({
        ...bill,
        isFinal: true,
        isLeaseEnded: true,
        paidAmount: 2600000,
        depositDeducted: 2500000,
        debtAmount: 587500,
      }),
    })
    renderApp('PROPERTY_MANAGER', `${page}/bills/71`)

    expect(await screen.findByText('Trừ cọc')).toBeInTheDocument()
    expect(screen.getByText('100.000đ')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Huỷ hoá đơn' })).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'phòng 101' })).toHaveAttribute(
      'href',
      `${page}/rooms/11`,
    )
  })

  it('khách đã trả phòng thì không huỷ được hoá đơn còn nợ (17.5 quy tắc 15)', async () => {
    fakeApi({ ...accessApi, [`GET ${api}/bills/71`]: ok({ ...bill, isLeaseEnded: true }) })
    renderApp('PROPERTY_MANAGER', `${page}/bills/71`)

    expect(await screen.findByText(/Khách đã trả phòng\. Muốn huỷ thì/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Huỷ hoá đơn' })).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Thu tiền' })).toBeInTheDocument()
  })

  it('thu tiền ghi lùi ngày: gửi đúng giờ, không nhận giờ ở tương lai (quy tắc 14)', async () => {
    const receiptPath = `${api}/leases/9/rent-receipts`
    const fetchMock = fakeApi({
      ...accessApi,
      [`GET ${api}/bills/71`]: ok(bill),
      [`GET ${api}/funds`]: ok([{ ...cash, startDate: '2020-01-01' }]),
      [`POST ${receiptPath}`]: ok({ id: 5, code: 'KA-PT00001' }),
    })
    renderApp('PROPERTY_MANAGER', `${page}/bills/71`)
    fireEvent.click(await screen.findByRole('button', { name: 'Thu tiền' }))
    const dialog = screen.getByRole('dialog')
    const occurredAt = await within(dialog).findByLabelText(/Thời gian/)

    fireEvent.change(occurredAt, { target: { value: '2999-01-01T08:00' } })
    fireEvent.click(within(dialog).getByRole('button', { name: /^Ghi phiếu thu/ }))
    expect(within(dialog).getByText('Thời gian không được ở tương lai')).toBeInTheDocument()

    fireEvent.change(occurredAt, { target: { value: '2019-12-31T08:00' } })
    fireEvent.click(within(dialog).getByRole('button', { name: /^Ghi phiếu thu/ }))
    expect(within(dialog).getByText(/Không ghi trước ngày bắt đầu của/)).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', receiptPath)).toBeUndefined()

    fireEvent.change(occurredAt, { target: { value: '2020-02-01T08:00' } })
    fireEvent.click(within(dialog).getByRole('button', { name: /^Ghi phiếu thu/ }))
    await waitFor(() => {
      expect(sentBody(fetchMock, 'POST', receiptPath)).toMatchObject({
        occurredAt: '2020-02-01T08:00:00+07:00',
      })
    })
  })

  it('chia sẻ ảnh: điện thoại gửi file ảnh, lỗi thì chỉ sang gửi bằng chữ (PF16)', async () => {
    const share = vi.fn<(data: ShareData) => Promise<void>>(() => Promise.resolve())
    Object.assign(navigator, { share, canShare: () => true })
    vi.stubGlobal('matchMedia', (query: string) =>
      Object.assign(new EventTarget(), { matches: query === '(pointer: coarse)' }),
    )
    fakeApi({
      ...accessApi,
      [`GET ${api}/bills/71`]: ok(bill),
      [`GET ${api}/funds`]: ok([cash]),
    })
    renderApp('PROPERTY_MANAGER', `${page}/bills/71`)
    const button = await screen.findByRole('button', { name: 'Chia sẻ ảnh hoá đơn' })
    await waitFor(() => {
      expect(button).toBeEnabled()
    })
    fireEvent.click(button)

    await waitFor(() => {
      expect(share).toHaveBeenCalledOnce()
    })
    const [file] = share.mock.calls[0]?.[0].files ?? []
    expect([file?.name, file?.type]).toEqual(['HoaDon_KA-HD00012.png', 'image/png'])

    vi.mocked(createBillImage).mockRejectedValueOnce(new Error('Không có canvas'))
    await waitFor(() => {
      expect(button).toBeEnabled()
    })
    fireEvent.click(button)
    expect(await screen.findByText(/Máy không tạo được ảnh/)).toBeInTheDocument()
  })

  it('xem trước ảnh hoá đơn; máy không vẽ được thì chỉ sang gửi bằng chữ', async () => {
    fakeApi({
      ...accessApi,
      [`GET ${api}/bills/71`]: ok(bill),
      [`GET ${api}/funds`]: ok([cash]),
    })
    renderApp('PROPERTY_MANAGER', `${page}/bills/71`)
    const button = await screen.findByRole('button', { name: 'Xem trước ảnh hoá đơn' })
    await waitFor(() => {
      expect(button).toBeEnabled()
    })
    fireEvent.click(button)
    const image = await screen.findByRole('img', { name: 'Ảnh hoá đơn KA-HD00012' })
    await waitFor(() => {
      expect(image.querySelector('canvas')).not.toBeNull()
    })
    fireEvent.click(screen.getByRole('button', { name: 'Đóng' }))

    vi.mocked(drawBillCanvas).mockRejectedValueOnce(new Error('Không có canvas'))
    fireEvent.click(button)
    expect(await screen.findByText(/Máy không vẽ được ảnh/)).toBeInTheDocument()
  })

  it('chữ trên ảnh xuống dòng giữa hai từ, từ quá dài thì đứng riêng một dòng', () => {
    const fits = (line: string) => line.length <= 8
    expect(wrapText('Wifi 50.000 · Rác', fits)).toEqual(['Wifi', '50.000 ·', 'Rác'])
    expect(wrapText('a bbbbbbbbbb c', fits)).toEqual(['a', 'bbbbbbbbbb', 'c'])
  })

  it('gửi bằng chữ: điện thoại mở bảng chia sẻ, máy tính chép để dán vào Zalo (PF16)', async () => {
    const share = vi.fn(() => Promise.resolve())
    const writeText = vi.fn(() => Promise.resolve())
    Object.assign(navigator, { share, clipboard: { writeText } })
    const isPhone = vi.fn(() => true)
    vi.stubGlobal('matchMedia', (query: string) =>
      Object.assign(new EventTarget(), { matches: query === '(pointer: coarse)' && isPhone() }),
    )
    const account = { id: 2, kind: 'BANK_ACCOUNT', name: 'VCB Khu A', bankName: 'Vietcombank' }
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, access),
      'GET /api/rental/properties/1/bills/71': () =>
        jsonResponse(200, {
          ...bill,
          paidAmount: 2000000,
          debtAmount: 1187500,
          previousDebt: 500000,
        }),
      'GET /api/rental/properties/1/funds': () =>
        jsonResponse(200, [
          { id: 1, kind: 'CASH', name: 'Tiền mặt', isActive: true, accountNumber: null },
          { ...account, isActive: true, accountNumber: '0123456789' },
          { ...account, id: 3, isActive: false, accountNumber: '999' },
        ]),
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/bills/71')

    const button = await screen.findByRole('button', { name: 'Gửi bằng chữ' })
    await waitFor(() => {
      expect(button).toBeEnabled()
    })
    fireEvent.click(button)

    const text = [
      'Khu A - Phòng 101',
      'Hoá đơn tháng 12/2026 (KA-HD00012)',
      '',
      '- Tiền phòng: 2.500.000đ (Cả tháng)',
      '- Điện: 420.000đ (1.250 → 1.370 = 120 kWh × 3.500)',
      '- Nước: 97.500đ (85,0 → 91,5 = 6,5 m³ × 15.000)',
      '- Dịch vụ: 170.000đ (Wifi 50.000 · Rác 20.000 · Giữ xe 100.000 × 1)',
      'Tổng: 3.187.500đ',
      'Đã trả: 2.000.000đ',
      'Nợ các tháng trước: 500.000đ',
      '',
      'CẦN TRẢ: 1.687.500đ',
      'Chuyển khoản: Vietcombank 0123456789',
    ].join('\n')
    await waitFor(() => {
      expect(share).toHaveBeenCalledWith({ text })
    })
    expect(writeText).not.toHaveBeenCalled()

    isPhone.mockReturnValue(false)
    await waitFor(() => {
      expect(button).toBeEnabled()
    })
    fireEvent.click(button)

    expect(await screen.findByText(/Đã chép nội dung hoá đơn/)).toBeInTheDocument()
    expect(writeText).toHaveBeenCalledWith(text)
  })

  it('lọc hoá đơn theo còn nợ, đã thu đủ, đã huỷ', async () => {
    const paid = { ...bill, id: 72, roomCode: '102', paidAmount: 3187500, debtAmount: 0 }
    const cancelled = { ...bill, id: 73, roomCode: '103', debtAmount: 0, status: 'CANCELLED' }
    fakeApi({ ...accessApi, [`GET ${api}/bills?period=2026-12`]: ok([bill, paid, cancelled]) })
    renderApp('PROPERTY_MANAGER', `${page}/bills?period=2026-12`)

    expect(await screen.findByRole('button', { name: 'Tất cả 2' })).toBeInTheDocument()
    for (const [filter, room] of [
      ['Còn nợ 1', '101'],
      ['Đã thu đủ 1', '102'],
      ['Đã huỷ 1', '103'],
    ]) {
      fireEvent.click(screen.getByRole('button', { name: filter }))
      expect(screen.getByRole('link', { name: /Phòng ?10/ })).toHaveTextContent(room ?? '')
    }
  })

  it('máy tính: hoá đơn vừa huỷ ra khỏi bộ lọc thì khung phải vẫn giữ, không nhảy sang phòng khác', async () => {
    showOnDesktop()
    const other = { ...bill, id: 72, roomCode: '102', code: 'KA-HD00013', mainTenantName: 'Lý Hân' }
    const cancelled = { ...bill, status: 'CANCELLED' as const, cancelReason: 'Nhập sai số' }
    let current: BillDetail = bill
    fakeApi({
      ...accessApi,
      [`GET ${api}/bills?period=2026-12`]: () => jsonResponse(200, [current, other]),
      [`GET ${api}/bills/71`]: () => jsonResponse(200, current),
      [`GET ${api}/bills/72`]: ok(other),
      [`POST ${api}/bills/71/cancel`]: () => {
        current = cancelled
        return noContentResponse()
      },
    })
    renderApp('PROPERTY_MANAGER', `${page}/bills?period=2026-12`)

    fireEvent.click(await screen.findByRole('button', { name: 'Huỷ hoá đơn' }))
    fireEvent.change(screen.getByLabelText(/Lý do huỷ/), { target: { value: 'Nhập sai số' } })
    fireEvent.click(
      within(screen.getByRole('dialog')).getByRole('button', { name: /Huỷ hoá đơn|Xác nhận/ }),
    )

    expect(await screen.findByText(/Lý do: Nhập sai số/)).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: /KA-HD00012/ })).toBeInTheDocument()
    vi.restoreAllMocks()
  })

  it('tìm hoá đơn theo phòng, tên khách không dấu, mã', async () => {
    const other = { ...bill, id: 72, roomCode: '102', code: 'KA-HD00013', mainTenantName: 'Lý Hân' }
    fakeApi({ ...accessApi, [`GET ${api}/bills?period=2026-12`]: ok([bill, other]) })
    renderApp('PROPERTY_MANAGER', `${page}/bills?period=2026-12`)
    await screen.findByRole('button', { name: 'Tất cả 2' })

    for (const search of ['102', 'ly han', 'hd00013']) {
      type('Phòng, tên khách, mã hoá đơn', search)
      expect(screen.getByRole('link', { name: /Phòng ?10/ })).toHaveTextContent('102')
    }
    type('Phòng, tên khách, mã hoá đơn', 'không có')
    expect(screen.getByText('Không có hoá đơn nào như đang lọc.')).toBeInTheDocument()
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
