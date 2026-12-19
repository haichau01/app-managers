import { useState } from 'react'
import { approximateDiscountPercent } from '../../../../calculations/orderPricing'
import { parseQuantity, stepQuantity } from '../../../../calculations/quantity'
import { formatDecimal, formatMoney } from '../../../../shared/format/money'
import { FieldLayout } from '../../../../shared/form/FieldLayout'
import { MoneyInput } from '../../../../shared/form/MoneyInput'
import { RequiredField } from '../../../../shared/form/RequiredField'
import { selectAllOnFocus } from '../../../../shared/form/selectAllOnFocus'
import type { DraftOrderLine } from '../domain/draftOrder'
import {
  maxNoteLength,
  previewOf,
  validateLine,
  valuesOf,
  type DiscountMode,
  type LineEditorErrors,
  type LineEditorValues,
} from './lineEditorValues'
import { Sheet } from '../../../../shared/sheet/Sheet'

interface LineEditorSheetProps {
  line: DraftOrderLine
  /** Dòng đã có trong đơn thì có nút Xoá dòng; dòng mới (nhập giá khi bán) thì chưa. */
  isInOrder: boolean
  onSave: (line: DraftOrderLine) => void
  onRemove: () => void
  onClose: () => void
}

/** M05: sửa số lượng, giảm giá, ghi chú của một dòng trong đơn này; không cần mạng. */
export function LineEditorSheet({
  line,
  isInOrder,
  onSave,
  onRemove,
  onClose,
}: LineEditorSheetProps) {
  const [values, setValues] = useState<LineEditorValues>(() => valuesOf(line))
  const [errors, setErrors] = useState<LineEditorErrors>({})
  const preview = previewOf(line, values)
  const change = (next: Partial<LineEditorValues>) => {
    setValues((current) => ({ ...current, ...next }))
  }

  function save() {
    const result = validateLine(line, values)
    if ('errors' in result) {
      setErrors(result.errors)
      return
    }
    onSave(result.line)
  }

  return (
    <Sheet title={line.productName} onClose={onClose}>
      <form
        className="form line-editor"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          save()
        }}
      >
        <QuantityField
          unit={line.unit}
          text={values.quantityText}
          error={errors.quantity}
          onChange={(quantityText) => {
            change({ quantityText })
          }}
        />
        {line.requiresPriceAtSale ? (
          <RequiredField id="line-unit-price" label="Đơn giá" error={errors.unitPrice}>
            {(describedBy) => (
              <MoneyInput
                id="line-unit-price"
                value={values.unitPriceDigits}
                describedBy={describedBy}
                isRequired
                isInvalid={errors.unitPrice !== undefined}
                onChange={(unitPriceDigits) => {
                  change({ unitPriceDigits })
                }}
              />
            )}
          </RequiredField>
        ) : (
          <p className="line-editor-row">
            <span>Đơn giá</span>
            <span className="amount">{formatMoney(line.unitPrice)}</span>
          </p>
        )}
        {line.requiresPriceAtSale && (
          <NoteField
            label="Nội dung công việc"
            value={values.note}
            error={errors.note}
            onChange={(note) => {
              change({ note })
            }}
          />
        )}
        <DiscountFields
          values={values}
          unitPrice={
            line.requiresPriceAtSale ? Number(values.unitPriceDigits || '0') : line.unitPrice
          }
          discountedPrice={preview?.discountedPrice ?? null}
          error={errors.discount}
          onChange={change}
        />
        {!line.requiresPriceAtSale && (
          <NoteField
            label="Ghi chú"
            value={values.note}
            error={errors.note}
            onChange={(note) => {
              change({ note })
            }}
          />
        )}
        <p className="line-editor-row line-editor-total">
          <span>Thành tiền</span>
          <span className="amount">{preview === null ? '–' : formatMoney(preview.lineAmount)}</span>
        </p>
        <div className="sheet-actions">
          {isInOrder && (
            <button type="button" className="button button-danger" onClick={onRemove}>
              Xoá dòng
            </button>
          )}
          <button type="submit" className="button-primary">
            Lưu
          </button>
        </div>
      </form>
    </Sheet>
  )
}

interface QuantityFieldProps {
  unit: string | null
  text: string
  error: string | undefined
  onChange: (text: string) => void
}

