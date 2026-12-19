import { useState } from 'react'
import { FieldLayout } from '../../../../shared/form/FieldLayout'
import type { DraftOrder } from '../domain/draftOrder'
import {
  contactErrorsOf,
  maxCustomerNameLength,
  normalizedLicensePlate,
  phoneDigitsOf,
  type ContactErrors,
} from '../../common/contactRules'
import { useDraftOrder } from './useDraftOrder'

/** Khách và biển số ở đầu M04: không bắt buộc; để trống tên thì hiện "Khách lẻ" (F13). */
export function ContactSummary({ draft, onEdit }: { draft: DraftOrder; onEdit: () => void }) {
  const customerName = draft.customerName.trim() || 'Khách lẻ'
  const plate = draft.licensePlate.trim()
  const details = [plate === '' ? '' : customerName, draft.customerPhone].filter(
    (part) => part.trim() !== '',
  )
  // Cả thẻ là một nút: biển số (hoặc tên khách) đậm, khách và số điện thoại dưới, chữ Sửa bên phải (P04)
  return (
    <button type="button" className="cart-contact" onClick={onEdit}>
      <span className="cart-contact-icon" aria-hidden="true">
        <PersonIcon />
      </span>
      <span className="cart-contact-text">
        <span className="cart-contact-main">{plate === '' ? customerName : plate}</span>
        {details.length > 0 && <span className="note">{details.join(' · ')}</span>}
      </span>
      <span className="cart-contact-edit">Sửa</span>
    </button>
  )
}

function PersonIcon() {
  return (
    <svg
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      aria-hidden="true"
      focusable="false"
    >
      <circle cx="12" cy="8" r="4" />
      <path d="M4 21a8 8 0 0 1 16 0" />
    </svg>
  )
}

type ContactField = 'licensePlate' | 'customerName' | 'customerPhone'

/** Sửa biển số (tối đa 15 ký tự, tự viết hoa), tên (tối đa 100), số điện thoại (9–11 chữ số) theo M04. */
export function ContactEditor({ draft, onDone }: { draft: DraftOrder; onDone: () => void }) {
  const { dispatch } = useDraftOrder()
  const [licensePlate, setLicensePlate] = useState(draft.licensePlate)
  const [customerName, setCustomerName] = useState(draft.customerName)
  const [customerPhone, setCustomerPhone] = useState(draft.customerPhone)
  const [errors, setErrors] = useState<ContactErrors>({})
  const [original] = useState(draft)

  // Ghi vào đơn ngay khi gõ: bấm thẳng Thanh toán hay Lưu tạm mà chưa bấm Xong vẫn không mất biển số
  function change(typed: Partial<Pick<DraftOrder, ContactField>>) {
    const next = { licensePlate, customerName, customerPhone, ...typed }
    setLicensePlate(next.licensePlate)
    setCustomerName(next.customerName)
    setCustomerPhone(next.customerPhone)
    dispatch({
      type: 'setContact',
      licensePlate: normalizedLicensePlate(next.licensePlate),
      customerName: next.customerName.trim(),
      customerPhone: phoneDigitsOf(next.customerPhone),
    })
  }

  function showErrors(): boolean {
    const nextErrors = contactErrorsOf(licensePlate, customerPhone)
    setErrors(nextErrors)
    return Object.keys(nextErrors).length > 0
  }

  return (
    <form
      className="form cart-contact-form"
      noValidate
      onSubmit={(event) => {
        event.preventDefault()
        if (!showErrors()) {
          onDone()
        }
      }}
      onBlur={showErrors}
    >
      <FieldLayout id="order-plate" label="Biển số" error={errors.licensePlate}>
        {(describedBy) => (
          <input
            id="order-plate"
            className="text-input plate-input"
            type="text"
            value={licensePlate}
            autoComplete="off"
            aria-describedby={describedBy}
            aria-invalid={errors.licensePlate !== undefined}
            onChange={(event) => {
              change({ licensePlate: event.target.value.toUpperCase() })
            }}
          />
        )}
      </FieldLayout>
      <FieldLayout id="order-customer-name" label="Tên khách">
        {(describedBy) => (
          <input
            id="order-customer-name"
            className="text-input"
            type="text"
            value={customerName}
            maxLength={maxCustomerNameLength}
            autoComplete="off"
            aria-describedby={describedBy}
            onChange={(event) => {
              change({ customerName: event.target.value })
            }}
          />
        )}
      </FieldLayout>
      <FieldLayout id="order-customer-phone" label="Số điện thoại" error={errors.phone}>
        {(describedBy) => (
          <input
            id="order-customer-phone"
            className="text-input"
            type="tel"
            inputMode="tel"
            value={customerPhone}
            autoComplete="off"
            aria-describedby={describedBy}
            aria-invalid={errors.phone !== undefined}
            onChange={(event) => {
              change({ customerPhone: event.target.value })
            }}
          />
        )}
      </FieldLayout>
      <div className="confirm-actions">
        <button
          type="button"
          className="button"
          onClick={() => {
            change(original)
            onDone()
          }}
        >
          Bỏ qua
        </button>
        <button type="submit" className="button">
          Xong
        </button>
      </div>
    </form>
  )
}
