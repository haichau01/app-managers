import { fireEvent, screen, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, jsonResponse } from '../../../test/fakeApi'
import { renderApp } from '../../../test/renderApp'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import type { CategoryReport, ProductInvoicePage, ProductReport } from './reportsApi'

const today = vietnamDateOf(new Date())
const range = `from=${today}&to=${today}`
const categoriesPath = `GET /api/car-wash/reports/categories?${range}`
const catalogCategoriesPath = 'GET /api/car-wash/categories'

// Đơn mẫu 6.2 và giá vốn ví dụ 6.6: nhớt 5,5 lít, lợi nhuận gộp 259.286đ
const categoryReport: CategoryReport = {
  from: today,
  to: today,
  categoryCount: 2,
  quantity: '6.5',
  netRevenue: 1_500_000,
  costAmount: 1_155_000,
  grossProfit: 345_000,
  hasMissingCost: false,
  rows: [
    {
      categoryId: 2,
      name: 'Nhớt',
      isDirect: false,
      quantity: '5.5',
      netRevenue: 1_414_286,
      costAmount: 1_155_000,
      grossProfit: 259_286,
      hasMissingCost: false,
      children: [
        {
          categoryId: 5,
          name: 'Nhớt hộp',
          isDirect: false,
          quantity: '5',
          netRevenue: 1_000_000,
          costAmount: 900_000,
          grossProfit: 100_000,
          hasMissingCost: false,
          children: [],
        },
        {
          categoryId: 2,
          name: 'Nhớt',
          isDirect: true,
          quantity: '0.5',
          netRevenue: 414_286,
          costAmount: 255_000,
          grossProfit: 159_286,
          hasMissingCost: false,
          children: [],
        },
      ],
    },
    {
      categoryId: 1,
      name: 'Rửa xe',
      isDirect: false,
      quantity: '1',
      netRevenue: 85_714,
      costAmount: 0,
      grossProfit: 85_714,
      hasMissingCost: false,
      children: [],
    },
  ],
}

const productReport: ProductReport = {
  from: today,
  to: today,
  categoryId: 2,
  categoryName: 'Nhớt',
  isFiltered: false,
  productCount: 1,
  quantity: '5.5',
  netRevenue: 1_414_286,
  costAmount: 0,
  grossProfit: 1_414_286,
  hasMissingCost: true,
  rows: [
    {
      productId: 14,
      productCode: 'SP000014',
      productName: 'Nhớt (lít)',
      unit: 'lít',
      quantity: '5.5',
      netRevenue: 1_414_286,
      costAmount: 0,
      grossProfit: 1_414_286,
      hasMissingCost: true,
    },
  ],
}

const invoicePage: ProductInvoicePage = {
  from: today,
  to: today,
  productId: 14,
  productCode: 'SP000014',
  productName: 'Nhớt (lít)',
  categoryId: 2,
  categoryName: 'Nhớt',
  totals: {
    invoiceCount: 1,
    quantity: '5.5',
    listAmount: 1_540_000,
    netRevenue: 1_414_286,
    difference: 125_714,
    costAmount: 1_155_000,
    grossProfit: 259_286,
    hasMissingCost: false,
  },
  items: [
    {
      orderId: 7,
      invoiceCode: 'HD000001',
      completedAt: '2026-12-01T06:46:00Z',
      quantity: '5.5',
      listAmount: 1_540_000,
      netRevenue: 1_414_286,
      difference: 125_714,
      costAmount: 1_155_000,
      grossProfit: 259_286,
      hasMissingCost: false,
    },
  ],
  page: 1,
  pageSize: 50,
}

afterEach(() => {
  vi.unstubAllGlobals()
})

