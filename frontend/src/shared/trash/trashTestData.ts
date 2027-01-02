import type { DeletionImpact, TrashItem } from './trashApi'

/** Bảng ảnh hưởng mẫu cho test, đúng dạng máy chủ trả. */
export function deletionImpact(overrides: Partial<DeletionImpact> = {}): DeletionImpact {
  return {
    name: 'HD000007',
    isUsed: true,
    keptDocumentCount: 0,
    rows: [],
    funds: [],
    revenue: null,
    debt: null,
    stock: [],
    isOccupied: false,
    fingerprint: 'dấu-1',
    ...overrides,
  }
}

export function trashItem(overrides: Partial<TrashItem> = {}): TrashItem {
  return {
    id: 3,
    kind: 'INVOICE',
    name: 'HD000007',
    deletedAt: '2027-01-02T03:00:00Z',
    deletedByName: 'Quản Trị',
    restorableUntil: '2027-02-01T03:00:00Z',
    propertyId: null,
    propertyName: null,
    ...overrides,
  }
}
