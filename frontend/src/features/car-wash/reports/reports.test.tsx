import { fireEvent, screen, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, jsonResponse } from '../../../test/fakeApi'
import { renderApp } from '../../../test/renderApp'
import { showOnDesktop } from '../../../test/showOnDesktop'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import type { CategoryReport, ExpenseReport, ProductInvoicePage, ProductReport } from './reportsApi'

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
  vi.restoreAllMocks()
})

// M15 (F30, F47; NT15)
describe('báo cáo theo danh mục', () => {
  it('thẻ tổng ở đầu, dòng có tỷ trọng, danh mục bấm sang hàng hoá cùng kỳ', async () => {
    showOnDesktop()
    fakeApi({ [categoriesPath]: () => jsonResponse(200, categoryReport) })
    renderApp('OWNER', '/reports')

    const count = await screen.findByText('Danh mục có bán')
    expect(count.nextElementSibling).toHaveTextContent('2')
    expect(screen.getByText(/^Doanh thu thuần/).nextElementSibling).toHaveTextContent('1.500.000đ')
    // Hàng 1 là tiêu đề cột
    expect(screen.getAllByRole('row')[1]).toHaveTextContent('1.414.286đ')
    expect(screen.getAllByRole('row')[1]).toHaveTextContent('94%')
    expect(screen.getByRole('link', { name: 'Nhớt' })).toHaveAttribute(
      'href',
      '/reports/products?period=TODAY&category=2',
    )
    expect(screen.queryByRole('columnheader', { name: /Giá vốn/ })).not.toBeInTheDocument()
  })

  it('điện thoại: mỗi danh mục một dòng có SL, tỷ trọng; sắp xếp bằng ô chọn', async () => {
    fakeApi({ [categoriesPath]: () => jsonResponse(200, categoryReport) })
    renderApp('OWNER', '/reports')

    const list = await screen.findByRole('region', { name: 'Theo danh mục' })
    expect(within(list).getAllByRole('listitem')[0]).toHaveTextContent(
      /Nhớt.*1\.414\.286đ.*SL 5,5.*94%/,
    )

    fireEvent.change(within(list).getByLabelText('Sắp xếp'), { target: { value: '1' } })

    expect(within(list).getAllByRole('listitem')[0]).toHaveTextContent('Rửa xe')
  })

  it('mở danh mục cha thì thấy con và dòng Trực tiếp', async () => {
    showOnDesktop()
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
    showOnDesktop()
    fakeApi({ [categoriesPath]: () => jsonResponse(200, categoryReport) })
    renderApp('OWNER', '/reports')
    await screen.findByText('Danh mục có bán')

    fireEvent.click(screen.getByRole('checkbox', { name: 'Hiện lợi nhuận' }))

    expect(screen.getByRole('columnheader', { name: /Lợi nhuận gộp/ })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Nhớt' })).toHaveAttribute(
      'href',
      '/reports/products?period=TODAY&profit=1&category=2',
    )
  })

  it('bấm tiêu đề cột để sắp xếp', async () => {
    showOnDesktop()
    fakeApi({ [categoriesPath]: () => jsonResponse(200, categoryReport) })
    renderApp('OWNER', '/reports')
    await screen.findByText('Danh mục có bán')

    fireEvent.click(screen.getByRole('button', { name: /DT thuần/ }))

    expect(screen.getAllByRole('row')[1]).toHaveTextContent('Rửa xe')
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
    showOnDesktop()
    fakeApi({
      [catalogCategoriesPath]: () => jsonResponse(200, []),
      [`GET /api/car-wash/reports/products?${range}&categoryId=2`]: () =>
        jsonResponse(200, productReport),
    })
    renderApp('OWNER', '/reports/products?period=TODAY&profit=1&category=2')

    // Cả thẻ tổng và dòng hàng đều ghi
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
    // Điện thoại: nút quay lại về cấp trên, dòng nhỏ dưới tiêu đề ghi đường dẫn (1.40)
    expect(screen.getByRole('link', { name: 'Nhớt' })).toHaveAttribute(
      'href',
      '/reports/products?period=TODAY&category=2',
    )
    expect(screen.getByText('Báo cáo › Nhớt ·')).toBeInTheDocument()
  })
})

// M27 (F53)
describe('khoản chi', () => {
  const expenseReport: ExpenseReport = {
    from: today,
    to: today,
    totalAmount: 1_550_000,
    rows: [
      {
        source: 'EXPENSE_TYPE',
        groupId: 1,
        name: 'Tiền điện',
        amount: 1_200_000,
        entries: [
          {
            fundEntryId: 9,
            code: 'PC000009',
            occurredAt: '2026-12-01T08:10:00Z',
            description: 'Kỳ tháng 11',
            fundName: 'Tiền mặt',
            createdByName: 'Chủ tiệm',
            amount: 1_200_000,
          },
        ],
      },
      {
        source: 'STOCK_PURCHASE',
        groupId: 1,
        name: 'Nhập hàng: Nước hoa',
        amount: 350_000,
        entries: [],
      },
    ],
  }

  it('hiện tổng chi, bấm loại chi thì mở các phiếu của loại đó', async () => {
    fakeApi({
      [`GET /api/car-wash/reports/expenses?${range}`]: () => jsonResponse(200, expenseReport),
    })
    renderApp('OWNER', '/reports/expenses')

    expect(await screen.findByText('1.550.000đ')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /Nhập hàng: Nước hoa/ })).toHaveTextContent(
      '350.000đ',
    )
    expect(screen.queryByRole('link', { name: /PC000009/ })).not.toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: /Tiền điện/ }))

    expect(screen.getByRole('link', { name: /PC000009/ })).toHaveAttribute(
      'href',
      '/cashbook/entries/9',
    )
  })

  it('mở phiếu từ báo cáo thì quay lại đúng báo cáo, đúng kỳ', async () => {
    const period = 'period=CUSTOM&from=2026-12-01&to=2026-12-02'
    fakeApi({
      'GET /api/car-wash/reports/expenses?from=2026-12-01&to=2026-12-02': () =>
        jsonResponse(200, expenseReport),
      'GET /api/car-wash/fund-entries/9': () => jsonResponse(500, {}),
    })
    renderApp('OWNER', `/reports/expenses?${period}`)

    fireEvent.click(await screen.findByRole('button', { name: /Tiền điện/ }))
    fireEvent.click(screen.getByRole('link', { name: /PC000009/ }))

    expect(await screen.findByRole('link', { name: 'Khoản chi' })).toHaveAttribute(
      'href',
      `/reports/expenses?${period}`,
    )
  })
})
