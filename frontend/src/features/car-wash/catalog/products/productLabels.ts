import type { ProductStatus } from './productsApi'

const statusLabels: Readonly<Record<ProductStatus, string>> = {
  ON_SALE: 'Đang bán',
  DISCONTINUED: 'Ngừng bán',
}

/** Thứ tự hiện ở bộ lọc và ô chọn trạng thái. */
export const productStatuses: readonly ProductStatus[] = ['ON_SALE', 'DISCONTINUED']

export function productStatusLabel(status: ProductStatus): string {
  return statusLabels[status]
}
