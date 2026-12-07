import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, jsonResponse } from '../../../test/fakeApi'
import { renderApp } from '../../../test/renderApp'
import type { CategorySummary } from '../catalog/categories/categoriesApi'
import type { ProductSummary } from '../catalog/products/productsApi'
import type { StockItem, StockListPage, StockMovement } from './inventoryApi'

const categoriesPath = 'GET /api/car-wash/categories'
const stockPath = 'GET /api/car-wash/stock'

const oilCategory: CategorySummary = {
  id: 2,
  parentId: null,
  name: 'Nhớt',
  sortOrder: 1,
  isHidden: false,
  onSaleProductCount: 2,
}

// Ví dụ 6.6: 20 lít giá vốn 105.000đ
const oil: StockItem = {
  productId: 6,
  code: 'SP000006',
  categoryId: 2,
  name: 'Nhớt Castrol',
  unit: 'lít',
  stockQuantity: '20',
  costPrice: '105000',
  stockValue: 2_100_000,
}
const glassWater: StockItem = {
  productId: 7,
  code: 'SP000007',
  categoryId: 2,
  name: 'Nước kính',
  unit: 'chai',
  stockQuantity: '-2',
  costPrice: '15000',
  stockValue: -30_000,
}

function stockPage(items: readonly StockItem[], totalStockValue: number): StockListPage {
  return { items, totalCount: items.length, page: 1, pageSize: 50, totalStockValue }
}

afterEach(() => {
  vi.unstubAllGlobals()
})