/** Ô số lượng có −/+ (5.3): − mờ khi kết quả không còn lớn hơn 0; muốn bỏ dòng thì bấm Xoá dòng. */
function QuantityField({ unit, text, error, onChange }: QuantityFieldProps) {
  const parsed = parseQuantity(text)
  const step = (direction: 1 | -1) => {
    const next = parsed.ok ? stepQuantity(parsed.quantity, direction) : null
    if (next !== null) {
      onChange(formatDecimal(next))
    }
  }
  const canDecrease = parsed.ok && stepQuantity(parsed.quantity, -1) !== null

  return (
    <FieldLayout id="line-quantity" label={unit ? `Số lượng (${unit})` : 'Số lượng'} error={error}>
      {(describedBy) => (
        <div className="quantity-stepper">
          <button
            type="button"
            className="button quantity-step"
            aria-label="Bớt 1"
            disabled={!canDecrease}
            onClick={() => {
              step(-1)
            }}
          >
            −
          </button>
          <input
            id="line-quantity"
            className="text-input number-input"
            type="text"
            inputMode="decimal"
            value={text}
            autoComplete="off"
            onFocus={selectAllOnFocus}
            aria-describedby={describedBy}
            aria-invalid={error !== undefined}
            onChange={(event) => {
              onChange(event.target.value)
            }}
          />
          <button
            type="button"
            className="button quantity-step"
            aria-label="Thêm 1"
            onClick={() => {
              step(1)
            }}
          >
            +
          </button>
        </div>
      )}
    </FieldLayout>
  )
}

interface DiscountFieldsProps {
  values: LineEditorValues
  unitPrice: number
  discountedPrice: bigint | null
  error: string | undefined
  onChange: (next: Partial<LineEditorValues>) => void
}

/** Giảm giá VNĐ hoặc %, và giá mới; gõ ô nào thì ô đó là chuẩn, ô kia tự tính (F11, 6.1 quy tắc 1). */
function DiscountFields({
  values,
  unitPrice,
  discountedPrice,
  error,
  onChange,
}: DiscountFieldsProps) {
  const isNewPriceTyped = values.lastEdited === 'newPrice' && values.newPriceDigits !== ''
  const computedNewPrice = discountedPrice === null ? '' : discountedPrice.toString()
  const shownNewPrice = isNewPriceTyped ? values.newPriceDigits : computedNewPrice
  const approximatePercent = isNewPriceTyped
    ? approximateDiscountPercent(BigInt(unitPrice), BigInt(values.newPriceDigits))
    : null

  return (
    <>
      <FieldLayout
        id="line-discount"
        label="Giảm giá"
        hint={approximatePercent === null ? undefined : `≈${formatDecimal(approximatePercent)}%`}
        error={error}
      >
        {(describedBy) => (
          <div className="discount-input">
            <div className="filter-buttons filter-segments" role="group" aria-label="Kiểu giảm">
              {(['AMOUNT', 'PERCENT'] as const satisfies readonly DiscountMode[]).map((mode) => (
                <button
                  key={mode}
                  type="button"
                  className="filter-button"
                  aria-pressed={values.discountMode === mode}
                  onClick={() => {
                    onChange({ discountMode: mode, discountText: '', lastEdited: 'discount' })
                  }}
                >
                  {mode === 'AMOUNT' ? 'VNĐ' : '%'}
                </button>
              ))}
            </div>
            {values.discountMode === 'AMOUNT' ? (
              <MoneyInput
                id="line-discount"
                value={isNewPriceTyped ? '' : values.discountText}
                describedBy={describedBy}
                isInvalid={error !== undefined}
                onChange={(discountText) => {
                  onChange({ discountText, lastEdited: 'discount' })
                }}
              />
            ) : (
              <input
                id="line-discount"
                className="text-input number-input"
                type="text"
                inputMode="decimal"
                value={isNewPriceTyped ? '' : values.discountText}
                autoComplete="off"
                onFocus={selectAllOnFocus}
                aria-describedby={describedBy}
                aria-invalid={error !== undefined}
                onChange={(event) => {
                  onChange({ discountText: event.target.value, lastEdited: 'discount' })
                }}
              />
            )}
          </div>
        )}
      </FieldLayout>
      <FieldLayout id="line-new-price" label="Giá mới">
        {(describedBy) => (
          <MoneyInput
            id="line-new-price"
            value={shownNewPrice}
            describedBy={describedBy}
            onChange={(newPriceDigits) => {
              onChange({ newPriceDigits, lastEdited: 'newPrice' })
            }}
          />
        )}
      </FieldLayout>
    </>
  )
}

interface NoteFieldProps {
  label: string
  value: string
  error: string | undefined
  onChange: (note: string) => void
}

function NoteField({ label, value, error, onChange }: NoteFieldProps) {
  return (
    <FieldLayout id="line-note" label={label} error={error}>
      {(describedBy) => (
        <input
          id="line-note"
          className="text-input"
          type="text"
          value={value}
          maxLength={maxNoteLength}
          autoComplete="off"
          aria-describedby={describedBy}
          aria-invalid={error !== undefined}
          onChange={(event) => {
            onChange(event.target.value)
          }}
        />
      )}
    </FieldLayout>
  )
}
