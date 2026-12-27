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
import { moveOutDateError, unbilledPeriods } from './moveOut'

const api = '/api/rental/properties/1'
const page = '/rental/properties/1'
const moveOutPage = `${page}/rooms/13/move-out`
const moveOutApi = `${api}/leases/9/move-out`
const access = {
  isSuperAdmin: false,
  properties: [{ id: 1, code: 'KA', name: 'Khu A', underMaintenanceSince: null }],
}
const mai = {
  id: 5,
  fullName: 'Đỗ Thị Mai',
  phone: null,
  hasIdNumber: true,
  hasFrontPhoto: true,
  hasBackPhoto: true,
  currentRoomCode: '103',
}
const reading = { readOn: '2026-11-30', electricityReading: '1370', waterReading: '91.5' }
const novemberBill = {
  id: 60,
  code: 'KA-HD00007',
  period: '2026-11',
  totalAmount: 3000000,
  debtAmount: 0,
}
const lease = {
  id: 9,
  mainTenant: mai,
  coOccupants: [],
  startDate: '2026-11-01',
  rent: 2500000,
  depositAmount: 2500000,
  depositHeld: 2500000,
  occupantCount: 1,
  vehicleCount: 1,
  serviceFees: [],
  moveInReading: reading,
  latestReading: { ...reading, electricityUsage: null, waterUsage: null },
  debtAmount: 0,
  bills: [novemberBill],
}
const room = {
  id: 13,
  code: '103',
  floorOrWing: null,
  rent: 2500000,
  maxOccupants: 3,
  status: 'OCCUPIED',
  currentLease: lease,
  pastLeases: [],
}
const row = {
  leaseId: 9,
  roomId: 13,
  roomCode: '103',
  mainTenantName: 'Đỗ Thị Mai',
  previous: reading,
  current: null,
  billId: null as number | null,
  isLocked: false,
}
const sheet = {
  period: '2026-12',
  electricityPrice: 3500,
  waterPricing: 'PER_CUBIC_METER',
  waterPrice: 15000,
  rows: [row],
}
const cash = {
  id: 31,
  kind: 'CASH',
  name: 'Tiền mặt Khu A',
  bankName: null,
  accountNumber: null,
  openingBalance: 0,
  startDate: '2026-11-01',
  isActive: true,
  balance: 500000,
}
const bank = { ...cash, id: 32, kind: 'BANK_ACCOUNT', name: 'Vietcombank Khu A', balance: 9000000 }
// Ví dụ 3 mục 17.6
const preview = {
  lines: [
    {
      kind: 'RENT',
      description: 'Tiền phòng',
      quantity: '15',
      unit: 'DAY',
      unitPrice: 2500000,
      lineAmount: 1209677,
      previousReading: null,
      currentReading: null,
      oldMeterFinal: null,
      newMeterStart: null,
    },
  ],
  billTotal: 1784677,
  billPaid: 0,
  previousDebt: 0,
  depositHeld: 2500000,
  depositDeducted: 1784677,
  rentRefund: 0,
  refundAmount: 715323,
  remainingDebt: 0,
}
const finalReadings = {
  moveOutDate: '2026-12-15',
  electricity: { reading: '1420', oldMeterFinal: null, newMeterStart: null },
  water: { reading: '93.5', oldMeterFinal: null, newMeterStart: null },
}

const ok = (body: unknown) => () => jsonResponse(200, body)
const formApi = {
  'GET /api/rental/access': ok(access),
  [`GET ${api}/rooms/13`]: ok(room),
  [`GET ${api}/funds`]: ok([cash, bank]),
  [`GET ${api}/meter-sheet?period=2026-12`]: ok(sheet),
  [`POST ${moveOutApi}/preview`]: ok(preview),
}

function type(label: RegExp | string, value: string) {
  fireEvent.change(screen.getByLabelText(label), { target: { value } })
}

function confirm() {
  fireEvent.click(screen.getByRole('button', { name: 'Đồng ý trả phòng' }))
}

async function typeFinalReadings() {
  await screen.findByLabelText('Số mới điện phòng 103')
  type('Số mới điện phòng 103', '1.420')
  type('Số mới nước phòng 103', '93,5')
}

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'], now: new Date('2026-12-15T03:00:00Z') })
})

afterEach(() => {
  vi.useRealTimers()
  vi.unstubAllGlobals()
})

