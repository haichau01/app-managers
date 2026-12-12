import type { FieldErrors } from '../../../shared/form/useFieldErrors'
import type { BillAdjustmentInput, BillAdjustmentKind, BillLine } from '../rentalApi'

/** Một khoản đang nhập; `key` chỉ để phân biệt các dòng. */
export interface AdjustmentRow {
  readonly key: string
  readonly kind: BillAdjustmentKind
  readonly description: string
  readonly amount: string
}

export type AdjustmentField = `${'description' | 'amount'}-${string}`

export function emptyRow(): AdjustmentRow {
  return { key: crypto.randomUUID(), kind: 'ADDITION', description: '', amount: '' }
}

export function savedRowsOf(lines: readonly BillLine[]): readonly AdjustmentRow[] {
  return lines.flatMap(({ kind, description, lineAmount }) =>
    kind === 'ADDITION' || kind === 'DEDUCTION'
      ? [{ key: crypto.randomUUID(), kind, description, amount: String(lineAmount) }]
      : [],
  )
}

export function adjustmentErrors(rows: readonly AdjustmentRow[]): FieldErrors<AdjustmentField> {
  const errors: FieldErrors<AdjustmentField> = {}
  for (const row of rows) {
    if (row.description.trim() === '') {
      errors[`description-${row.key}`] = 'Nhập nội dung'
    }
    if (Number(row.amount) === 0) {
      errors[`amount-${row.key}`] = 'Nhập số tiền lớn hơn 0'
    }
  }
  return errors
}

export function adjustmentFieldsOf(rows: readonly AdjustmentRow[]): readonly AdjustmentField[] {
  return rows.flatMap((row) => [`description-${row.key}`, `amount-${row.key}`] as const)
}

export function toAdjustmentInputs(rows: readonly AdjustmentRow[]): readonly BillAdjustmentInput[] {
  return rows.map(({ kind, description, amount }) => ({
    kind,
    description: description.trim(),
    amount: Number(amount),
  }))
}
