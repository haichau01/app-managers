import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import { fakeApi, jsonResponse, noContentResponse, sentBody } from '../../../test/fakeApi'
import { renderApp } from '../../../test/renderApp'
import type { CashbookBalances, FundSummary } from '../cashbook/cashbookApi'
import type { ProductSummary } from '../catalog/products/productsApi'
import type { StockDocumentDetail } from './inventoryApi'

const productsPath = 'GET /api/car-wash/products'
const createPath = 'POST /api/car-wash/stock-documents'

function product(overrides: Partial<ProductSummary> & Pick<ProductSummary, 'id' | 'name'>) {
  return {
    code: `SP${String(overrides.id).padStart(6, '0')}`,
    categoryId: 2,
    unaccentedName: overrides.name.toLowerCase(),
    salePrice: 150_000,
    discountType: null,
    discountAmount: null,
    discountPercent: null,
    discountedPrice: 150_000,
    unit: 'lít',
    allowsFractionalQuantity: true,
    requiresPriceAtSale: false,
    costPrice: '100000',
    isStockTracked: true,
    stockQuantity: '10',
    status: 'ON_SALE',
    hasSales: false,
    ...overrides,
  } satisfies ProductSummary
}

// Ví dụ 6.6: tồn 10 lít giá vốn 100.000đ, nhập thêm 10 lít giá 110.000đ
const oil = product({ id: 6, name: 'Nhớt Castrol' })
const glassWater = product({
  id: 7,
  name: 'Nước kính',
  unit: 'chai',
  allowsFractionalQuantity: false,
  stockQuantity: '3',
})
const washing = product({ id: 1, name: 'Rửa xe máy', isStockTracked: false, stockQuantity: '0' })

const cashFund: FundSummary = {
  id: 10,
  name: 'Tiền mặt',
  kind: 'CASH',
  bankName: null,
  accountNumber: null,
  isDefault: false,
  isActive: true,
  openingBalance: 500_000,
  startDate: '2026-11-01',
}

function todayBalancesPath() {
  const today = vietnamDateOf(new Date())
  return `GET /api/car-wash/funds/balances?from=${today}&to=${today}`
}

function todayBalances() {
  const today = vietnamDateOf(new Date())
  const cash = {
    opening: 500_000,
    totalIn: 0,
    totalOut: 0,
    closing: 500_000,
    hasStartDateInPeriod: false,
  }
  const balances: CashbookBalances = {
    from: today,
    to: today,
    cash,
    bankAccounts: { ...cash, opening: 0, closing: 0 },
    total: cash,
    funds: [{ fund: cashFund, balance: cash }],
  }
  return jsonResponse(200, balances)
}

function formApi(extra: Record<string, () => Response> = {}) {
  return fakeApi({
    [productsPath]: () => jsonResponse(200, [oil, glassWater, washing]),
    [todayBalancesPath()]: todayBalances,
    'GET /api/car-wash/stock': () =>
      jsonResponse(200, { items: [], totalCount: 0, page: 1, pageSize: 50, totalStockValue: 0 }),
    'GET /api/car-wash/categories': () => jsonResponse(200, []),
    ...extra,
  })
}

function addProduct(name: RegExp) {
  const select = screen.getByLabelText(/Thêm hàng/)
  const option = within(select).getByRole('option', { name })
  fireEvent.change(select, { target: { value: (option as HTMLOptionElement).value } })
}

afterEach(() => {
  vi.unstubAllGlobals()
})

