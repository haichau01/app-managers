import { httpClient } from '../../../shared/api/httpClient'
import { setPageParams, type PageRequest } from '../../../shared/usePagedList'

/**
 * Số đã bán của một dòng báo cáo. Số lượng là số lẻ dạng chuỗi (K5). `hasMissingCost`: hàng theo dõi kho bán khi giá vốn
 * bằng 0, ghi "Chưa có giá vốn" (6.6 quy tắc 3).
 */
export interface SoldFigures {
  readonly quantity: string
  readonly netRevenue: number
  readonly costAmount: number
  readonly grossProfit: number
  readonly hasMissingCost: boolean
}

/** Một dòng M15. Thư mục cha có con thì có `children`, kèm dòng `isDirect` ("Trực tiếp"). */
export interface CategoryReportRow extends SoldFigures {
  readonly categoryId: number
  readonly name: string
  readonly isDirect: boolean
  readonly children: readonly CategoryReportRow[]
}

/** M15. Dòng tổng chỉ cộng thư mục cha (NT15). */
export interface CategoryReport extends SoldFigures {
  readonly from: string
  readonly to: string
  readonly categoryCount: number
  readonly rows: readonly CategoryReportRow[]
}

export interface ProductReportRow extends SoldFigures {
  readonly productId: number
  readonly productCode: string
  readonly productName: string
  readonly unit: string | null
}

/** M16. `isFiltered` khi đang tìm: dòng tổng ghi "Tổng theo bộ lọc". */
export interface ProductReport extends SoldFigures {
  readonly from: string
  readonly to: string
  readonly categoryId: number | null
  readonly categoryName: string | null
  readonly isFiltered: boolean
  readonly productCount: number
  readonly rows: readonly ProductReportRow[]
}

/** Phần của hàng hoá đang xem trong một hoá đơn (M17). */
export interface ProductInvoiceRow {
  readonly orderId: number
  readonly invoiceCode: string
  readonly completedAt: string
  readonly quantity: string
  readonly listAmount: number
  readonly netRevenue: number
  readonly difference: number
  readonly costAmount: number
  readonly grossProfit: number
  readonly hasMissingCost: boolean
}

/** Tổng của mọi trang (8.4). */
export interface ProductInvoiceTotals extends Omit<
  ProductInvoiceRow,
  'orderId' | 'invoiceCode' | 'completedAt'
> {
  readonly invoiceCount: number
}

export interface ProductInvoicePage {
  readonly from: string
  readonly to: string
  readonly productId: number
  readonly productCode: string
  readonly productName: string
  readonly categoryId: number | null
  readonly categoryName: string | null
  readonly totals: ProductInvoiceTotals
  readonly items: readonly ProductInvoiceRow[]
  readonly page: number
  readonly pageSize: number
}

export type ProductInvoiceSort =
  | 'COMPLETED_AT'
  | 'QUANTITY'
  | 'LIST_AMOUNT'
  | 'NET_REVENUE'
  | 'DIFFERENCE'
  | 'COST_AMOUNT'
  | 'GROSS_PROFIT'

export type SortDirection = 'ASC' | 'DESC'

export interface DateRange {
  readonly from: string
  readonly to: string
}

export interface ProductInvoiceFilter extends DateRange {
  readonly productId: number
  readonly categoryId: number | null
  readonly sort: ProductInvoiceSort
  readonly direction: SortDirection
}

export const reportsQueryKey = ['car-wash', 'reports'] as const

const reportsApiPath = '/api/car-wash/reports'

function rangeQuery(range: DateRange): URLSearchParams {
  return new URLSearchParams({ from: range.from, to: range.to })
}

/** API báo cáo doanh thu 3 cấp (F30–F32, F47): chỉ chủ tiệm (bảng 2.2). */
export const reportsApi = {
  categories(range: DateRange, signal?: AbortSignal): Promise<CategoryReport> {
    return httpClient.get(`${reportsApiPath}/categories?${rangeQuery(range).toString()}`, signal)
  },

  products(
    range: DateRange,
    categoryId: number | null,
    search: string,
    signal?: AbortSignal,
  ): Promise<ProductReport> {
    const query = rangeQuery(range)
    if (categoryId !== null) {
      query.set('categoryId', String(categoryId))
    }
    if (search.trim() !== '') {
      query.set('search', search.trim())
    }
    return httpClient.get(`${reportsApiPath}/products?${query.toString()}`, signal)
  },

  productInvoices(
    filter: ProductInvoiceFilter,
    request: PageRequest,
    signal?: AbortSignal,
  ): Promise<ProductInvoicePage> {
    const query = rangeQuery(filter)
    if (filter.categoryId !== null) {
      query.set('categoryId', String(filter.categoryId))
    }
    // Chỉ gửi khác mặc định (mới nhất trước)
    if (filter.sort !== 'COMPLETED_AT' || filter.direction !== 'DESC') {
      query.set('sort', filter.sort)
      query.set('direction', filter.direction)
    }
    setPageParams(query, request)
    return httpClient.get(
      `${reportsApiPath}/products/${String(filter.productId)}/invoices?${query.toString()}`,
      signal,
    )
  },
}
