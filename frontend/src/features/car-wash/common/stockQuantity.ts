import { formatDecimal } from '../../../shared/format/money'

/** Tồn từ 0 trở xuống là hết hàng (M03 chữ đỏ, lọc "Hết hoặc âm" ở M23). Tồn là số lẻ dạng chuỗi của máy chủ (K5). */
export function isOutOfStock(stockQuantity: string): boolean {
  return stockQuantity.startsWith('-') || !/[1-9]/.test(stockQuantity)
}

/** "24,5 lít"; tồn âm có dấu trừ như tiền âm (8.5). */
export function formatStockQuantity(stockQuantity: string, unit: string | null): string {
  const quantity = stockQuantity.startsWith('-')
    ? `−${formatDecimal(stockQuantity.slice(1))}`
    : formatDecimal(stockQuantity)
  return unit ? `${quantity} ${unit}` : quantity
}
