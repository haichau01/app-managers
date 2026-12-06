/** Đường dẫn các màn kho; app khai cùng giá trị ở pages.ts cho menu. */
export const inventoryPath = '/inventory'

/** Lịch sử nhập xuất của một hàng (F44). */
export function stockMovementsPath(productId: number): string {
  return `${inventoryPath}/products/${String(productId)}`
}

/** M24. Bật theo dõi kho ở M11 mở thẳng phiếu tồn ban đầu của hàng đó. */
export function newStockDocumentPath(
  kind: 'PURCHASE' | 'STOCKTAKE' | 'OPENING',
  productId?: number,
): string {
  const query = new URLSearchParams({ kind })
  if (productId !== undefined) {
    query.set('productId', String(productId))
  }
  return `${inventoryPath}/documents/new?${query.toString()}`
}

export function stockDocumentPath(stockDocumentId: number): string {
  return `${inventoryPath}/documents/${String(stockDocumentId)}`
}
