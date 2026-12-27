import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import {
  fakeApi,
  jsonResponse,
  noContentResponse,
  problemResponse,
  sentBody,
} from '../../../test/fakeApi'
import { renderApp } from '../../../test/renderApp'
import type {
  BalanceSummary,
  CashbookBalances,
  ExpenseTypeSummary,
  FundEntryDetail,
  FundEntryListItem,
  FundEntryListPage,
  FundSummary,
} from './cashbookApi'

const cashFund: FundSummary = {
  id: 10,
  name: 'Tiền mặt',
  kind: 'CASH',
  bankName: null,
  accountNumber: null,
  isDefault: false,
  isActive: true,
  openingBalance: 2_000_000,
  startDate: '2026-11-01',
}
const accountA: FundSummary = {
  ...cashFund,
  id: 20,
  name: 'Tài khoản A',
  kind: 'BANK_ACCOUNT',
  bankName: 'Vietcombank',
  accountNumber: '0123456789',
  isDefault: true,
  openingBalance: 0,
}

function balance(opening: number, totalIn: number, totalOut: number): BalanceSummary {
  return {
    opening,
    totalIn,
    totalOut,
    closing: opening + totalIn - totalOut,
    hasStartDateInPeriod: false,
  }
}

// Ví dụ 6.3 rút gọn: tiền mặt chuyển 400.000đ sang tài khoản A
function balancesOf(from: string, to: string): CashbookBalances {
  return {
    from,
    to,
    cash: balance(2_000_000, 500_000, 700_000),
    bankAccounts: balance(0, 400_000, 0),
    total: balance(2_000_000, 500_000, 300_000),
    funds: [
      { fund: cashFund, balance: balance(2_000_000, 500_000, 700_000) },
      { fund: accountA, balance: balance(0, 400_000, 0) },
    ],
  }
}

const transferOut: FundEntryListItem = {
  id: 3,
  code: 'CQ000001',
  kind: 'FUND_TRANSFER',
  direction: 'OUT',
  fundId: 10,
  fundName: 'Tiền mặt',
  counterpartFundName: 'Tài khoản A',
  amount: 400_000,
  occurredAt: '2026-12-01T10:30:00Z',
  description: 'Chuyển sang Tài khoản A',
  orderId: null,
  invoiceCode: null,
  createdByName: 'Chủ tiệm',
  status: 'ACTIVE',
  isInternalTransfer: false,
}
const electricity: FundEntryListItem = {
  ...transferOut,
  id: 2,
  code: 'PC000001',
  kind: 'OTHER_OUT',
  counterpartFundName: null,
  amount: 300_000,
  occurredAt: '2026-12-01T08:10:00Z',
  description: 'Chi tiền điện',
  status: 'CANCELLED',
}
const sale: FundEntryListItem = {
  ...transferOut,
  id: 1,
  code: 'PT000001',
  kind: 'SALE',
  direction: 'IN',
  counterpartFundName: null,
  amount: 500_000,
  occurredAt: '2026-12-01T06:46:00Z',
  description: 'Thu bán hàng HD000001',
  orderId: 7,
  invoiceCode: 'HD000001',
  createdByName: 'Thu ngân',
}

function pageOf(items: FundEntryListItem[]): FundEntryListPage {
  return { items, totalCount: items.length, page: 1, pageSize: 50 }
}

const day = '2026-12-01'
const periodQuery = `period=CUSTOM&from=${day}&to=${day}`
const balancesPath = `GET /api/car-wash/funds/balances?from=${day}&to=${day}`

function entriesPath(scope: string, extra = '') {
  return `GET /api/car-wash/fund-entries?scope=${scope}&from=${day}&to=${day}${extra}`
}

afterEach(() => {
  vi.useRealTimers()
  vi.unstubAllGlobals()
})

