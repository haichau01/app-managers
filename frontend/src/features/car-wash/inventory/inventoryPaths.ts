/** Đường dẫn các màn kho; app khai cùng giá trị ở pages.ts cho menu. */
export const inventoryPath = '/inventory'

/** Lịch sử nhập xuất của một hàng (F44). */
export function stockMovementsPath(productId: number): string {
  return `${inventoryPath}/products/${String(productId)}`
}
