import { vietnamDateOf } from '../../../../shared/format/dateTime'
import type { OrderListItem, OrderListTab } from '../salesApi'

export interface OrderDayGroup {
  /** Ngày theo giờ Việt Nam, dạng "2026-12-01". */
  readonly date: string
  readonly items: readonly OrderListItem[]
}

/** Giờ hiện ở mỗi dòng và dùng để chia ngày, theo cách lấy thời gian của từng tab (M08). */
export function listTimeOf(item: OrderListItem, tab: OrderListTab): string {
  switch (tab) {
    case 'INVOICES':
      return item.completedAt ?? item.createdAt
    case 'DRAFTS':
      return item.createdAt
    case 'CANCELLED':
      return item.cancelledAt ?? item.createdAt
  }
}

/** Danh sách theo ngày (M08); giữ thứ tự máy chủ trả. */
export function groupByDay(items: readonly OrderListItem[], tab: OrderListTab): OrderDayGroup[] {
  const groups: { date: string; items: OrderListItem[] }[] = []
  for (const item of items) {
    const date = vietnamDateOf(new Date(listTimeOf(item, tab)))
    const last = groups.at(-1)
    if (last?.date === date) {
      last.items.push(item)
    } else {
      groups.push({ date, items: [item] })
    }
  }
  return groups
}
