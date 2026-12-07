import { httpClient } from '../../../shared/api/httpClient'
import type { CheckoutRequest, PaymentRequest } from '../sales/salesApi'

/** Mã thiết bị của phiên và giờ máy chủ lúc trả lời (mục 4.10, quy tắc 2, 3). */
export interface SyncInfo {
  readonly deviceCode: string
  readonly serverTime: string
}

/** Đơn bán khi mất mạng gửi lên máy chủ (`OfflineCheckoutBody`). */
export interface OfflineCheckoutRequest {
  readonly checkout: CheckoutRequest
  readonly sellerId: number
  readonly temporaryCode: string
  readonly soldAt: string
  readonly lastConnectedAt: string
}

export type PendingOrderStatus = 'WAITING' | 'RECORDED' | 'DISCARDED'

export interface OfflineCheckoutResult {
  readonly outcome: 'INVOICE' | 'PENDING'
  readonly orderId: number | null
  readonly pendingOrderId: number | null
  readonly pendingStatus: PendingOrderStatus | null
  readonly blockReason: string | null
}

/** Đơn chờ xử lý ở M25, đúng `PendingOrderSummary`. `payload` là nguyên văn đơn điện thoại gửi. */
export interface PendingOrderSummary {
  readonly id: number
  readonly temporaryCode: string
  readonly status: PendingOrderStatus
  readonly blockReason: string
  readonly amountKept: number
  readonly serverAmountDue: number
  readonly sellerName: string
  readonly senderName: string
  readonly deviceCode: string
  readonly createdAt: string
  readonly orderId: number | null
  readonly note: string | null
  readonly payload: string
}

/** Chủ tiệm chọn lại hình thức, tài khoản hoặc giờ bán khi ghi đơn vướng; bỏ trống là theo đơn gốc (quy tắc 6). */
export interface RecordPendingRequest {
  readonly payments?: readonly PaymentRequest[]
  readonly soldAt?: string
}

export const pendingOrdersQueryKey = ['car-wash', 'pending-orders'] as const
export const pendingOrderCountQueryKey = [...pendingOrdersQueryKey, 'count'] as const

const pendingOrdersPath = '/api/car-wash/pending-orders'

function pendingOrderPath(pendingOrderId: number, action: string): string {
  return `${pendingOrdersPath}/${String(pendingOrderId)}${action}`
}

/** API bán khi mất mạng (F48, F49). Đơn chờ xử lý chỉ chủ tiệm. */
export const offlineSyncApi = {
  syncInfo(): Promise<SyncInfo> {
    return httpClient.get<SyncInfo>('/api/car-wash/sales/sync-info')
  },

  offlineCheckout(request: OfflineCheckoutRequest): Promise<OfflineCheckoutResult> {
    return httpClient.post<OfflineCheckoutResult>('/api/car-wash/orders/offline-checkout', request)
  },

  pendingOrders(signal?: AbortSignal): Promise<readonly PendingOrderSummary[]> {
    return httpClient.get<readonly PendingOrderSummary[]>(pendingOrdersPath, signal)
  },

  async pendingOrderCount(signal?: AbortSignal): Promise<number> {
    const response = await httpClient.get<{ count: number }>(`${pendingOrdersPath}/count`, signal)
    return response.count
  },

  async record(pendingOrderId: number, request: RecordPendingRequest): Promise<number> {
    const response = await httpClient.post<{ orderId: number }>(
      pendingOrderPath(pendingOrderId, '/record'),
      request,
    )
    return response.orderId
  },

  async discard(pendingOrderId: number, reason: string): Promise<void> {
    await httpClient.post<undefined>(pendingOrderPath(pendingOrderId, '/discard'), { reason })
  },
}
