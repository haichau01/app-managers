import { isResultUncertain } from '../../../../shared/api/sendUntilKnown'
import { deviceCopies } from '../../../../storage/deviceCopies'

const copySchemaVersion = 1

export const salesCatalogCopy = 'sales-catalog'
export const paymentOptionsCopy = 'payment-options'

/**
 * Đọc từ máy chủ và giữ bản sao trên máy; không tới được máy chủ thì dùng bản đã giữ, để bán được khi mất mạng bằng danh
 * mục và giá đã tải (mục 4.10). Máy chủ trả lỗi rõ ràng (403, 400) thì báo lỗi như thường.
 */
export async function fetchWithDeviceCopy<T>(name: string, fetch: () => Promise<T>): Promise<T> {
  let fresh: T
  try {
    fresh = await fetch()
  } catch (error) {
    if (!isResultUncertain(error)) {
      throw error
    }
    const copy = await deviceCopies.load<T>(name, copySchemaVersion)
    if (copy === null) {
      throw error
    }
    return copy
  }
  try {
    await deviceCopies.save(name, copySchemaVersion, fresh)
  } catch (error) {
    // Máy đầy bộ nhớ: đang có mạng thì vẫn bán được, chỉ thiếu bản sao để bán khi mất mạng
    console.error('Không giữ được bản sao trên máy', error)
  }
  return fresh
}

/** Chủ động đăng xuất thì xoá dữ liệu bán hàng trên máy (mục 3.3, 16.2); phiên hết hạn thì giữ. */
export async function clearSalesDeviceCopies(): Promise<void> {
  await deviceCopies.remove(salesCatalogCopy)
  await deviceCopies.remove(paymentOptionsCopy)
}
