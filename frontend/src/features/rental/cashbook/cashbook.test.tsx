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
import type { Fund, FundEntryDetail } from '../rentalApi'

const blockA = { id: 1, code: 'KA', name: 'Khu A', underMaintenanceSince: null }
const blockB = { id: 2, code: 'KB', name: 'Khu B', underMaintenanceSince: null }
const managerAccess = { isSuperAdmin: false, properties: [blockA] }
const superAdminAccess = { isSuperAdmin: true, properties: [blockA, blockB] }

const cashOfA: Fund = {
  id: 10,
  name: 'Tiền mặt',
  kind: 'CASH',
  bankName: null,
  accountNumber: null,
  openingBalance: 0,
  startDate: '2026-12-01',
  isActive: true,
  balance: 1500000,
}
const bankOfA: Fund = {
  ...cashOfA,
  id: 11,
  name: 'VCB Khu A',
  kind: 'BANK_ACCOUNT',
  bankName: 'Vietcombank',
  accountNumber: '0123',
  balance: 8000000,
}
const cashOfB: Fund = { ...cashOfA, id: 20, balance: 0 }

const transferToOther: FundEntryDetail = {
  id: 5,
  code: 'KA-CQ00001',
  kind: 'FUND_TRANSFER',
  direction: 'OUT',
  fundName: 'Tiền mặt',
  amount: 200000,
  occurredAt: '2026-12-12T02:00:00Z',
  description: 'Chuyển sang nhà trọ khác',
  status: 'ACTIVE',
  isBetweenProperties: true,
  counterpartFundName: null,
  counterpartPropertyName: null,
  counterpartCode: null,
  createdByName: 'Quản trị',
  createdAt: '2026-12-12T02:00:00Z',
  cancelReason: null,
  cancelledByName: null,
  cancelledAt: null,
}
const expense: FundEntryDetail = {
  ...transferToOther,
  id: 6,
  code: 'KA-PC00001',
  kind: 'EXPENSE',
  description: 'Sửa ống nước',
  isBetweenProperties: false,
}

const entriesPath = '/api/rental/properties/1/fund-entries'

function entriesOfThisMonth(extra = ''): string {
  const today = vietnamDateOf(new Date())
  return `GET ${entriesPath}?from=${today.slice(0, 8)}01&to=${today}${extra}`
}

function pageOf(items: readonly FundEntryDetail[]) {
  return () => jsonResponse(200, { items, totalCount: items.length, page: 1, pageSize: 20 })
}

const managerApi = {
  'GET /api/rental/access': () => jsonResponse(200, managerAccess),
  'GET /api/rental/properties/1/funds': () => jsonResponse(200, [cashOfA, bankOfA]),
}

