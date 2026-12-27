import { QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createQueryClient } from '../../../shared/api/queryClient'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import { fakeApi, jsonResponse } from '../../../test/fakeApi'
import { renderApp } from '../../../test/renderApp'
import type { CategoryReport } from '../reports/reportsApi'
import { ExportSheet } from './ExportSheet'
import type { ExportDocument } from './exportsApi'

const today = vietnamDateOf(new Date())
const range = `from=${today}&to=${today}`

const emptyCategoryReport: CategoryReport = {
  from: today,
  to: today,
  categoryCount: 0,
  quantity: '0',
  netRevenue: 0,
  costAmount: 0,
  grossProfit: 0,
  hasMissingCost: false,
  rows: [],
}

// Ví dụ mục 10.3: đơn mẫu 6.2
const categoryDocument: ExportDocument = {
  fileName: 'DoanhThuDanhMuc_2026-12-01_2026-12-01',
  shopName: 'Rửa xe Minh',
  title: 'Doanh thu theo danh mục',
  headerLines: [
    'Từ ngày 01/12/2026 đến ngày 01/12/2026',
    'Lập lúc 02/12/2026 21:14, người lập: Nguyễn Thị Lan',
  ],
  isLandscape: false,
  sections: [
    {
      name: 'Doanh thu theo danh mục',
      tables: [
        {
          columns: [
            { header: 'Danh mục', type: 'TEXT' },
            { header: 'SL bán', type: 'NUMBER' },
            { header: 'Doanh thu thuần', type: 'MONEY' },
          ],
          totalRow: ['Số danh mục: 2', '6.5', 1_500_000],
          rows: [
            ['Nhớt', '5.5', 1_414_286],
            ['Rửa xe', '1', 85_714],
          ],
          notes: ['Đã phân bổ giảm giá cả đơn. Không gồm hoá đơn đã huỷ.'],
        },
      ],
    },
  ],
}

const print = vi.fn()

beforeEach(() => {
  print.mockClear()
  vi.stubGlobal('print', print)
})

afterEach(() => {
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
  document.title = ''
})

// M19 (F33)
describe('xuất báo cáo', () => {
  it('Tải Excel gửi đúng bộ lọc của màn trước và lưu file', async () => {
    const createObjectURL = vi.fn(() => 'blob:bao-cao')
    vi.stubGlobal('URL', Object.assign(URL, { createObjectURL, revokeObjectURL: vi.fn() }))
    vi.stubGlobal('matchMedia', () => ({
      matches: false,
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
    }))
    // jsdom không tải file thật được
    const clickLink = vi
      .spyOn(HTMLAnchorElement.prototype, 'click')
      .mockImplementation(() => undefined)
    const fetchMock = fakeApi({
      [`GET /api/car-wash/reports/categories?${range}`]: () =>
        jsonResponse(200, emptyCategoryReport),
      [`GET /api/car-wash/exports/report-categories?${range}&profit=true&format=XLSX`]: () =>
        new Response('xlsx', {
          headers: {
            'Content-Disposition':
              'attachment; filename=DoanhThuDanhMuc_2026-12-01_2026-12-01.xlsx',
          },
        }),
    })
    renderApp('OWNER', '/reports?profit=1')

    fireEvent.click(await screen.findByRole('button', { name: 'Xuất' }))
    expect(screen.getByText('Có giá vốn và lợi nhuận gộp')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Tải Excel' }))

    await waitFor(() => {
      expect(clickLink).toHaveBeenCalled()
    })
    expect(fetchMock).toHaveBeenCalledWith(
      `/api/car-wash/exports/report-categories?${range}&profit=true&format=XLSX`,
      expect.anything(),
    )
  })

  it('báo cáo quỹ chọn phần cần xuất; bỏ hết thì báo và không xuất được', () => {
    const router = createMemoryRouter([
      {
        path: '/',
        element: (
          <ExportSheet
            title="Báo cáo quỹ"
            target={{ report: 'funds', params: { from: today, to: today } }}
            filterLines={['Hôm nay']}
            onClose={() => undefined}
          />
        ),
      },
    ])
    render(
      <QueryClientProvider client={createQueryClient()}>
        <RouterProvider router={router} />
      </QueryClientProvider>,
    )

    fireEvent.click(screen.getByRole('checkbox', { name: 'Tiền mặt' }))
    expect(screen.getByRole('link', { name: 'In hoặc lưu PDF' })).toHaveAttribute(
      'href',
      `/reports/print?${range}&parts=BANK_ACCOUNTS%2CTOTAL&report=funds`,
    )

    fireEvent.click(screen.getByRole('checkbox', { name: 'Tài khoản' }))
    fireEvent.click(screen.getByRole('checkbox', { name: 'Tổng hợp' }))

    expect(screen.getByText('Chọn ít nhất một phần')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Tải Excel' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'In hoặc lưu PDF' })).toBeDisabled()
  })
})

// Bản in (mục 10.1, thiết kế 1.26)
describe('bản in', () => {
  it('hiện báo cáo như file Excel, mở hộp thoại in, tên tab là tên file', async () => {
    fakeApi({
      [`GET /api/car-wash/exports/report-categories?${range}&format=JSON`]: () =>
        jsonResponse(200, categoryDocument),
    })
    renderApp('OWNER', `/reports/print?${range}&report=report-categories`)

    expect(
      await screen.findByRole('heading', { name: 'Doanh thu theo danh mục' }),
    ).toBeInTheDocument()
    const totalRow = screen.getByText('Số danh mục: 2').closest('tr')
    expect(totalRow).toHaveTextContent('6,5')
    expect(totalRow).toHaveTextContent('1.500.000')
    expect(
      screen.getByText('Lập lúc 02/12/2026 21:14, người lập: Nguyễn Thị Lan'),
    ).toBeInTheDocument()
    expect(print).toHaveBeenCalledTimes(1)
    expect(document.title).toBe('DoanhThuDanhMuc_2026-12-01_2026-12-01')
  })

  it('báo cáo lạ trên địa chỉ trang thì không gọi máy chủ', () => {
    const fetchMock = fakeApi({})
    renderApp('OWNER', '/reports/print?report=..%2Fusers')

    expect(screen.getByText('Không tìm thấy báo cáo cần in')).toBeInTheDocument()
    expect(fetchMock).not.toHaveBeenCalled()
  })
})
