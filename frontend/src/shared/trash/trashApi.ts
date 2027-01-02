import { httpClient } from '../api/httpClient'

/** Loại mục xoá được (docs/design/glossary.md, "Giá trị enum"). */
export type CarWashTrashKind =
  | 'INVOICE'
  | 'DRAFT_ORDER'
  | 'CUSTOMER'
  | 'DEBT_RECEIPT'
  | 'FUND_ENTRY'
  | 'STOCK_DOCUMENT'
  | 'PRODUCT'
  | 'CATEGORY'
  | 'FUND'
  | 'PAYMENT_METHOD'
  | 'EXPENSE_TYPE'
export type RentalTrashKind = 'ROOM' | 'TENANT' | 'BILL' | 'FUND_ENTRY' | 'FUND' | 'SERVICE_FEE'
export type TrashKind = CarWashTrashKind | RentalTrashKind

export interface AmountChange {
  readonly name: string
  readonly before: number
  readonly after: number
}

/** Ảnh hưởng khi xoá hoặc khôi phục, do máy chủ làm thử rồi đo (mục 4.12). */
export interface DeletionImpact {
  /** Tên hoặc mã, cũng là chữ phải gõ lại. */
  readonly name: string
  readonly isUsed: boolean
  /** Mục dùng chung: số hoá đơn, phiếu còn ghi tên mục này và được giữ nguyên. */
  readonly keptDocumentCount: number
  /** Số bản ghi theo tên bảng. */
  readonly rows: readonly { readonly type: string; readonly count: number }[]
  readonly funds: readonly AmountChange[]
  readonly revenue: {
    readonly change: number
    readonly fromMonth: string
    readonly toMonth: string
  } | null
  readonly debt: AmountChange | null
  readonly stock: readonly {
    readonly name: string
    readonly before: string
    readonly after: string
  }[]
  readonly isOccupied: boolean
  readonly fingerprint: string
}

export interface TrashItem {
  readonly id: number
  readonly kind: TrashKind
  readonly name: string
  readonly deletedAt: string
  /** Trống khi xoá trước lúc có Thùng rác. */
  readonly deletedByName: string | null
  readonly restorableUntil: string
  readonly propertyId: number | null
  readonly propertyName: string | null
}

/** Gọi Thùng rác của một phần; rửa xe và từng nhà trọ cùng dạng đường dẫn. */
export function trashApiAt(basePath: string) {
  const entryPath = (entryId: number) => `${basePath}/${String(entryId)}`
  return {
    list(signal?: AbortSignal): Promise<readonly TrashItem[]> {
      return httpClient.get<readonly TrashItem[]>(basePath, signal)
    },

    deletionImpact(
      kind: TrashKind,
      entityId: number,
      signal?: AbortSignal,
    ): Promise<DeletionImpact> {
      const query = `kind=${kind}&entityId=${String(entityId)}`
      return httpClient.get<DeletionImpact>(`${basePath}/deletion-impact?${query}`, signal)
    },

    async remove(
      kind: TrashKind,
      entityId: number,
      confirmedName: string,
      fingerprint: string,
    ): Promise<void> {
      await httpClient.post<undefined>(basePath, { kind, entityId, confirmedName, fingerprint })
    },

    restoreImpact(entryId: number, signal?: AbortSignal): Promise<DeletionImpact> {
      return httpClient.get<DeletionImpact>(`${entryPath(entryId)}/restore-impact`, signal)
    },

    async restore(entryId: number, fingerprint: string): Promise<void> {
      await httpClient.post<undefined>(`${entryPath(entryId)}/restore`, { fingerprint })
    },

    async purge(entryId: number, confirmedName: string): Promise<void> {
      await httpClient.delete<undefined>(
        `${entryPath(entryId)}?confirmedName=${encodeURIComponent(confirmedName)}`,
      )
    },
  }
}

export type TrashApi = ReturnType<typeof trashApiAt>

export const carWashTrashApi = trashApiAt('/api/car-wash/trash')

export function rentalTrashApi(propertyId: number): TrashApi {
  return trashApiAt(`/api/rental/properties/${String(propertyId)}/trash`)
}