function type(label: RegExp | string, value: string) {
  fireEvent.change(screen.getByLabelText(label), { target: { value } })
}

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('sổ quỹ khu (PF22, PM12)', () => {
  it('mở từ menu, hiện số dư từng quỹ và phiếu tháng này, lọc theo quỹ', async () => {
    fakeApi({
      ...managerApi,
      'GET /api/rental/properties/1/rooms': () => jsonResponse(200, []),
      [entriesOfThisMonth()]: pageOf([expense, transferToOther]),
      [entriesOfThisMonth('&fundId=11')]: pageOf([]),
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/rooms')

    const menu = screen.getByRole('navigation', { name: 'Menu dưới' })
    fireEvent.click(await within(menu).findByRole('link', { name: 'Sổ quỹ' }))

    const balances = await screen.findByRole('list', { name: 'Số dư từng quỹ' })
    expect(within(balances).getByText(/1\.500\.000/)).toBeInTheDocument()
    expect(within(balances).getByText(/8\.000\.000/)).toBeInTheDocument()
    expect(await screen.findByText('Sửa ống nước')).toBeInTheDocument()

    type('Lọc theo quỹ', '11')
    expect(await screen.findByText('Không có phiếu nào trong thời gian này')).toBeInTheDocument()
  })

  it('tạo phiếu chi: thiếu lý do thì báo, đủ thì gửi một lần rồi về sổ quỹ (PF17)', async () => {
    const fetchMock = fakeApi({
      ...managerApi,
      [entriesOfThisMonth()]: pageOf([]),
      [`POST ${entriesPath}`]: () => jsonResponse(201, { id: 6, code: 'KA-PC00001' }),
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/cashbook/new')
    await screen.findByLabelText(/Số tiền/)

    type(/Số tiền/, '200.000')
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phiếu' }))
    expect(screen.getByText('Nhập lý do')).toBeInTheDocument()

    type(/Lý do/, 'Sửa ống nước')
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phiếu' }))

    expect(await screen.findByText('Đã lưu phiếu KA-PC00001')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', entriesPath)).toEqual({
      idempotencyKey: expect.any(String) as unknown,
      kind: 'EXPENSE',
      amount: 200000,
      fundId: 10,
      toFundId: null,
      description: 'Sửa ống nước',
      occurredAt: null,
    })
  })

  it('chi quá số dư thì nhắc quỹ sẽ âm', async () => {
    fakeApi(managerApi)
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/cashbook/new')
    await screen.findByLabelText(/Số tiền/)

    type(/Số tiền/, '1.500.001')

    expect(screen.getByText(/quỹ sẽ âm/)).toBeInTheDocument()
  })

  it('cấp cao nhất chuyển sang quỹ của khu khác', async () => {
    const fetchMock = fakeApi({
      ...managerApi,
      'GET /api/rental/access': () => jsonResponse(200, superAdminAccess),
      'GET /api/rental/properties/2/funds': () => jsonResponse(200, [cashOfB]),
      [entriesOfThisMonth()]: pageOf([]),
      [`POST ${entriesPath}`]: () => jsonResponse(201, { id: 5, code: 'KA-CQ00001' }),
    })
    renderApp('SUPER_ADMIN', '/rental/properties/1/cashbook/new')
    fireEvent.click(await screen.findByRole('button', { name: 'Chuyển quỹ' }))

    type(/Số tiền/, '200.000')
    type(/Đến nhà trọ/, '2')
    const destination = await screen.findByLabelText(/Đến quỹ/)
    await within(destination).findByRole('option', { name: 'Tiền mặt' })
    type(/Đến quỹ/, '20')
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phiếu' }))

    await screen.findByText('Đã lưu phiếu KA-CQ00001')
    expect(sentBody(fetchMock, 'POST', entriesPath)).toMatchObject({
      kind: 'FUND_TRANSFER',
      fundId: 10,
      toFundId: 20,
      description: null,
    })
  })

  it('quản lý khu chuyển quỹ chỉ chọn được quỹ của khu mình', async () => {
    fakeApi(managerApi)
    // Đường dẫn của nút "Chuyển quỹ" ở sổ quỹ
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/cashbook/new?kind=FUND_TRANSFER')

    expect(await screen.findByLabelText(/Đến quỹ/)).toBeInTheDocument()
    expect(screen.queryByLabelText(/Đến nhà trọ/)).not.toBeInTheDocument()
  })

  it('huỷ phiếu phải có lý do', async () => {
    const fetchMock = fakeApi({
      ...managerApi,
      [`GET ${entriesPath}/6`]: () => jsonResponse(200, expense),
      [`POST ${entriesPath}/6/cancel`]: noContentResponse,
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/cashbook/6')
    fireEvent.click(await screen.findByRole('button', { name: 'Huỷ phiếu' }))

    const sheet = screen.getByRole('dialog')
    fireEvent.change(within(sheet).getByRole('textbox'), { target: { value: 'Ghi nhầm' } })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Xác nhận huỷ' }))

    await waitFor(() => {
      expect(sentBody(fetchMock, 'POST', `${entriesPath}/6/cancel`)).toEqual({ reason: 'Ghi nhầm' })
    })
  })

  it('quản lý khu không huỷ được phiếu chuyển quỹ giữa hai khu và không thấy tên khu kia', async () => {
    fakeApi({
      ...managerApi,
      [`GET ${entriesPath}/5`]: () => jsonResponse(200, transferToOther),
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/cashbook/5')

    expect(await screen.findByText(/chỉ quản trị huỷ được/)).toBeInTheDocument()
    expect(screen.getByText('Nhà trọ khác')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Huỷ phiếu' })).not.toBeInTheDocument()
  })
})

describe('quỹ và tài khoản của khu (PM16)', () => {
  it('thêm tài khoản; trùng tên thì báo dưới ô tên', async () => {
    const fetchMock = fakeApi({
      ...managerApi,
      'POST /api/rental/properties/1/funds': () => problemResponse(409, 'FUND_NAME_TAKEN'),
    })
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/settings/funds')
    fireEvent.click(await screen.findByRole('button', { name: '+ Thêm tài khoản' }))

    type(/Tên gợi nhớ/, 'VCB Khu A')
    type(/Số dư ban đầu/, '500.000')
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }))

    await waitFor(() => {
      expect(screen.getByLabelText(/Tên gợi nhớ/)).toBeInvalid()
    })
    expect(sentBody(fetchMock, 'POST', '/api/rental/properties/1/funds')).toMatchObject({
      name: 'VCB Khu A',
      openingBalance: 500000,
      isActive: true,
    })
  })

  it('quỹ tiền mặt chỉ sửa số dư ban đầu và ngày bắt đầu', async () => {
    fakeApi(managerApi)
    renderApp('PROPERTY_MANAGER', '/rental/properties/1/settings/funds')

    fireEvent.click(await screen.findByRole('button', { name: /^Tiền mặt/ }))

    expect(screen.getByLabelText(/Số dư ban đầu/)).toBeInTheDocument()
    expect(screen.queryByLabelText(/Tên gợi nhớ/)).not.toBeInTheDocument()
    expect(screen.queryByLabelText('Đang dùng')).not.toBeInTheDocument()
  })
})
