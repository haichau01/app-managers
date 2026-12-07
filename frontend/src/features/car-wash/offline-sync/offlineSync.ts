import { errorMessageOf } from '../../../shared/api/errorMessages'
import { isResultUncertain } from '../../../shared/api/sendUntilKnown'
import { ApiError } from '../../../shared/api/ApiError'
import { salesApi } from '../sales/salesApi'
import { bySaleTime, type OfflineOrder } from './offlineOrder'
import { offlineOrderStore } from './offlineOrderStore'
import { offlineSyncApi } from './offlineSyncApi'
import { refreshSyncClock } from './syncClock'

/** Kết quả gửi một đơn: máy chủ đã nhận; chưa tới được máy chủ; máy chủ trả lỗi rõ ràng (giữ đơn, ghi lỗi). */
export type SendOutcome = 'SENT' | 'UNREACHABLE' | 'FAILED'

let running: Promise<number> | null = null

/**
 * Gửi các đơn chờ của người đang đăng nhập theo thứ tự bán (mục 4.10). Mỗi lần chạy đo lại giờ máy chủ, để đơn bán sau đó
 * lưu giờ kết nối mới nhất (quy tắc 3). Chưa tới được máy chủ thì dừng, lần sau gửi tiếp. Hai lần gọi cùng lúc dùng chung
 * một lượt chạy, không gửi một đơn hai lần song song. Trả về số đơn đã đổi (máy chủ nhận hoặc lần đầu báo lỗi).
 */
export function syncOfflineOrders(userId: number): Promise<number> {
  running ??= sendOwnOrders(userId).finally(() => {
    running = null
  })
  return running
}

/** Chủ tiệm gửi hộ đơn của người khác trên máy này; máy chủ đưa vào Chờ xử lý (quy tắc 10). */
export function sendOnBehalf(order: OfflineOrder): Promise<SendOutcome> {
  return sendOne(order)
}

async function sendOwnOrders(userId: number): Promise<number> {
  try {
    await refreshSyncClock()
  } catch (error) {
    if (isResultUncertain(error) || isUnauthenticated(error)) {
      return 0
    }
    throw error
  }

  const orders = (await offlineOrderStore.list())
    .filter((order) => order.sellerId === userId)
    .sort(bySaleTime)
  let changed = 0
  for (const order of orders) {
    const outcome = await sendOne(order)
    if (outcome === 'UNREACHABLE') {
      break
    }
    // Đơn đã lỗi từ lần trước mà vẫn lỗi thì không tính là đổi, để lần tự gửi mỗi phút không tải lại màn vô ích
    if (outcome === 'SENT' || order.lastError === null) {
      changed += 1
    }
  }
  return changed
}

async function sendOne(order: OfflineOrder): Promise<SendOutcome> {
  try {
    await send(order)
  } catch (error) {
    // Phiên hết: app về M01, đơn vẫn giữ để đúng người bán đăng nhập lại rồi gửi (M25)
    if (isResultUncertain(error) || isUnauthenticated(error)) {
      return 'UNREACHABLE'
    }
    await offlineOrderStore.save({ ...order, lastError: errorMessageOf(error) })
    return 'FAILED'
  }
  await offlineOrderStore.remove(order.paymentAttemptId)
  return 'SENT'
}

async function send(order: OfflineOrder): Promise<void> {
  if (order.kind === 'UNCONFIRMED_DEBT') {
    // Gửi lại đúng thanh toán cũ: đã ghi thì máy chủ trả hoá đơn cũ, chưa thì ghi lần này (4.3 bước 2, NT24)
    await salesApi.checkout(order.checkout)
    return
  }
  if (order.temporaryCode === null || order.lastConnectedAt === null) {
    throw new Error('Đơn ngoại tuyến thiếu mã tạm hoặc giờ kết nối.')
  }
  await offlineSyncApi.offlineCheckout({
    checkout: order.checkout,
    sellerId: order.sellerId,
    temporaryCode: order.temporaryCode,
    soldAt: order.soldAt,
    lastConnectedAt: order.lastConnectedAt,
  })
}

function isUnauthenticated(error: unknown): boolean {
  return error instanceof ApiError && error.isUnauthenticated
}
