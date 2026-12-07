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
  const parts = [draft.customerName.trim() || 'Khách lẻ', draft.licensePlate, draft.customerPhone]
  return (
    <div className="cart-contact">
      <span>{parts.filter((part) => part.trim() !== '').join(' · ')}</span>
      <button type="button" className="button cart-edit-button" onClick={onEdit}>
        Sửa
      </button>
    </div>
  )
}

/** Sửa biển số (tối đa 15 ký tự, tự viết hoa), tên (tối đa 100), số điện thoại (9–11 chữ số) theo M04. */
export function ContactEditor({ draft, onDone }: { draft: DraftOrder; onDone: () => void }) {
  const { dispatch } = useDraftOrder()
  const [licensePlate, setLicensePlate] = useState(draft.licensePlate)
  const [customerName, setCustomerName] = useState(draft.customerName)
  const [customerPhone, setCustomerPhone] = useState(draft.customerPhone)
  const [errors, setErrors] = useState<ContactErrors>({})

  function save() {
    const nextErrors = contactErrorsOf(licensePlate, customerPhone)
    setErrors(nextErrors)
    if (Object.keys(nextErrors).length > 0) {
      return
    }
    dispatch({
      type: 'setContact',
      licensePlate: normalizedLicensePlate(licensePlate),
      customerName: customerName.trim(),
      customerPhone: phoneDigitsOf(customerPhone),
    })
    onDone()
  }

  return (
    <form
      className="form cart-contact-form"
      noValidate
      onSubmit={(event) => {
        event.preventDefault()
        save()
      }}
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
              setLicensePlate(event.target.value.toUpperCase())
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
              setCustomerName(event.target.value)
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
              setCustomerPhone(event.target.value)
            }}
          />
        )}
      </FieldLayout>
      <div className="confirm-actions">
        <button type="button" className="button" onClick={onDone}>
          Bỏ qua
        </button>
        <button type="submit" className="button">
          Xong
        </button>
      </div>
    </form>
  )
}