// M15 (F30, F47; NT15)
describe('báo cáo theo danh mục', () => {
  it('dòng tổng ở đầu, danh mục bấm sang hàng hoá cùng kỳ', async () => {
    fakeApi({ [categoriesPath]: () => jsonResponse(200, categoryReport) })
    renderApp('OWNER', '/reports')

    const total = await screen.findByRole('rowheader', { name: 'Tổng: 2' })
    expect(total.closest('tr')).toHaveTextContent('1.500.000đ')
    expect(screen.getAllByRole('row')[2]).toHaveTextContent('1.414.286đ')
    expect(screen.getAllByRole('row')[2]).not.toHaveTextContent('%')
    expect(screen.getByRole('link', { name: 'Nhớt' })).toHaveAttribute(
      'href',
      '/reports/products?period=TODAY&category=2',
    )
    expect(screen.queryByRole('columnheader', { name: /Giá vốn/ })).not.toBeInTheDocument()
  })

  it('mở danh mục cha thì thấy con và dòng Trực tiếp', async () => {
    fakeApi({ [categoriesPath]: () => jsonResponse(200, categoryReport) })
    renderApp('OWNER', '/reports')

    fireEvent.click(await screen.findByRole('button', { name: 'Mở danh mục con của Nhớt' }))

    // Mục 4.5: con gom theo cha lúc bán, nên M16 của con chỉ lấy phần bán dưới cha này
    expect(screen.getByRole('link', { name: 'Nhớt hộp' })).toHaveAttribute(
      'href',
      '/reports/products?period=TODAY&category=5&parent=2',
    )
    expect(screen.getByRole('rowheader', { name: 'Trực tiếp' }).closest('tr')).toHaveTextContent(
      '414.286đ',
    )
  })

  it('Mở tất cả mở mọi danh mục có con, bấm lần nữa thì thu gọn', async () => {
    fakeApi({ [categoriesPath]: () => jsonResponse(200, categoryReport) })
    renderApp('OWNER', '/reports')

    fireEvent.click(await screen.findByRole('button', { name: 'Mở tất cả' }))
    expect(screen.getByRole('link', { name: 'Nhớt hộp' })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Thu gọn tất cả' }))
    expect(screen.queryByRole('link', { name: 'Nhớt hộp' })).not.toBeInTheDocument()
  })

  it('Hiện lợi nhuận thêm cột giá vốn, lợi nhuận gộp và giữ trên đường dẫn', async () => {
    fakeApi({ [categoriesPath]: () => jsonResponse(200, categoryReport) })
    renderApp('OWNER', '/reports')
    await screen.findByRole('rowheader', { name: 'Tổng: 2' })

    fireEvent.click(screen.getByRole('button', { name: 'Hiện lợi nhuận' }))

    expect(screen.getByRole('columnheader', { name: /Lợi nhuận gộp/ })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Nhớt' })).toHaveAttribute(
      'href',
      '/reports/products?period=TODAY&profit=1&category=2',
    )
  })

  it('bấm tiêu đề cột để sắp xếp', async () => {
    fakeApi({ [categoriesPath]: () => jsonResponse(200, categoryReport) })
    renderApp('OWNER', '/reports')
    await screen.findByRole('rowheader', { name: 'Tổng: 2' })

    fireEvent.click(screen.getByRole('button', { name: /DT thuần/ }))

    // Hàng 1 là tiêu đề cột, hàng 2 là dòng tổng
    expect(screen.getAllByRole('row')[2]).toHaveTextContent('Rửa xe')
  })

  it('không có doanh thu thì báo', async () => {
    fakeApi({
      [categoriesPath]: () => jsonResponse(200, { ...categoryReport, categoryCount: 0, rows: [] }),
    })
    renderApp('OWNER', '/reports')

    expect(await screen.findByText('Không có doanh thu trong thời gian này')).toBeInTheDocument()
  })

  it('thu ngân không mở được', () => {
    fakeApi({})
    renderApp('CASHIER', '/reports')

    expect(screen.getByText('Bạn không có quyền xem mục này')).toBeInTheDocument()
  })
})

// M16 (F31)
describe('báo cáo theo hàng hoá', () => {
  it('hàng theo dõi kho chưa có giá vốn thì ghi rõ', async () => {
    fakeApi({
      [catalogCategoriesPath]: () => jsonResponse(200, []),
      [`GET /api/car-wash/reports/products?${range}&categoryId=2`]: () =>
        jsonResponse(200, productReport),
    })
    renderApp('OWNER', '/reports/products?period=TODAY&profit=1&category=2')

    // Cả dòng tổng và dòng hàng đều ghi
    expect(await screen.findAllByText('Chưa có giá vốn')).toHaveLength(2)
    expect(screen.queryByRole('navigation', { name: 'Đường dẫn' })).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Nhớt \(lít\)/ })).toHaveAttribute(
      'href',
      '/reports/products/14?period=TODAY&profit=1&category=2',
    )
  })

  it('nhiều hơn 50 hàng thì chia trang', async () => {
    const rows = Array.from({ length: 51 }, (_, index) => ({
      ...productReport.rows[0],
      productId: index + 1,
      productName: `Hàng ${String(index + 1).padStart(2, '0')}`,
    }))
    fakeApi({
      [catalogCategoriesPath]: () => jsonResponse(200, []),
      [`GET /api/car-wash/reports/products?${range}`]: () =>
        jsonResponse(200, { ...productReport, productCount: 51, rows }),
    })
    renderApp('OWNER', '/reports/products?period=TODAY&sort=name&dir=ASC')

    expect(await screen.findByText('Hàng 50')).toBeInTheDocument()
    expect(screen.queryByText('Hàng 51')).not.toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: /Sau/ }))

    expect(screen.getByText('Hàng 51')).toBeInTheDocument()
    expect(screen.queryByText('Hàng 50')).not.toBeInTheDocument()
  })

  it('mở từ dòng danh mục con thì gửi cả danh mục cha', async () => {
    fakeApi({
      [catalogCategoriesPath]: () => jsonResponse(200, []),
      [`GET /api/car-wash/reports/products?${range}&categoryId=5&parentCategoryId=2`]: () =>
        jsonResponse(200, productReport),
    })
    renderApp('OWNER', '/reports/products?period=TODAY&category=5&parent=2')

    expect(await screen.findByRole('link', { name: /Nhớt \(lít\)/ })).toHaveAttribute(
      'href',
      '/reports/products/14?period=TODAY&category=5&parent=2',
    )
  })
})

// M17 (F32; NT06)
describe('hoá đơn chứa một hàng hoá', () => {
  it('chỉ phần của hàng hoá, có tổng và chênh lệch; bấm hoá đơn mở chi tiết', async () => {
    fakeApi({
      [`GET /api/car-wash/reports/products/14/invoices?${range}&categoryId=2`]: () =>
        jsonResponse(200, invoicePage),
    })
    renderApp('OWNER', '/reports/products/14?period=TODAY&category=2')

    expect(await screen.findByRole('heading', { name: 'Nhớt (lít)' })).toBeInTheDocument()
    expect(screen.getAllByText('1.414.286đ').length).toBeGreaterThan(0)
    expect(screen.getAllByText('125.714đ').length).toBeGreaterThan(0)
    expect(screen.getByRole('link', { name: /HD000001/ })).toHaveAttribute('href', '/orders/7')
    const breadcrumb = screen.getByRole('navigation', { name: 'Đường dẫn' })
    expect(within(breadcrumb).getByRole('link', { name: 'Nhớt' })).toHaveAttribute(
      'href',
      '/reports/products?period=TODAY&category=2',
    )
  })
})
