import { draftOrdersStore, openAppDatabase } from '../../../../storage/appDatabase'
import type { DraftOrder } from '../domain/draftOrder'

/** Phiên bản nội dung của đơn đang nhập lưu trên máy; đổi cấu trúc thì tăng số và đọc được bản cũ. */
const draftSchemaVersion = 1

/**
 * Đơn đang nhập trên máy này (F38): lưu sau mỗi thay đổi, mở lại app vẫn còn, kể cả khi mất mạng. Mỗi người dùng một đơn,
 * chỉ hiện lại với đúng người đó (mục 3.3).
 */
export const draftOrderStore = {
  async load(userId: number): Promise<DraftOrder | null> {
    const database = await openAppDatabase()
    const record = await database.get(draftOrdersStore, userId)
    if (record?.schemaVersion !== draftSchemaVersion) {
      return null
    }
    return record.content as DraftOrder
  },

  async save(draft: DraftOrder): Promise<void> {
    const database = await openAppDatabase()
    await database.put(draftOrdersStore, {
      userId: draft.userId,
      schemaVersion: draftSchemaVersion,
      content: draft,
    })
  },

  async clear(userId: number): Promise<void> {
    const database = await openAppDatabase()
    await database.delete(draftOrdersStore, userId)
  },

  /** Đăng xuất: xoá đơn đang nhập của mọi người trên máy, vì máy có thể dùng chung (N28, 11.3). */
  async clearAll(): Promise<void> {
    const database = await openAppDatabase()
    await database.clear(draftOrdersStore)
  },
}