// M24 (F45, F46, NT18, NT19)
describe('phiếu kho', () => {
  it('nhập hàng: chỉ chọn được hàng theo dõi kho, tính thành tiền, gửi kèm quỹ trả tiền', async () => {
    const fetchMock = formApi({
      [createPath]: () => jsonResponse(200, { id: 3, code: 'NK000001' }),
    })
    renderApp('OWNER', '/inventory/documents/new?kind=PURCHASE')
    await screen.findByLabelText(/Thêm hàng/)

    expect(screen.queryByRole('option', { name: /Rửa xe máy/ })).not.toBeInTheDocument()
    addProduct(/Nhớt Castrol/)
    fireEvent.change(screen.getByLabelText(/Số lượng nhập/), { target: { value: '10' } })
    fireEvent.change(screen.getByLabelText(/Giá một đơn vị/), { target: { value: '110000' } })
    fireEvent.change(screen.getByLabelText('Nhà cung cấp'), { target: { value: 'Đại lý A' } })
    fireEvent.change(screen.getByLabelText(/Trả tiền từ quỹ/), { target: { value: '10' } })

    expect(screen.getByText('Thành tiền 1.100.000đ')).toBeInTheDocument()
    expect(screen.getByText(/Sau phiếu này quỹ sẽ âm/)).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phiếu' }))

    expect(await screen.findByText('Đã lưu phiếu NK000001')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/stock-documents')).toMatchObject({
      kind: 'PURCHASE',
      supplierName: 'Đại lý A',
      note: null,
      fundId: 10,
      lines: [{ productId: 6, quantity: '10', unitPrice: 110_000, bookQuantity: null }],
    })
  })

  it('kiểm kho: số đếm 0 hợp lệ, gửi tồn sổ, không có giá', async () => {
    const fetchMock = formApi({
      [createPath]: () => jsonResponse(200, { id: 4, code: 'KK000001' }),
    })
    renderApp('OWNER', '/inventory/documents/new?kind=STOCKTAKE')
    await screen.findByLabelText(/Thêm hàng/)

    addProduct(/Nước kính/)
    expect(screen.getByText('Tồn sổ 3 chai')).toBeInTheDocument()
    fireEvent.change(screen.getByLabelText(/Số đếm thực tế/), { target: { value: '0' } })

    expect(screen.getByText('Chênh lệch −3 chai')).toBeInTheDocument()
    expect(screen.queryByLabelText(/Giá/)).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phiếu' }))

    await screen.findByText('Đã lưu phiếu KK000001')
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/stock-documents')).toMatchObject({
      kind: 'STOCKTAKE',
      fundId: null,
      lines: [{ productId: 7, quantity: '0', unitPrice: null, bookQuantity: '3' }],
    })
  })

  it('hàng chỉ bán số nguyên thì báo lỗi số lẻ, chưa thêm hàng thì báo thêm hàng', async () => {
    formApi()
    renderApp('OWNER', '/inventory/documents/new?kind=STOCKTAKE')
    await screen.findByLabelText(/Thêm hàng/)

    fireEvent.click(screen.getByRole('button', { name: 'Lưu phiếu' }))
    expect(screen.getByText('Thêm ít nhất một hàng')).toBeInTheDocument()

    addProduct(/Nước kính/)
    fireEvent.change(screen.getByLabelText(/Số đếm thực tế/), { target: { value: '1,5' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phiếu' }))
    expect(screen.getByText('Hàng này chỉ nhận số lượng nguyên')).toBeInTheDocument()
  })

  it('tồn đổi trong lúc kiểm thì hiện tồn mới, lần lưu sau gửi tồn mới cùng mã chống trùng', async () => {
    let calls = 0
    const fetchMock = formApi({
      [createPath]: () => {
        calls += 1
        return calls === 1
          ? jsonResponse(409, {
              status: 409,
              code: 'STOCK_CHANGED',
              productId: 7,
              stockQuantity: '2',
            })
          : jsonResponse(200, { id: 4, code: 'KK000001' })
      },
    })
    renderApp('OWNER', '/inventory/documents/new?kind=STOCKTAKE')
    await screen.findByLabelText(/Thêm hàng/)
    addProduct(/Nước kính/)
    fireEvent.change(screen.getByLabelText(/Số đếm thực tế/), { target: { value: '2' } })

    fireEvent.click(screen.getByRole('button', { name: 'Lưu phiếu' }))

    expect(await screen.findByText(/Tồn vừa đổi thành 2 chai/)).toBeInTheDocument()
    expect(screen.getByText('Chênh lệch 0 chai')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Lưu phiếu' }))
    await screen.findByText('Đã lưu phiếu KK000001')
    const bodies = fetchMock.mock.calls
      .filter(([, init]) => init?.method === 'POST')
      .map(
        ([, init]) =>
          JSON.parse(init?.body as string) as {
            idempotencyKey: string
            lines: { bookQuantity: string }[]
          },
      )
    expect(bodies[1]?.lines[0]?.bookQuantity).toBe('2')
    expect(bodies[1]?.idempotencyKey).toBe(bodies[0]?.idempotencyKey)
  })

  it('mở từ bật theo dõi ở M11 thì chọn sẵn tồn ban đầu của hàng đó', async () => {
    formApi()
    renderApp('OWNER', '/inventory/documents/new?kind=OPENING&productId=6')

    expect(
      await screen.findByRole('button', { name: 'Tồn ban đầu', pressed: true }),
    ).toBeInTheDocument()
    expect(
      within(screen.getByRole('list', { name: 'Các dòng hàng' })).getByText(/Nhớt Castrol/),
    ).toBeInTheDocument()
    expect(screen.getByLabelText(/Giá vốn một đơn vị/)).toBeInTheDocument()
  })
})

const purchase: StockDocumentDetail = {
  id: 3,
  code: 'NK000001',
  kind: 'PURCHASE',
  supplierName: 'Đại lý A',
  note: null,
  totalAmount: 1_100_000,
  fundId: 10,
  fundName: 'Tiền mặt',
  fundEntryId: 8,
  fundEntryCode: 'PC000002',
  createdByName: 'Chủ tiệm',
  createdAt: '2026-12-05T03:00:00Z',
  status: 'ACTIVE',
  cancelReason: null,
  cancelledByName: null,
  cancelledAt: null,
  lines: [
    {
      productId: 6,
      productCode: 'SP000006',
      productName: 'Nhớt Castrol',
      unit: 'lít',
      quantity: '10',
      bookQuantity: null,
      unitPrice: 110_000,
      lineAmount: 1_100_000,
    },
  ],
}

// M24 chi tiết phiếu, 6.6 quy tắc 7
describe('chi tiết phiếu kho', () => {
  it('phiếu nhập có phiếu chi đi kèm và huỷ được kèm lý do', async () => {
    let isCancelled = false
    const fetchMock = fakeApi({
      'GET /api/car-wash/stock-documents/3': () =>
        jsonResponse(
          200,
          isCancelled ? { ...purchase, status: 'CANCELLED', cancelReason: 'Nhập nhầm' } : purchase,
        ),
      'POST /api/car-wash/stock-documents/3/cancel': () => {
        isCancelled = true
        return noContentResponse()
      },
    })
    renderApp('OWNER', '/inventory/documents/3')

    expect(await screen.findByRole('heading', { name: 'Phiếu NK000001' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Xem phiếu chi PC000002' })).toHaveAttribute(
      'href',
      '/cashbook/entries/8',
    )
    fireEvent.click(screen.getByRole('button', { name: 'Huỷ phiếu' }))
    const sheet = screen.getByRole('dialog', { name: 'Huỷ phiếu nhập' })
    expect(sheet).toHaveTextContent('Phiếu chi PC000002 cũng bị huỷ')
    fireEvent.change(within(sheet).getByLabelText(/Lý do/), { target: { value: 'Nhập nhầm' } })
    fireEvent.click(within(sheet).getByRole('button', { name: 'Xác nhận huỷ' }))

    expect(await screen.findByText(/Phiếu đã huỷ/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Huỷ phiếu' })).not.toBeInTheDocument()
    await waitFor(() => {
      expect(sentBody(fetchMock, 'POST', '/api/car-wash/stock-documents/3/cancel')).toEqual({
        reason: 'Nhập nhầm',
      })
    })
  })

  it('phiếu kiểm kho không có nút huỷ', async () => {
    fakeApi({
      'GET /api/car-wash/stock-documents/4': () =>
        jsonResponse(200, {
          ...purchase,
          id: 4,
          code: 'KK000001',
          kind: 'STOCKTAKE',
          fundEntryId: null,
          fundEntryCode: null,
        }),
    })
    renderApp('OWNER', '/inventory/documents/4')

    expect(await screen.findByText(/lập phiếu kiểm kho mới/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Huỷ phiếu' })).not.toBeInTheDocument()
  })
})
