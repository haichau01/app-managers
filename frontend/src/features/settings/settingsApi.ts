import { httpClient } from '../../shared/api/httpClient'

/** Thông tin tiệm, đúng `ShopSettingsView` của `/api/settings/shop`. */
export interface ShopSettings {
  readonly name: string
  readonly address: string | null
  readonly phone: string | null
}

// Khoá dữ liệu của TanStack Query: sửa xong thì làm mới đúng khoá này
export const settingsQueryKeys = {
  shop: ['settings', 'shop'],
} as const

/** API cài đặt tiệm (F37, M20). Chỉ chủ tiệm; riêng tên tiệm mở cho M01. */
export const settingsApi = {
  async getShopName(signal?: AbortSignal): Promise<string | null> {
    const response = await httpClient.get<{ name: string | null }>(
      '/api/settings/shop-name',
      signal,
    )
    return response.name
  },

  getShop(signal?: AbortSignal): Promise<ShopSettings> {
    return httpClient.get<ShopSettings>('/api/settings/shop', signal)
  },

  async updateShop(shop: ShopSettings): Promise<void> {
    await httpClient.put<undefined>('/api/settings/shop', shop)
  },
}
