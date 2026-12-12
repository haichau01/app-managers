import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { RequiredField } from '../../../shared/form/RequiredField'
import { useFieldErrors, type FieldErrors } from '../../../shared/form/useFieldErrors'
import { Sheet } from '../../../shared/sheet/Sheet'
import { usePropertyScope } from '../properties/usePropertyScope'
import {
  rentalApi,
  type BillAdjustmentInput,
  type BillAdjustmentKind,
  type BillDetail,
} from '../rentalApi'
import { hasErrors } from '../rentalForm'
import { ChoiceField, SubmitArea } from '../RentalFormParts'
import { useRefreshRental } from '../useRental'

// Bill.MaxAdjustmentCount, BillLine.MaxDescriptionLength ở máy chủ
const maxAdjustmentCount = 20
const maxDescriptionLength = 100

const kindChoices = [
  { value: 'ADDITION', label: 'Cộng thêm' },
  { value: 'DEDUCTION', label: 'Trừ bớt' },
] as const

/** Một khoản đang nhập; `key` chỉ để phân biệt các dòng. */
interface AdjustmentRow {
  readonly key: string
  readonly kind: BillAdjustmentKind
  readonly description: string
  readonly amount: string
}

type AdjustmentField = `${'description' | 'amount'}-${string}`

/** Sửa khoản cộng, khoản trừ của hoá đơn (PF04, 17.3 bước 2). Lưu là thay cả danh sách. */
export function AdjustmentsSheet({ bill, onClose }: { bill: BillDetail; onClose: () => void }) {
  const { property } = usePropertyScope()
  const refresh = useRefreshRental()
  const [rows, setRows] = useState<readonly AdjustmentRow[]>(() => {
    const saved = savedRowsOf(bill)
    return saved.length === 0 ? [emptyRow()] : saved
  })
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors<AdjustmentField>(
    rows.flatMap((row) => [`description-${row.key}`, `amount-${row.key}`] as const),
  )

  const save = useMutation({
    mutationFn: (adjustments: readonly BillAdjustmentInput[]) =>
      rentalApi.setBillAdjustments(property.id, bill.id, adjustments),
    onSuccess: async () => {
      await refresh()
      onClose()
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const errors = errorsOf(rows)
    showFieldErrors(errors)
    if (!hasErrors(errors)) {
      save.mutate(
        rows.map(({ kind, description, amount }) => ({
          kind,
          description: description.trim(),
          amount: Number(amount),
        })),
      )
    }
  }

  return (
    <Sheet
      title="Khoản cộng, trừ"
      onClose={() => {
        if (!save.isPending) {
          onClose()
        }
      }}
    >
      <form className="form" noValidate onSubmit={handleSubmit}>
        {rows.length === 0 && <p>Hoá đơn không có khoản cộng, trừ nào.</p>}
        {rows.map((row, index) => (
          <AdjustmentFields
            key={row.key}
            row={row}
            number={index + 1}
            errors={fieldErrors}
            inputRef={inputRef}
            onChange={(changed) => {
              setRows((current) =>
                current.map((other) => (other.key === changed.key ? changed : other)),
              )
            }}
            onRemove={() => {
              setRows((current) => current.filter((other) => other.key !== row.key))
            }}
          />
        ))}
        {rows.length < maxAdjustmentCount && (
          <button
            type="button"
            className="button"
            onClick={() => {
              setRows((current) => [...current, emptyRow()])
            }}
          >
            + Thêm khoản
          </button>
        )}
        <SubmitArea label="Lưu khoản cộng, trừ" isPending={save.isPending} error={save.error} />
      </form>
    </Sheet>
  )
}

interface AdjustmentFieldsProps {
  row: AdjustmentRow
  number: number
  errors: FieldErrors<AdjustmentField>
  inputRef: (field: AdjustmentField) => (element: HTMLElement | null) => void
  onChange: (row: AdjustmentRow) => void
  onRemove: () => void
}

function AdjustmentFields({
  row,
  number,
  errors,
  inputRef,
  onChange,
  onRemove,
}: AdjustmentFieldsProps) {
  const descriptionId = `description-${row.key}` as const
  const amountId = `amount-${row.key}` as const

  return (
    <fieldset className="bill-adjustment">
      <legend>Khoản {number}</legend>
      <ChoiceField
        name={`kind-${row.key}`}
        legend="Loại"
        choices={kindChoices}
        value={row.kind}
        onChange={(kind) => {
          onChange({ ...row, kind })
        }}
      />
      <RequiredField id={descriptionId} label="Nội dung" error={errors[descriptionId]}>
        {(describedBy) => (
          <input
            ref={inputRef(descriptionId)}
            id={descriptionId}
            className="text-input"
            type="text"
            maxLength={maxDescriptionLength}
            placeholder="Ví dụ: Sửa khoá cửa"
            value={row.description}
            aria-describedby={describedBy}
            aria-required="true"
            aria-invalid={errors[descriptionId] !== undefined}
            onChange={(event) => {
              onChange({ ...row, description: event.target.value })
            }}
          />
        )}
      </RequiredField>
      <RequiredField id={amountId} label="Số tiền" error={errors[amountId]}>
        {(describedBy) => (
          <MoneyInput
            id={amountId}
            value={row.amount}
            inputRef={inputRef(amountId)}
            describedBy={describedBy}
            isRequired
            isInvalid={errors[amountId] !== undefined}
            onChange={(amount) => {
              onChange({ ...row, amount })
            }}
          />
        )}
      </RequiredField>
      <button type="button" className="button button-plain" onClick={onRemove}>
        Bỏ khoản {number}
      </button>
    </fieldset>
  )
}

function emptyRow(): AdjustmentRow {
  return { key: crypto.randomUUID(), kind: 'ADDITION', description: '', amount: '' }
}

function savedRowsOf(bill: BillDetail): readonly AdjustmentRow[] {
  return bill.lines.flatMap(({ kind, description, lineAmount }) =>
    kind === 'ADDITION' || kind === 'DEDUCTION'
      ? [{ key: crypto.randomUUID(), kind, description, amount: String(lineAmount) }]
      : [],
  )
}

function errorsOf(rows: readonly AdjustmentRow[]): FieldErrors<AdjustmentField> {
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