// M23 (F44)
describe('tồn kho', () => {
  it('hiện tổng giá trị tồn, tồn, giá vốn; tồn âm chữ đỏ và nhắc nhập hàng', async () => {
    fakeApi({
      [categoriesPath]: () => jsonResponse(200, [oilCategory]),
      [stockPath]: () => jsonResponse(200, stockPage([oil, glassWater], 2_070_000)),
    })
    renderApp('OWNER', '/inventory')

    expect(await screen.findByText('2.070.000đ')).toBeInTheDocument()
    const oilRow = screen.getByRole('link', { name: /Nhớt Castrol/ })
    expect(oilRow).toHaveTextContent('Tồn 20 lít')
    expect(oilRow).toHaveTextContent('Giá vốn 105.000đ · Giá trị tồn 2.100.000đ')
    expect(oilRow).toHaveAttribute('href', '/inventory/products/6')
    const glassRow = screen.getByRole('link', { name: /Nước kính/ })
    expect(within(glassRow).getByText('Tồn −2 chai')).toHaveClass('inventory-out-of-stock')
    expect(glassRow).toHaveTextContent('Hãy nhập hàng hoặc kiểm kho')
  })

  it('lọc Hết hoặc âm và thư mục gửi lên máy chủ', async () => {
    const fetchMock = fakeApi({
      [categoriesPath]: () => jsonResponse(200, [oilCategory]),
      [stockPath]: () => jsonResponse(200, stockPage([oil, glassWater], 2_070_000)),
      [`${stockPath}?filter=OUT_OF_STOCK`]: () =>
        jsonResponse(200, stockPage([glassWater], 2_070_000)),
      [`${stockPath}?categoryId=2&filter=OUT_OF_STOCK`]: () =>
        jsonResponse(200, stockPage([glassWater], 2_070_000)),
    })
    renderApp('OWNER', '/inventory')
    await screen.findByRole('link', { name: /Nhớt Castrol/ })

    fireEvent.click(screen.getByRole('button', { name: 'Chỉ hàng hết hoặc âm' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Nhớt' }))

    await screen.findByRole('button', { name: 'Nhớt', pressed: true })
    expect(screen.queryByRole('link', { name: /Nhớt Castrol/ })).not.toBeInTheDocument()
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/car-wash/stock?categoryId=2&filter=OUT_OF_STOCK',
      expect.anything(),
    )
  })

  it('bấm lại Chỉ hàng hết hoặc âm thì hiện lại mọi hàng', async () => {
    fakeApi({
      [categoriesPath]: () => jsonResponse(200, [oilCategory]),
      [stockPath]: () => jsonResponse(200, stockPage([oil, glassWater], 2_070_000)),
      [`${stockPath}?filter=OUT_OF_STOCK`]: () =>
        jsonResponse(200, stockPage([glassWater], 2_070_000)),
    })
    renderApp('OWNER', '/inventory')
    await screen.findByRole('link', { name: /Nhớt Castrol/ })
    const outOfStockOnly = screen.getByRole('button', { name: 'Chỉ hàng hết hoặc âm' })

    fireEvent.click(outOfStockOnly)
    await waitFor(() => {
      expect(screen.queryByRole('link', { name: /Nhớt Castrol/ })).not.toBeInTheDocument()
    })
    fireEvent.click(outOfStockOnly)

    expect(await screen.findByRole('link', { name: /Nhớt Castrol/ })).toBeInTheDocument()
    expect(outOfStockOnly).toHaveAttribute('aria-pressed', 'false')
  })

  it('chưa có hàng theo dõi kho thì chỉ đường sang danh sách hàng hoá', async () => {
    fakeApi({
      [categoriesPath]: () => jsonResponse(200, [oilCategory]),
      [stockPath]: () => jsonResponse(200, stockPage([], 0)),
    })
    renderApp('OWNER', '/inventory')

    expect(await screen.findByText('Chưa có hàng nào theo dõi tồn kho')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Mở danh sách hàng hoá' })).toHaveAttribute(
      'href',
      '/products',
    )
  })
})

const oilProduct = {
  id: 6,
  code: 'SP000006',
  categoryId: 2,
  name: 'Nhớt Castrol',
  unaccentedName: 'nhot castrol',
  salePrice: 150_000,
  discountType: null,
  discountAmount: null,
  discountPercent: null,
  discountedPrice: 150_000,
  unit: 'lít',
  allowsFractionalQuantity: true,
  requiresPriceAtSale: false,
  costPrice: '105000',
  isStockTracked: true,
  stockQuantity: '18.5',
  status: 'ON_SALE',
  hasSales: true,
} satisfies ProductSummary

function movement(overrides: Partial<StockMovement> & Pick<StockMovement, 'id'>): StockMovement {
  return {
    kind: 'PURCHASE',
    quantity: '10',
    unitCostPrice: '110000',
    stockQuantityAfter: '20',
    costPriceAfter: '105000',
    orderId: null,
    invoiceCode: null,
    stockDocumentId: 3,
    stockDocumentCode: 'NK000001',
    createdAt: '2026-12-05T03:00:00Z',
    ...overrides,
  }
}

// F44
describe('lịch sử nhập xuất', () => {
  it('mỗi lần nhập, bán có số lượng có dấu, tồn và giá vốn sau đó; bán mở hoá đơn', async () => {
    const sale = movement({
      id: 2,
      kind: 'SALE',
      quantity: '-1.5',
      stockQuantityAfter: '18.5',
      orderId: 9,
      invoiceCode: 'HD000009',
      stockDocumentId: null,
      stockDocumentCode: null,
      createdAt: '2026-12-06T03:00:00Z',
    })
    fakeApi({
      'GET /api/car-wash/products/6': () => jsonResponse(200, oilProduct),
      'GET /api/car-wash/stock/6/movements': () =>
        jsonResponse(200, {
          items: [sale, movement({ id: 1 })],
          totalCount: 2,
          page: 1,
          pageSize: 50,
        }),
    })
    renderApp('OWNER', '/inventory/products/6')

    expect(
      await screen.findByRole('heading', { name: 'Lịch sử nhập xuất: Nhớt Castrol' }),
    ).toBeInTheDocument()
    const [saleRow, purchaseRow] = within(
      await screen.findByRole('list', { name: 'Lịch sử nhập xuất' }),
    ).getAllByRole('listitem')
    expect(saleRow).toHaveTextContent('Bán −1,5 lít')
    expect(saleRow).toHaveTextContent('Tồn sau 18,5 lít · Giá vốn 105.000đ')
    expect(screen.getByRole('link', { name: 'Hoá đơn HD000009' })).toHaveAttribute(
      'href',
      '/orders/9',
    )
    expect(purchaseRow).toHaveTextContent('Nhập hàng +10 lít')
    expect(screen.getByRole('link', { name: 'Phiếu NK000001' })).toHaveAttribute(
      'href',
      '/inventory/documents/3',
    )
  })
})
