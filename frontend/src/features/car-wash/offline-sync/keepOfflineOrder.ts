import type { CheckoutRequest } from '../sales/salesApi'
import type { OfflineOrder } from './offlineOrder'
import { offlineOrderStore } from './offlineOrderStore'
import { nextTemporaryCode, stampSale } from './syncClock'

/** Đơn vừa bấm Hoàn tất ở M06 mà không tới được máy chủ. */
export interface UnsentSale {
  readonly checkout: CheckoutRequest
  readonly sellerId: number
  readonly sellerName: string
  readonly paymentMethodNames: readonly string[]
  /** Giờ điện thoại lúc bấm Hoàn tất, chưa chỉnh lệch. */
  readonly soldOnPhoneAt: number
}

/**
 * Lưu đơn đã thu vào hàng chờ đồng bộ, giữ đúng mã lần thanh toán (mục 4.10, quy tắc 1). Trống khi máy chưa kết nối máy
 * chủ lần nào nên chưa có mã thiết bị và độ lệch giờ.
 */
export async function keepOfflineSale(sale: UnsentSale): Promise<OfflineOrder | null> {
  const stamp = await stampSale(sale.soldOnPhoneAt)
  if (stamp === null) {
    return null
  }
  const order: OfflineOrder = {
    kind: 'OFFLINE_SALE',
    paymentAttemptId: sale.checkout.paymentAttemptId,
    sellerId: sale.sellerId,
    sellerName: sale.sellerName,
    temporaryCode: await nextTemporaryCode(stamp.deviceCode),
    soldAt: stamp.soldAt,
    lastConnectedAt: stamp.lastConnectedAt,
    checkout: sale.checkout,
    paymentMethodNames: sale.paymentMethodNames,
    lastError: null,
  }
  await offlineOrderStore.save(order)
  return order
}

/** Đơn có ghi nợ chưa rõ kết quả: chờ xác nhận, có mạng thì gửi lại đúng thanh toán cũ (4.3, M06, NT24). */
export async function keepUnconfirmedDebt(sale: UnsentSale): Promise<OfflineOrder> {
  const order: OfflineOrder = {
    kind: 'UNCONFIRMED_DEBT',
    paymentAttemptId: sale.checkout.paymentAttemptId,
    sellerId: sale.sellerId,
    sellerName: sale.sellerName,
    temporaryCode: null,
    soldAt: new Date(sale.soldOnPhoneAt).toISOString(),
    lastConnectedAt: null,
    checkout: sale.checkout,
    paymentMethodNames: sale.paymentMethodNames,
    lastError: null,
  }
  await offlineOrderStore.save(order)
  return order
}