// M12 (F25)
describe('sổ quỹ', () => {
  it('hiện bốn số của tab Tiền mặt và giao dịch theo ngày', async () => {
    fakeApi({
      [balancesPath]: () => jsonResponse(200, balancesOf(day, day)),
      [entriesPath('CASH')]: () => jsonResponse(200, pageOf([transferOut, electricity, sale])),
    })
    renderApp('OWNER', `/cashbook?${periodQuery}`)

    const closing = await screen.findByText('Cuối kỳ')
    expect(closing.nextElementSibling).toHaveTextContent('1.800.000đ')
    expect(screen.getByText('Đầu kỳ').nextElementSibling).toHaveTextContent('2.000.000đ')
    expect(await screen.findByText('Chuyển sang Tài khoản A')).toBeInTheDocument()
    expect(screen.getByText('−400.000đ')).toBeInTheDocument()
    // Tổng thu và dòng giao dịch cùng ghi dấu +
    expect(screen.getAllByText('+500.000đ')).toHaveLength(2)
    expect(screen.getByRole('link', { name: /Thu bán hàng HD000001/ })).toHaveAttribute(
      'href',
      '/orders/7',
    )
    expect(screen.getByRole('link', { name: /Chi tiền điện/ })).toHaveTextContent('Đã huỷ')
  })

  it('tab Tổng quỹ hiện chuyển quỹ màu xám, không tính thu chi', async () => {
    const internalTransfer = { ...transferOut, isInternalTransfer: true }
    fakeApi({
      [balancesPath]: () => jsonResponse(200, balancesOf(day, day)),
      [entriesPath('TOTAL')]: () => jsonResponse(200, pageOf([internalTransfer])),
    })
    renderApp('OWNER', `/cashbook?${periodQuery}&tab=TOTAL`)

    expect(await screen.findByText('Chuyển quỹ, không tính thu/chi')).toBeInTheDocument()
    expect(screen.getByText('Tổng chi').nextElementSibling).toHaveTextContent('300.000đ')
  })

  it('lọc loại giao dịch chỉ đổi danh sách, không đổi bốn số', async () => {
    const fetchMock = fakeApi({
      [balancesPath]: () => jsonResponse(200, balancesOf(day, day)),
      [entriesPath('CASH')]: () => jsonResponse(200, pageOf([sale])),
      [entriesPath('CASH', '&kind=OTHER_OUT')]: () => jsonResponse(200, pageOf([electricity])),
    })
    renderApp('OWNER', `/cashbook?${periodQuery}`)

    fireEvent.change(await screen.findByLabelText('Lọc loại giao dịch'), {
      target: { value: 'OTHER_OUT' },
    })

    expect(await screen.findByText('Chi tiền điện')).toBeInTheDocument()
    expect(screen.getByText('Cuối kỳ').nextElementSibling).toHaveTextContent('1.800.000đ')
    const balanceCalls = fetchMock.mock.calls.filter(
      ([url]) => typeof url === 'string' && url.includes('/balances'),
    )
    expect(balanceCalls).toHaveLength(1)
  })

  it('cuối kỳ âm thì báo kiểm tra phiếu', async () => {
    const negative = { ...balancesOf(day, day), cash: balance(0, 0, 50_000) }
    fakeApi({
      [balancesPath]: () => jsonResponse(200, negative),
      [entriesPath('CASH')]: () => jsonResponse(200, pageOf([])),
    })
    renderApp('OWNER', `/cashbook?${periodQuery}`)

    expect(await screen.findByText('Quỹ đang âm, hãy kiểm tra phiếu.')).toBeInTheDocument()
    expect(await screen.findByText('Không có giao dịch trong thời gian này')).toBeInTheDocument()
  })
})

// M13
describe('chi tiết quỹ', () => {
  it('sửa số dư ban đầu thành số âm', async () => {
    const fetchMock = fakeApi({
      [balancesPath]: () => jsonResponse(200, balancesOf(day, day)),
      'PUT /api/car-wash/funds/10/opening': () => noContentResponse(),
    })
    renderApp('OWNER', `/cashbook/funds?${periodQuery}`)

    const cashSection = await screen.findByRole('region', { name: 'Tiền mặt' })
    fireEvent.click(within(cashSection).getByRole('button', { name: 'Sửa số dư ban đầu' }))
    const sheet = screen.getByRole('dialog', { name: 'Số dư ban đầu: Tiền mặt' })
    fireEvent.change(within(sheet).getByLabelText(/Số dư ban đầu/), {
      target: { value: '150.000' },
    })
    fireEvent.click(within(sheet).getByLabelText(/Số âm/))
    fireEvent.click(within(sheet).getByRole('button', { name: 'Lưu' }))

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
    expect(sentBody(fetchMock, 'PUT', '/api/car-wash/funds/10/opening')).toEqual({
      openingBalance: -150_000,
      startDate: '2026-11-01',
    })
  })

  it('Xem giao dịch mở sổ quỹ lọc đúng quỹ', async () => {
    fakeApi({ [balancesPath]: () => jsonResponse(200, balancesOf(day, day)) })
    renderApp('OWNER', `/cashbook/funds?${periodQuery}`)

    const bankSection = await screen.findByRole('region', { name: 'Ngân hàng' })
    expect(within(bankSection).getByRole('link', { name: 'Xem giao dịch' })).toHaveAttribute(
      'href',
      `/cashbook?${periodQuery}&tab=BANK_ACCOUNTS&fund=20`,
    )
  })
})

