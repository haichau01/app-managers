import { describe, expect, it } from 'vitest'
import type { OrderListItem } from '../salesApi'
import { groupByDay } from './orderListGroups'

function item(id: number, completedAt: string): OrderListItem {
  return {
    id,
    orderCode: `DH${String(id).padStart(6, '0')}`,
    invoiceCode: `HD${String(id).padStart(6, '0')}`,
    status: 'COMPLETED',
    licensePlate: null,
    customerName: null,
    amountDue: 100_000,
    createdAt: completedAt,
    completedAt,
    cancelledAt: null,
    cancelReason: null,
    paymentMethodNames: ['Tiền mặt'],
    remainingDebt: 0,
  }
}

describe('groupByDay', () => {
  it('chia ngày theo giờ Việt Nam: 17:00 UTC đã là ngày hôm sau', () => {
    const groups = groupByDay(
      [
        item(3, '2026-12-04T17:30:00Z'),
        item(2, '2026-12-04T16:30:00Z'),
        item(1, '2026-12-04T03:00:00Z'),
      ],
      'INVOICES',
    )

    expect(groups.map((group) => [group.date, group.items.map((order) => order.id)])).toEqual([
      ['2026-12-05', [3]],
      ['2026-12-04', [2, 1]],
    ])
  })
})