describe('trả phòng (PM11, PF10, PF11, PNT05)', () => {
  it('tháng đã có hoá đơn thì ô chỉ số cuối để trống, không báo lỗi khi chưa gõ', async () => {
    const billed = { ...row, billId: 5, isLocked: true, current: finalReadings }
    fakeApi({
      ...formApi,
      [`GET ${api}/meter-sheet?period=2026-12`]: ok({ ...sheet, rows: [billed] }),
    })
    renderApp('PROPERTY_MANAGER', moveOutPage)

    for (const label of ['Số mới điện phòng 103', 'Số mới nước phòng 103']) {
      const input = await screen.findByLabelText(label)
      expect(input).toHaveValue('')
      expect(input).toBeValid()
    }
  })

  it('ví dụ 3: hiện quyết toán của máy chủ, gửi đúng số tiền đã thấy rồi về phòng', async () => {
    const fetchMock = fakeApi({
      ...formApi,
      [`POST ${moveOutApi}`]: ok({ id: 80, code: 'KA-HD00020' }),
    })
    const router = renderApp('PROPERTY_MANAGER', `${page}/rooms/13`)
    fireEvent.click(await screen.findByRole('link', { name: 'Trả phòng' }))

    expect(await screen.findByText('Đỗ Thị Mai · cọc 2.500.000đ')).toBeInTheDocument()
    await typeFinalReadings()
    fireEvent.click(screen.getByRole('button', { name: '+ Thêm bồi thường, khoản trừ' }))
    type(/Nội dung/, 'Hỏng khoá cửa')
    type(/Số tiền/, '200000')

    const submit = await screen.findByRole('button', { name: 'Trả phòng, chi lại 715.323đ' })
    expect(screen.getByText('15/31 ngày × 2.500.000')).toBeInTheDocument()
    // Quỹ tiền mặt chỉ còn 500.000đ
    expect(screen.getByText(/Trả khách xong quỹ sẽ âm/)).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Chuyển khoản' }))
    expect(screen.queryByText(/quỹ sẽ âm/)).not.toBeInTheDocument()
    await waitFor(() => {
      expect(submit).toBeEnabled()
    })
    fireEvent.click(submit)
    expect(
      screen.getByText(/Trả phòng 103, chi lại 715.323đ từ Vietcombank Khu A\?/),
    ).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', moveOutApi)).toBeUndefined()
    confirm()

    expect(
      await screen.findByText('Đã trả phòng 103. Hoá đơn cuối KA-HD00020.'),
    ).toBeInTheDocument()
    expect(router.state.location.pathname).toBe(`${page}/rooms/13`)
    const adjustments = [{ kind: 'ADDITION', description: 'Hỏng khoá cửa', amount: 200000 }]
    expect(sentBody(fetchMock, 'POST', moveOutApi)).toEqual({
      ...finalReadings,
      adjustments,
      idempotencyKey: expect.any(String) as string,
      refundAmount: 715323,
      remainingDebt: 0,
      refundFundId: 32,
    })
  })

  it('thiếu chỉ số, ngày sai thì nhắc tại ô, không gửi', async () => {
    const fetchMock = fakeApi(formApi)
    renderApp('PROPERTY_MANAGER', moveOutPage)
    await screen.findByLabelText('Số mới điện phòng 103')

    fireEvent.click(screen.getByRole('button', { name: 'Trả phòng' }))
    expect(screen.getAllByText('Nhập đủ số của đồng hồ')).toHaveLength(2)

    type(/Ngày trả/, '2026-12-16')
    expect(screen.getByText('Ngày trả không được ở tương lai')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Trả phòng' }))
    expect(screen.getByLabelText(/Ngày trả/)).toHaveFocus()
    expect(sentBody(fetchMock, 'POST', moveOutApi)).toBeUndefined()
    expect(sentBody(fetchMock, 'POST', `${moveOutApi}/preview`)).toBeUndefined()
  })

  it('cọc không đủ: khách còn nợ, không hỏi quỹ và không gửi quỹ', async () => {
    const fetchMock = fakeApi({
      ...formApi,
      [`POST ${moveOutApi}/preview`]: ok({
        ...preview,
        previousDebt: 1000000,
        depositDeducted: 2500000,
        refundAmount: 0,
        remainingDebt: 284677,
      }),
      [`POST ${moveOutApi}`]: ok({ id: 80, code: 'KA-HD00020' }),
    })
    renderApp('PROPERTY_MANAGER', moveOutPage)
    await typeFinalReadings()

    const submit = await screen.findByRole('button', {
      name: 'Trả phòng, khách còn nợ 284.677đ',
    })
    expect(screen.queryByRole('button', { name: 'Tiền mặt' })).not.toBeInTheDocument()
    await waitFor(() => {
      expect(submit).toBeEnabled()
    })
    fireEvent.click(submit)
    confirm()
    await waitFor(() => {
      expect(sentBody(fetchMock, 'POST', moveOutApi)).toMatchObject({
        refundAmount: 0,
        remainingDebt: 284677,
        refundFundId: null,
      })
    })
  })

  it('tháng đã thay đồng hồ: giữ số của đồng hồ cũ, chỉ để trống số cuối (17.5 quy tắc 9)', async () => {
    const replaced = { reading: '20', oldMeterFinal: '1400', newMeterStart: '0' }
    const fetchMock = fakeApi({
      ...formApi,
      [`GET ${api}/meter-sheet?period=2026-12`]: ok({
        ...sheet,
        rows: [{ ...row, current: { electricity: replaced, water: finalReadings.water } }],
      }),
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/rooms/13/move-out')

    expect(await screen.findByLabelText('Số mới điện phòng 103')).toHaveValue('')
    type('Số mới điện phòng 103', '30')
    type('Số mới nước phòng 103', '93,5')

    await waitFor(() => {
      expect(sentBody(fetchMock, 'POST', `${moveOutApi}/preview`)).toMatchObject({
        electricity: { reading: '30', oldMeterFinal: '1400', newMeterStart: '0' },
      })
    })
  })

  it('máy khác vừa thu tiền: báo và tính lại, chưa trả phòng', async () => {
    const previews = vi.fn(ok(preview))
    fakeApi({
      ...formApi,
      [`POST ${moveOutApi}/preview`]: previews,
      [`POST ${moveOutApi}`]: () => {
        previews.mockImplementation(ok({ ...preview, refundAmount: 800000 }))
        return problemResponse(409, 'MOVE_OUT_AMOUNT_CHANGED')
      },
    })
    renderApp('PROPERTY_MANAGER', moveOutPage)
    await typeFinalReadings()
    const submit = await screen.findByRole('button', { name: 'Trả phòng, chi lại 715.323đ' })
    await waitFor(() => {
      expect(submit).toBeEnabled()
    })
    fireEvent.click(submit)
    confirm()

    expect(await screen.findByText(/Số tiền quyết toán vừa thay đổi/)).toBeInTheDocument()
    expect(
      await screen.findByRole('button', { name: 'Trả phòng, chi lại 800.000đ' }),
    ).toBeInTheDocument()
  })

  it('tháng này đã có hoá đơn: giữ khoản cộng trừ của hoá đơn đó, trả lại phần thu dư (quy tắc 17a)', async () => {
    const fetchMock = fakeApi({
      ...formApi,
      [`GET ${api}/rooms/13`]: ok({ ...room, currentLease: { ...lease, bills: [] } }),
      [`GET ${api}/meter-sheet?period=2026-12`]: ok({
        ...sheet,
        rows: [{ ...row, billId: 71, isLocked: true }],
      }),
      [`GET ${api}/bills/71`]: ok({
        lines: [
          ...preview.lines,
          { ...preview.lines[0], kind: 'DEDUCTION', description: 'Bớt tiền', lineAmount: 50000 },
        ],
      }),
      [`POST ${moveOutApi}/preview`]: ok({
        ...preview,
        billPaid: 3187500,
        depositDeducted: 0,
        rentRefund: 1402823,
        refundAmount: 3902823,
      }),
      [`POST ${moveOutApi}`]: ok({ id: 80, code: 'KA-HD00020' }),
    })
    renderApp('PROPERTY_MANAGER', moveOutPage)

    expect(await screen.findByRole('link', { name: 'Mở hoá đơn' })).toHaveAttribute(
      'href',
      `${page}/bills/71`,
    )
    expect(screen.getByText(/Chưa có hoá đơn tháng 11\/2026/)).toBeInTheDocument()
    expect(await screen.findByDisplayValue('Bớt tiền')).toBeInTheDocument()
    await typeFinalReadings()

    const submit = await screen.findByRole('button', { name: 'Trả phòng, chi lại 3.902.823đ' })
    expect(screen.getByText('−3.187.500đ')).toBeInTheDocument()
    expect(
      screen.getByText('Tiền cọc 2.500.000đ · tiền phòng thu dư 1.402.823đ'),
    ).toBeInTheDocument()
    await waitFor(() => {
      expect(submit).toBeEnabled()
    })
    fireEvent.click(submit)
    confirm()
    await waitFor(() => {
      expect(sentBody(fetchMock, 'POST', moveOutApi)).toMatchObject({
        adjustments: [{ kind: 'DEDUCTION', description: 'Bớt tiền', amount: 50000 }],
        refundAmount: 3902823,
        refundFundId: 31,
      })
    })
  })

  it('đã có hoá đơn của tháng sau ngày trả thì không trả phòng được', async () => {
    const decemberBill = { ...novemberBill, id: 71, period: '2026-12' }
    const november = { ...sheet, period: '2026-11', rows: [{ ...row, billId: 60, isLocked: true }] }
    fakeApi({
      ...formApi,
      [`GET ${api}/rooms/13`]: ok({
        ...room,
        currentLease: { ...lease, bills: [decemberBill, novemberBill] },
      }),
      [`GET ${api}/meter-sheet?period=2026-11`]: ok(november),
      [`GET ${api}/bills/60`]: ok({ lines: [] }),
    })
    renderApp('PROPERTY_MANAGER', moveOutPage)
    await screen.findByLabelText('Số mới điện phòng 103')
    type(/Ngày trả/, '2026-11-30')

    expect(await screen.findByText(/hoá đơn của tháng sau tháng 11\/2026/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Trả phòng' })).toBeDisabled()
  })
})

describe('lần thuê đã trả phòng (PM03)', () => {
  const pastLease = {
    id: 9,
    mainTenantName: 'Đỗ Thị Mai',
    startDate: '2026-11-01',
    moveOutDate: '2026-12-15',
    finalBillId: 80,
    debtAmount: 0,
    depositHeld: 0,
  }
  const vacantRoom = { ...room, status: 'VACANT', currentLease: null, pastLeases: [pastLease] }

  it('huỷ trả phòng cần lý do; phiếu trả cọc còn thì báo huỷ phiếu trước', async () => {
    const responses = [
      () => problemResponse(409, 'DEPOSIT_REFUND_ACTIVE'),
      () => noContentResponse(),
    ]
    const fetchMock = fakeApi({
      ...formApi,
      [`GET ${api}/rooms/13`]: ok(vacantRoom),
      [`POST ${moveOutApi}/cancel`]: () => responses.shift()?.() ?? noContentResponse(),
    })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/13`)

    expect(await screen.findByText('01/11/2026 – 15/12/2026')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Huỷ trả phòng' }))
    const dialog = screen.getByRole('dialog', { name: 'Huỷ trả phòng' })
    fireEvent.change(within(dialog).getByLabelText(/Lý do/), { target: { value: 'Gõ nhầm số' } })
    const confirm = within(dialog).getByRole('button', { name: /Huỷ trả phòng|Xác nhận/ })
    fireEvent.click(confirm)
    expect(await within(dialog).findByText(/Huỷ phiếu chi Trả cọc/)).toBeInTheDocument()

    fireEvent.click(confirm)
    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
    expect(sentBody(fetchMock, 'POST', `${moveOutApi}/cancel`)).toEqual({ reason: 'Gõ nhầm số' })
  })

  it('phòng đã có hợp đồng mới thì chỉ xem được lần thuê cũ', async () => {
    fakeApi({ ...formApi, [`GET ${api}/rooms/13`]: ok({ ...room, pastLeases: [pastLease] }) })
    renderApp('PROPERTY_MANAGER', `${page}/rooms/13`)

    expect(await screen.findByText('01/11/2026 – 15/12/2026')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Huỷ trả phòng' })).not.toBeInTheDocument()
  })
})

describe('ngày trả và tháng còn thiếu hoá đơn', () => {
  it('ngày trả từ ngày vào đến hôm nay', () => {
    expect(moveOutDateError('2026-11-01', '2026-11-01', '2026-12-15')).toBeNull()
    expect(moveOutDateError('2026-12-15', '2026-11-01', '2026-12-15')).toBeNull()
    expect(moveOutDateError('2026-10-31', '2026-11-01', '2026-12-15')).not.toBeNull()
    expect(moveOutDateError('', '2026-11-01', '2026-12-15')).not.toBeNull()
  })

  it('tính từ tháng vào đến trước tháng trả, qua năm', () => {
    const bills = [{ ...novemberBill, period: '2026-12' }]
    expect(unbilledPeriods({ startDate: '2026-11-20', bills }, '2027-02-03')).toEqual([
      '2026-11',
      '2027-01',
    ])
    expect(unbilledPeriods({ startDate: '2027-02-01', bills: [] }, '2027-02-03')).toEqual([])
  })
})
