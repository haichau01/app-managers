import { deviceCopiesStore, openAppDatabase } from './appDatabase'

/**
 * Bản sao dữ liệu máy chủ giữ trên máy để mở app và bán khi mất mạng (mục 4.10). Mỗi bản có tên và số phiên bản nội
 * dung: bản app sau đổi cấu trúc thì tăng số, bản cũ đọc ra trống như chưa có. Không lưu giá vốn, báo cáo, số dư quỹ.
 */
export const deviceCopies = {
  async load<T>(name: string, schemaVersion: number): Promise<T | null> {
    const database = await openAppDatabase()
    const record = await database.get(deviceCopiesStore, name)
    if (record?.schemaVersion !== schemaVersion) {
      return null
    }
    return record.content as T
  },

  async save(name: string, schemaVersion: number, content: unknown): Promise<void> {
    const database = await openAppDatabase()
    await database.put(deviceCopiesStore, { name, schemaVersion, content })
  },

  async remove(name: string): Promise<void> {
    const database = await openAppDatabase()
    await database.delete(deviceCopiesStore, name)
  },
}
