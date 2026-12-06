import { httpClient } from '../../../shared/api/httpClient'
import type { OrderListItem } from '../sales/salesApi'

/** Số liệu M02 (F35), đúng `Overview` của máy chủ. */
export interface Overview {
  readonly from: string
  readonly to: string
  readonly netRevenue: number
  readonly invoiceCount: number
  /** Doanh thu thuần ÷ số hoá đơn, làm tròn; không có hoá đơn thì 0 (6.1 quy tắc 19). */
  readonly averageOrderValue: number
  readonly draftCount: number
  /** Tối đa 5 đơn chờ lâu nhất. */
  readonly oldestDrafts: readonly OrderListItem[]
}

export const overviewQueryKey = ['car-wash', 'overview'] as const

/** Tổng quan, cả hai vai trò; thu ngân chỉ hôm nay (bảng 2.2). */
export const overviewApi = {
  get(from: string, to: string, signal?: AbortSignal): Promise<Overview> {
    const query = new URLSearchParams({ from, to })
    return httpClient.get(`/api/car-wash/overview?${query.toString()}`, signal)
  },
}

const minutesPerHour = 60
const minutesPerDay = 24 * minutesPerHour

/** Thời gian chờ của đơn lưu tạm ở M02: "Chờ 25 phút", "Chờ 2 giờ", "Chờ 3 ngày". */
export function waitingTimeLabel(createdAt: string, now: Date): string {
  const minutes = Math.max(0, Math.floor((now.getTime() - new Date(createdAt).getTime()) / 60_000))
  if (minutes < minutesPerHour) {
    return `Chờ ${String(minutes)} phút`
  }
  if (minutes < minutesPerDay) {
    return `Chờ ${String(Math.floor(minutes / minutesPerHour))} giờ`
  }
  return `Chờ ${String(Math.floor(minutes / minutesPerDay))} ngày`
}
