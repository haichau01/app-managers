import { useState } from 'react'
import { MoneyInput } from '../../../../shared/form/MoneyInput'
import { FieldLayout } from '../../../../shared/form/FieldLayout'
import { selectAllOnFocus } from '../../../../shared/form/selectAllOnFocus'
import { formatDecimal } from '../../../../shared/format/money'
import type { DraftOrderDiscount } from '../domain/draftOrder'
import { Sheet } from '../../../../shared/sheet/Sheet'

const percentPattern = /^\d{1,3}([.,]\d{1,2})?$/

interface OrderDiscountSheetProps {
  discount: DraftOrderDiscount | null
  onApply: (discount: DraftOrderDiscount | null) => void
  onClose: () => void
}

/** Giảm giá cả đơn VNĐ hoặc % (F13, M04); vượt tổng thành tiền thì M04 báo lỗi, chưa cho thanh toán (6.1 quy tắc 4). */
export function OrderDiscountSheet({ discount, onApply, onClose }: OrderDiscountSheetProps) {
  const [mode, setMode] = useState<'AMOUNT' | 'PERCENT'>(discount?.type ?? 'AMOUNT')
  const [text, setText] = useState(textOf(discount))
  const [error, setError] = useState<string | undefined>()

  function apply() {
    const trimmed = text.trim()
    if (trimmed === '' || Number(trimmed.replace(',', '.')) === 0) {
      onApply(null)
      return
    }
    if (mode === 'AMOUNT') {
      onApply({ type: 'AMOUNT', amount: Number(trimmed) })
      return
    }
    const percent = trimmed.replace(',', '.')
    if (!percentPattern.test(trimmed) || Number(percent) > 100) {
      setError('Giảm từ 0 đến 100%, tối đa 2 số lẻ')
      return
    }
    onApply({ type: 'PERCENT', percent })
  }

  return (
    <Sheet title="Giảm giá cả đơn" onClose={onClose}>
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          apply()
        }}
      >
        <div className="filter-buttons filter-segments" role="group" aria-label="Kiểu giảm">
          {(['AMOUNT', 'PERCENT'] as const).map((option) => (
            <button
              key={option}
              type="button"
              className="filter-button"
              aria-pressed={mode === option}
              onClick={() => {
                setMode(option)
                setText('')
                setError(undefined)
              }}
            >
              {option === 'AMOUNT' ? 'VNĐ' : '%'}
            </button>
          ))}
        </div>
        <FieldLayout
          id="order-discount"
          label={mode === 'AMOUNT' ? 'Số tiền giảm' : 'Phần trăm giảm'}
          error={error}
        >
          {(describedBy) =>
            mode === 'AMOUNT' ? (
              <MoneyInput
                id="order-discount"
                value={text}
                describedBy={describedBy}
                onChange={setText}
              />
            ) : (
              <input
                id="order-discount"
                className="text-input number-input"
                type="text"
                inputMode="decimal"
                value={text}
                autoComplete="off"
                onFocus={selectAllOnFocus}
                aria-describedby={describedBy}
                aria-invalid={error !== undefined}
                onChange={(event) => {
                  setText(event.target.value)
                }}
              />
            )
          }
        </FieldLayout>
        <div className="sheet-actions">
          <button
            type="button"
            className="button"
            onClick={() => {
              onApply(null)
            }}
          >
            Bỏ giảm giá
          </button>
          <button type="submit" className="button-primary">
            Áp dụng
          </button>
        </div>
      </form>
    </Sheet>
  )
}

function textOf(discount: DraftOrderDiscount | null): string {
  if (discount?.type === 'AMOUNT') {
    return String(discount.amount)
  }
  return discount?.type === 'PERCENT' ? formatDecimal(discount.percent) : ''
}