// M14 (F27, F28, NT19)
describe('tạo phiếu', () => {
  const expenseTypes: ExpenseTypeSummary[] = [
    { id: 1, name: 'Tiền điện', isActive: true },
    { id: 2, name: 'Quảng cáo', isActive: false },
  ]
  const expenseTypesApi = {
    'GET /api/car-wash/expense-types': () => jsonResponse(200, expenseTypes),
  }

  function todayBalancesPath() {
    const today = vietnamDateOf(new Date())
    return `GET /api/car-wash/funds/balances?from=${today}&to=${today}`
  }

  function todayBalances() {
    const today = vietnamDateOf(new Date())
    return jsonResponse(200, balancesOf(today, today))
  }

  it('lưu phiếu chi từ quỹ tiền mặt rồi về sổ quỹ', async () => {
    const fetchMock = fakeApi({
      ...expenseTypesApi,
      [todayBalancesPath()]: todayBalances,
      'POST /api/car-wash/fund-entries': () => jsonResponse(200, { id: 9, code: 'PC000002' }),
    })
    const router = renderApp('OWNER', '/cashbook/new')

    fireEvent.change(await screen.findByLabelText(/Số tiền/), { target: { value: '300000' } })
    fireEvent.change(screen.getByLabelText(/Loại chi/), { target: { value: '1' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phiếu' }))

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/cashbook')
    })
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/fund-entries')).toEqual({
      idempotencyKey: expect.stringMatching(/^[0-9a-f-]{36}$/) as unknown,
      kind: 'OTHER_OUT',
      amount: 300_000,
      fundId: 10,
      toFundId: null,
      expenseTypeId: 1,
      description: null,
      occurredAt: null,
    })
  })

  // F52: form thêm loại chi nằm trong form phiếu, lưu loại chi không được lưu luôn phiếu
  it('thêm loại chi ngay ở form phiếu thì chọn luôn loại đó, chưa lưu phiếu', async () => {
    const types = [...expenseTypes]
    const fetchMock = fakeApi({
      [todayBalancesPath()]: todayBalances,
      'GET /api/car-wash/expense-types': () => jsonResponse(200, types),
      'POST /api/car-wash/expense-types': () => {
        types.push({ id: 3, name: 'Khăn lau', isActive: true })
        return jsonResponse(201, { id: 3 })
      },
    })
    renderApp('OWNER', '/cashbook/new')

    fireEvent.change(await screen.findByLabelText(/Số tiền/), { target: { value: '300000' } })
    expect(screen.queryByRole('option', { name: 'Quảng cáo' })).not.toBeInTheDocument()
    fireEvent.change(screen.getByLabelText(/Loại chi/), { target: { value: '1' } })
    fireEvent.click(screen.getByRole('button', { name: '+ Thêm loại chi' }))
    const sheet = screen.getByRole('dialog', { name: 'Thêm loại chi' })
    fireEvent.change(within(sheet).getByLabelText(/Tên loại chi/), {
      target: { value: ' Khăn lau ' },
    })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Lưu' }))

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
    expect(screen.getByLabelText(/Loại chi/)).toHaveDisplayValue('Khăn lau')
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/expense-types')).toEqual({ name: 'Khăn lau' })
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/fund-entries')).toBeUndefined()
  })

  it('thêm loại chi trùng tên thì chỉ cách dùng lại loại đã ngừng', async () => {
    fakeApi({
      ...expenseTypesApi,
      [todayBalancesPath()]: todayBalances,
      'POST /api/car-wash/expense-types': () => problemResponse(409, 'EXPENSE_TYPE_NAME_TAKEN'),
    })
    renderApp('OWNER', '/cashbook/new')

    fireEvent.click(await screen.findByRole('button', { name: '+ Thêm loại chi' }))
    fireEvent.change(screen.getByLabelText(/Tên loại chi/), { target: { value: 'Quảng cáo' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('bấm Dùng lại')
  })

  it('phiếu chi chưa chọn loại chi thì báo lỗi, không gửi', async () => {
    const fetchMock = fakeApi({ ...expenseTypesApi, [todayBalancesPath()]: todayBalances })
    renderApp('OWNER', '/cashbook/new')

    fireEvent.change(await screen.findByLabelText(/Số tiền/), { target: { value: '300000' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phiếu' }))

    expect(screen.getByLabelText(/Loại chi/)).toBeInvalid()
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/fund-entries')).toBeUndefined()
  })

  it('chi nhiều hơn số còn trong quỹ thì cảnh báo, vẫn cho lưu', async () => {
    fakeApi({ ...expenseTypesApi, [todayBalancesPath()]: todayBalances })
    renderApp('OWNER', '/cashbook/new')

    fireEvent.change(await screen.findByLabelText(/Số tiền/), { target: { value: '2000000' } })

    expect(screen.getByText(/Sau phiếu này quỹ sẽ âm/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Lưu phiếu' })).toBeEnabled()
  })

  it('đổi từ Chuyển quỹ sang Chi thì không kiểm ngày bắt đầu của quỹ nhận cũ', async () => {
    const today = vietnamDateOf(new Date())
    const newAccount = { ...accountA, startDate: today }
    const fetchMock = fakeApi({
      ...expenseTypesApi,
      [todayBalancesPath()]: () =>
        jsonResponse(200, {
          ...balancesOf(today, today),
          funds: [
            { fund: cashFund, balance: balance(2_000_000, 0, 0) },
            { fund: newAccount, balance: balance(0, 0, 0) },
          ],
        }),
      'POST /api/car-wash/fund-entries': () => jsonResponse(200, { id: 9, code: 'PC000002' }),
    })
    renderApp('OWNER', '/cashbook/new')

    fireEvent.click(await screen.findByRole('button', { name: 'Chuyển quỹ' }))
    fireEvent.change(screen.getByLabelText(/Đến quỹ/), { target: { value: '20' } })
    fireEvent.click(screen.getByRole('button', { name: 'Chi' }))
    fireEvent.change(screen.getByLabelText(/Số tiền/), { target: { value: '300000' } })
    fireEvent.change(screen.getByLabelText(/Loại chi/), { target: { value: '1' } })
    fireEvent.change(screen.getByLabelText(/Thời gian/), { target: { value: '2026-11-15T08:00' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phiếu' }))

    await waitFor(() => {
      expect(sentBody(fetchMock, 'POST', '/api/car-wash/fund-entries')).toMatchObject({
        kind: 'OTHER_OUT',
        fundId: 10,
        toFundId: null,
      })
    })
  })

  it('chuyển quỹ vào chính quỹ đó thì báo hai quỹ phải khác nhau', async () => {
    const fetchMock = fakeApi({ ...expenseTypesApi, [todayBalancesPath()]: todayBalances })
    renderApp('OWNER', '/cashbook/new')

    fireEvent.click(await screen.findByRole('button', { name: 'Chuyển quỹ' }))
    fireEvent.change(screen.getByLabelText(/Số tiền/), { target: { value: '400000' } })
    fireEvent.change(screen.getByLabelText(/Đến quỹ/), { target: { value: '10' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phiếu' }))

    expect(await screen.findByText('Hai quỹ phải khác nhau')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/fund-entries')).toBeUndefined()
  })

  it('bấm Lưu phiếu khi còn ô sai thì đưa con trỏ về ô sai đầu tiên', async () => {
    fakeApi({ ...expenseTypesApi, [todayBalancesPath()]: todayBalances })
    renderApp('OWNER', '/cashbook/new')

    fireEvent.click(await screen.findByRole('button', { name: 'Lưu phiếu' }))

    expect(screen.getByLabelText(/Số tiền/)).toHaveFocus()
  })

  it('mất kết nối khi gửi thì tự gửi lại bằng cùng mã chống trùng', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true })
    let calls = 0
    const fetchMock = fakeApi({
      ...expenseTypesApi,
      [todayBalancesPath()]: todayBalances,
      'POST /api/car-wash/fund-entries': () => {
        calls += 1
        return calls === 1
          ? problemResponse(502, 'BAD_GATEWAY')
          : jsonResponse(200, { id: 9, code: 'PT000002' })
      },
    })
    const router = renderApp('OWNER', '/cashbook/new')

    fireEvent.click(await screen.findByRole('button', { name: 'Thu' }))
    fireEvent.change(screen.getByLabelText(/Số tiền/), { target: { value: '100000' } })
    fireEvent.change(screen.getByLabelText(/Lý do/), { target: { value: 'Thu tiền phế liệu' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phiếu' }))
    await vi.advanceTimersByTimeAsync(3_000)

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/cashbook')
    })
    const keys = fetchMock.mock.calls
      .filter(([, init]) => init?.method === 'POST')
      .map(([, init]) => (typeof init?.body === 'string' ? init.body : ''))
      .map((body) => (JSON.parse(body) as { idempotencyKey: string }).idempotencyKey)
    expect(keys).toHaveLength(2)
    expect(keys[0]).toBe(keys[1])
  })
})

const manualEntry: FundEntryDetail = {
  id: 2,
  code: 'PC000001',
  kind: 'OTHER_OUT',
  direction: 'OUT',
  fundId: 10,
  fundName: 'Tiền mặt',
  counterpartFundId: null,
  counterpartFundName: null,
  amount: 300_000,
  occurredAt: '2026-12-01T08:10:00Z',
  description: 'Chi tiền điện',
  orderId: null,
  invoiceCode: null,
  createdByName: 'Chủ tiệm',
  createdAt: '2026-12-01T08:10:00Z',
  status: 'ACTIVE',
  cancelReason: null,
  cancelledByName: null,
  cancelledAt: null,
  isManual: true,
  expenseTypeName: 'Tiền điện',
}

// Chi tiết phiếu, huỷ phiếu (F27)
describe('chi tiết phiếu', () => {
  it('huỷ phiếu tạo tay kèm lý do', async () => {
    const fetchMock = fakeApi({
      'GET /api/car-wash/fund-entries/2': () => jsonResponse(200, manualEntry),
      'POST /api/car-wash/fund-entries/2/cancel': () => noContentResponse(),
    })
    renderApp('OWNER', '/cashbook/entries/2')

    fireEvent.click(await screen.findByRole('button', { name: 'Huỷ phiếu' }))
    const sheet = screen.getByRole('dialog', { name: 'Huỷ phiếu' })
    fireEvent.change(within(sheet).getByLabelText(/Lý do huỷ/), {
      target: { value: 'Ghi nhầm số tiền' },
    })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Xác nhận huỷ' }))

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    })
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/fund-entries/2/cancel')).toEqual({
      reason: 'Ghi nhầm số tiền',
    })
  })

  it('phiếu tự tạo từ hoá đơn không có nút huỷ', async () => {
    const saleEntry: FundEntryDetail = {
      ...manualEntry,
      kind: 'SALE',
      direction: 'IN',
      orderId: 7,
      invoiceCode: 'HD000001',
      isManual: false,
      expenseTypeName: null,
    }
    fakeApi({ 'GET /api/car-wash/fund-entries/2': () => jsonResponse(200, saleEntry) })
    renderApp('OWNER', '/cashbook/entries/2')

    expect(await screen.findByText(/Muốn huỷ, hãy huỷ hoá đơn/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Huỷ phiếu' })).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Xem hoá đơn HD000001' })).toHaveAttribute(
      'href',
      '/orders/7',
    )
  })
})

// M20, mục Loại chi (F52)
describe('cài đặt loại chi', () => {
  it('ngừng dùng loại chi', async () => {
    let isActive = true
    const fetchMock = fakeApi({
      'GET /api/car-wash/expense-types': () =>
        jsonResponse(200, [{ id: 1, name: 'Tiền điện', isActive }]),
      'POST /api/car-wash/expense-types/1/deactivate': () => {
        isActive = false
        return noContentResponse()
      },
    })
    renderApp('OWNER', '/settings/expense-types')

    fireEvent.click(await screen.findByRole('button', { name: 'Ngừng dùng Tiền điện' }))

    expect(await screen.findByRole('button', { name: 'Dùng lại Tiền điện' })).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/expense-types/1/deactivate')).toEqual({})
  })
})
