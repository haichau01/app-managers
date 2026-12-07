import { offlineOrdersStore, openAppDatabase } from '../../../storage/appDatabase'
import type { OfflineOrder } from './offlineOrder'

/** Phiên bản nội dung của đơn chờ trên máy; đổi cấu trúc thì tăng số và đọc được bản cũ, không làm mất đơn. */
const offlineOrderSchemaVersion = 1

/**
 * Đơn chờ đồng bộ trên máy (mục 4.10). Chỉ xoá khi máy chủ đã nhận (thành hoá đơn hoặc vào Chờ xử lý); người dùng không
 * xoá được (M25). Đăng xuất không xoá vì đơn có tiền đã thu.
 */
export const offlineOrderStore = {
  async list(): Promise<OfflineOrder[]> {
    const database = await openAppDatabase()
    const records = await database.getAll(offlineOrdersStore)
    return records
      .filter((record) => record.schemaVersion === offlineOrderSchemaVersion)
      .map((record) => record.content as OfflineOrder)
  },

  async get(paymentAttemptId: string): Promise<OfflineOrder | null> {
    const database = await openAppDatabase()
    const record = await database.get(offlineOrdersStore, paymentAttemptId)
    if (record?.schemaVersion !== offlineOrderSchemaVersion) {
      return null
    }
    return record.content as OfflineOrder
  },

  async save(order: OfflineOrder): Promise<void> {
    const database = await openAppDatabase()
    await database.put(offlineOrdersStore, {
      paymentAttemptId: order.paymentAttemptId,
      schemaVersion: offlineOrderSchemaVersion,
      content: order,
    })
  },

  async remove(paymentAttemptId: string): Promise<void> {
    const database = await openAppDatabase()
    await database.delete(offlineOrdersStore, paymentAttemptId)
  },
}
