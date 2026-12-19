import { openDB, type DBSchema, type IDBPDatabase } from 'idb'

/**
 * Nơi duy nhất mở và nâng cấp IndexedDB của app (mục 8 thiết kế source base). Nâng cấp không xoá kho để tạo lại, để không
 * làm mất đơn trên máy khi cập nhật app (CLAUDE.md, Ngoại tuyến). Phần dùng kho tự kiểm tra nội dung đọc ra.
 */
const databaseName = 'app-managers'
const databaseVersion = 2

export const draftOrdersStore = 'draft-orders'
export const offlineOrdersStore = 'offline-orders'
export const deviceCopiesStore = 'device-copies'

interface AppDatabaseSchema extends DBSchema {
  /** Đơn đang nhập, mỗi người dùng một đơn trên máy này (mục 3.3). */
  [draftOrdersStore]: { key: number; value: StoredRecord }
  /** Đơn đã thu trên máy, chờ gửi lên máy chủ (mục 4.10); khoá là mã lần thanh toán. Đăng xuất không xoá. */
  [offlineOrdersStore]: { key: string; value: OfflineOrderRecord }
  /** Bản sao trên máy để mở app và bán khi mất mạng (mục 4.10): người đăng nhập, danh mục bán, đồng hồ đồng bộ. */
  [deviceCopiesStore]: { key: string; value: DeviceCopyRecord }
}

/** Bản ghi có số phiên bản nội dung, để bản app sau đọc được bản ghi của bản app trước. */
export interface StoredRecord {
  readonly userId: number
  readonly schemaVersion: number
  readonly content: unknown
}

export interface OfflineOrderRecord {
  readonly paymentAttemptId: string
  readonly schemaVersion: number
  readonly content: unknown
}

export interface DeviceCopyRecord {
  readonly name: string
  readonly schemaVersion: number
  readonly content: unknown
}

let databasePromise: Promise<IDBPDatabase<AppDatabaseSchema>> | null = null

export function openAppDatabase(): Promise<IDBPDatabase<AppDatabaseSchema>> {
  databasePromise ??= connect().catch((error: unknown) => {
    // Quên lần mở hỏng để lần dùng sau mở lại, không lỗi mãi tới khi tải lại trang
    databasePromise = null
    throw error
  })
  return databasePromise
}

function connect(): Promise<IDBPDatabase<AppDatabaseSchema>> {
  return openDB<AppDatabaseSchema>(databaseName, databaseVersion, {
    upgrade(database, oldVersion) {
      // Mỗi phiên bản chỉ thêm kho hay chỉ mục mới; không xoá kho cũ
      if (oldVersion < 1) {
        database.createObjectStore(draftOrdersStore, { keyPath: 'userId' })
      }
      if (oldVersion < 2) {
        database.createObjectStore(offlineOrdersStore, { keyPath: 'paymentAttemptId' })
        database.createObjectStore(deviceCopiesStore, { keyPath: 'name' })
      }
    },
    // Tab khác mở bản app mới hơn: tự đóng để bản đó nâng cấp được, lần dùng sau mở lại
    blocking() {
      void databasePromise?.then((database) => {
        database.close()
      })
      databasePromise = null
    },
    // Trình duyệt tự đóng kết nối, hay gặp trên iPhone khi app nằm nền
    terminated() {
      databasePromise = null
    },
  })
}

/** Đóng và quên kết nối; chỉ dùng trong test để mỗi test bắt đầu với cơ sở dữ liệu mới. */
export async function closeAppDatabaseForTests(): Promise<void> {
  const database = await databasePromise
  database?.close()
  databasePromise = null
}
