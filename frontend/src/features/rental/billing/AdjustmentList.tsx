import { MoneyInput } from '../../../shared/form/MoneyInput'
import { RequiredField } from '../../../shared/form/RequiredField'
import type { FieldErrors } from '../../../shared/form/useFieldErrors'
import { ChoiceField } from '../RentalFormParts'
import { emptyRow, type AdjustmentField, type AdjustmentRow } from './adjustmentForm'
import './billing.css'

// Bill.MaxAdjustmentCount, BillLine.MaxDescriptionLength ở máy chủ
const maxAdjustmentCount = 20
const maxDescriptionLength = 100

const kindChoices = [
  { value: 'ADDITION', label: 'Cộng thêm' },
  { value: 'DEDUCTION', label: 'Trừ bớt' },
] as const

interface AdjustmentListProps {
  rows: readonly AdjustmentRow[]
  addLabel: string
  errors: FieldErrors<AdjustmentField>
  inputRef: (field: AdjustmentField) => (element: HTMLElement | null) => void
  onChange: (rows: readonly AdjustmentRow[]) => void
}

/** Các khoản cộng, khoản trừ đang nhập của một hoá đơn (PM10, PM11). */
export function AdjustmentList({
  rows,
  addLabel,
  errors,
  inputRef,
  onChange,
}: AdjustmentListProps) {
  return (
    <>
      {rows.map((row, index) => (
        <AdjustmentFields
          key={row.key}
          row={row}
          number={index + 1}
          errors={errors}
          inputRef={inputRef}
          onChange={(changed) => {
            onChange(rows.map((other) => (other.key === changed.key ? changed : other)))
          }}
          onRemove={() => {
            onChange(rows.filter((other) => other.key !== row.key))
          }}
        />
      ))}
      {rows.length < maxAdjustmentCount && (
        <button
          type="button"
          className="button"
          onClick={() => {
            onChange([...rows, emptyRow()])
          }}
        >
          {addLabel}
        </button>
      )}
    </>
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
