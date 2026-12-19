import { deviceCopies } from '../../../storage/deviceCopies'
import { offlineSyncApi } from './offlineSyncApi'

const clockName = 'sync-clock'
const sequenceName = 'offline-sequence'
const copySchemaVersion = 1
const temporaryCodeDigits = 4

/** Lần kết nối gần nhất với máy chủ (mục 4.10, quy tắc 2, 3). */
export interface SyncClock {
  readonly deviceCode: string
  /** Giờ máy chủ lúc trả lời. */
  readonly serverTime: string
  /** Giờ máy chủ trừ giờ điện thoại, mili giây. */
  readonly offsetMs: number
}

/** Giờ bán và giờ kết nối lưu kèm đơn ngoại tuyến. */
export interface SaleStamp {
  readonly deviceCode: string
  readonly soldAt: string
  readonly lastConnectedAt: string
}

/** Hỏi giờ máy chủ và đo độ lệch; lấy giữa lúc gửi và lúc nhận để bớt sai số đường truyền. */
export async function refreshSyncClock(): Promise<SyncClock> {
  const sentAt = Date.now()
  const info = await offlineSyncApi.syncInfo()
  const receivedAt = Date.now()
  const clock: SyncClock = {
    deviceCode: info.deviceCode,
    serverTime: info.serverTime,
    offsetMs: new Date(info.serverTime).getTime() - (sentAt + receivedAt) / 2,
  }
  await deviceCopies.save(clockName, copySchemaVersion, clock)
  return clock
}

/**
 * Giờ bán = giờ điện thoại lúc bán đã chỉnh theo độ lệch đo ở lần kết nối trước lúc bán (quy tắc 3). Trống khi máy chưa
 * kết nối máy chủ lần nào: chưa có mã thiết bị nên chưa lưu được đơn ngoại tuyến.
 */
export async function stampSale(soldOnPhoneAt: number): Promise<SaleStamp | null> {
  const clock = await deviceCopies.load<SyncClock>(clockName, copySchemaVersion)
  if (clock === null) {
    return null
  }
  // Sai số đo vài mili giây không được đẩy giờ bán sớm hơn giờ kết nối, kẻo máy chủ coi là vướng (quy tắc 5)
  const soldAt = Math.max(soldOnPhoneAt + clock.offsetMs, new Date(clock.serverTime).getTime())
  return {
    deviceCode: clock.deviceCode,
    soldAt: new Date(soldAt).toISOString(),
    // Cùng độ chính xác mili giây với giờ bán, kẻo giờ bán sớm hơn vài phần nghìn mili giây mà bị coi là vướng
    lastConnectedAt: new Date(clock.serverTime).toISOString(),
  }
}

/** Mã tạm tiếp theo của máy này, dạng `T-A3-0001` (quy tắc 2). */
export async function nextTemporaryCode(deviceCode: string): Promise<string> {
  const last = (await deviceCopies.load<number>(sequenceName, copySchemaVersion)) ?? 0
  const next = last + 1
  await deviceCopies.save(sequenceName, copySchemaVersion, next)
  return `T-${deviceCode}-${String(next).padStart(temporaryCodeDigits, '0')}`
}
