import type { CheckoutRequest } from '../sales/salesApi'

/**
 * Loại đơn chờ trên máy (mục 4.10): đơn đã thu khi không tới được máy chủ, gửi lên `offline-checkout`; hoặc đơn có ghi nợ
 * đã gửi mà chưa rõ kết quả, gửi lại đúng thanh toán cũ (4.3) và hiện "Chờ xác nhận" ở M25.
 */
export type OfflineOrderKind = 'OFFLINE_SALE' | 'UNCONFIRMED_DEBT'

/** Một đơn chờ đồng bộ trên máy. Gửi lại luôn dùng đúng mã lần thanh toán, nên máy chủ chỉ ghi một lần (4.3). */
export interface OfflineOrder {
  readonly kind: OfflineOrderKind
  readonly paymentAttemptId: string
  readonly sellerId: number
  readonly sellerName: string
  /** Mã tạm `T-<mã thiết bị>-0001` (quy tắc 2); trống với đơn ghi nợ chờ xác nhận. */
  readonly temporaryCode: string | null
  /** Giờ bán: giờ máy đã chỉnh theo độ lệch đo ở lần kết nối trước lúc bán (quy tắc 3). */
  readonly soldAt: string
  /** Giờ máy chủ của lần kết nối đó; không đổi khi có kết nối lại. */
  readonly lastConnectedAt: string | null
  readonly checkout: CheckoutRequest
  readonly paymentMethodNames: readonly string[]
  /** Máy chủ đã trả lỗi rõ ràng ở lần gửi trước; trống khi chưa gửi hoặc chưa tới được máy chủ. */
  readonly lastError: string | null
}

// Quy tắc 7: đơn chờ quá 24 giờ hiện chữ đỏ
const overdueAfterMs = 24 * 60 * 60 * 1000

export function isOverdue(time: string, now: Date): boolean {
  return now.getTime() - new Date(time).getTime() > overdueAfterMs
}

/** Thứ tự gửi: theo giờ bán (mục 4.10, sơ đồ). */
export function bySaleTime(first: OfflineOrder, second: OfflineOrder): number {
  return first.soldAt.localeCompare(second.soldAt)
}

/** Người này gửi được: đơn của chính mình. Đơn của người khác chỉ chủ tiệm gửi hộ (quy tắc 10). */
export function visibleOfflineOrders(
  orders: readonly OfflineOrder[],
  userId: number,
  isOwner: boolean,
): OfflineOrder[] {
  return orders.filter((order) => isOwner || order.sellerId === userId).sort(bySaleTime)
}

/** Biển số và tên khách như M07, M08; trống là "Khách lẻ". */
export function customerLabelOf(order: OfflineOrder): string {
  const { licensePlate, customerName } = order.checkout.order
  const label = [licensePlate, customerName].filter(Boolean).join(' · ')
  return label === '' ? 'Khách lẻ' : label
}
