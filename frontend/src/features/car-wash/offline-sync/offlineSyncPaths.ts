import { ordersPath } from '../sales/salesPaths'

/** M25: mở từ dải ngoại tuyến hoặc M08. */
export const syncPath = `${ordersPath}/sync`

/** M07 của đơn ngoại tuyến: "Đã lưu trên máy, chờ đồng bộ" kèm mã tạm. */
/** Tham số mở thẳng tab Chờ xử lý (từ M02). */
export const pendingTab = 'PENDING'
export const pendingOrdersPath = `${syncPath}?tab=${pendingTab}`

export function offlineSavedPath(paymentAttemptId: string): string {
  return `${ordersPath}/offline/${paymentAttemptId}`
}
