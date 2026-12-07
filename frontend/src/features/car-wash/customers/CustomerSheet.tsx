import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { showFieldErrorsInForm } from '../../../shared/form/showFieldErrorsInForm'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { FieldLayout } from '../../../shared/form/FieldLayout'
import { Sheet } from '../../../shared/sheet/Sheet'
import { useDebouncedValue } from '../../../shared/useDebouncedValue'
import {
  contactErrorsOf,
  maxCustomerNameLength,
  normalizedLicensePlate,
  phoneDigitsOf,
} from '../common/contactRules'
import { customersApi, type CustomerRequest, type CustomerSummary } from './customersApi'
import { usePhoneMatches, useRefreshCustomers } from './useCustomers'

interface CustomerErrors {
  name?: string
  phone?: string
  licensePlate?: string
}

interface CustomerSheetProps {
  /** Trống là thêm mới. */
  customer: CustomerSummary | null
  onSaved: (customerId: number) => void
  onClose: () => void
}

/** Form khách (M21): tên 1–100 ký tự, số điện thoại 9–11 chữ số, biển số tối đa 15 ký tự. Cả hai vai trò. */
export function CustomerSheet({ customer, onSaved, onClose }: CustomerSheetProps) {
  const [name, setName] = useState(customer?.name ?? '')
  const [phone, setPhone] = useState(customer?.phone ?? '')
  const [licensePlate, setLicensePlate] = useState(customer?.licensePlate ?? '')
  const [errors, setErrors] = useState<CustomerErrors>({})
  const refresh = useRefreshCustomers()
  // Ghi cần máy chủ (bảng 4.10)
  const isOnline = useOnlineStatus()
  const save = useMutation({
    mutationFn: async (request: CustomerRequest) => {
      if (customer === null) {
        return customersApi.create(request)
      }
      await customersApi.update(customer.id, request)
      return customer.id
    },
    onSuccess: async (customerId) => {
      await refresh()
      onSaved(customerId)
    },
  })

  function submit(form: HTMLFormElement) {
    const nextErrors: CustomerErrors = contactErrorsOf(licensePlate, phone)
    const trimmedName = name.trim()
    if (trimmedName === '' || trimmedName.length > maxCustomerNameLength) {
      nextErrors.name = `Nhập tên khách, tối đa ${String(maxCustomerNameLength)} ký tự`
    }
    showFieldErrorsInForm(form, () => {
      setErrors(nextErrors)
    })
    if (Object.keys(nextErrors).length > 0) {
      return
    }
    const digits = phoneDigitsOf(phone)
    const plate = normalizedLicensePlate(licensePlate)
    save.mutate({
      name: trimmedName,
      phone: digits === '' ? null : digits,
      licensePlate: plate === '' ? null : plate,
    })
  }

  return (
    <Sheet title={customer === null ? 'Thêm khách' : 'Sửa khách'} onClose={onClose}>
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          submit(event.currentTarget)
        }}
      >
        {customer !== null && <p className="note">Đơn cũ giữ thông tin lúc bán.</p>}
        <TextField
          id="customer-name"
          label="Tên khách"
          isRequired
          value={name}
          error={errors.name}
          maxLength={maxCustomerNameLength}
          onChange={setName}
        />
        <TextField
          id="customer-phone"
          label="Số điện thoại"
          type="tel"
          value={phone}
          error={errors.phone}
          onChange={setPhone}
        />
        <PhoneMatchWarning phone={phone} exceptCustomerId={customer?.id ?? null} />
        <TextField
          id="customer-plate"
          label="Biển số"
          value={licensePlate}
          error={errors.licensePlate}
          onChange={(text) => {
            setLicensePlate(text.toUpperCase())
          }}
        />
        {save.error && (
          <p className="form-error" role="alert">
            {errorMessageOf(save.error)}
          </p>
        )}
        <OfflineSaveNote isOnline={isOnline} />
        <button
          type="submit"
          className="button-primary full-width"
          disabled={!isOnline || save.isPending}
        >
          {save.isPending ? 'Đang lưu...' : 'Lưu'}
        </button>
      </form>
    </Sheet>
  )
}

interface TextFieldProps {
  id: string
  label: string
  value: string
  error: string | undefined
  type?: 'text' | 'tel'
  isRequired?: boolean
  maxLength?: number
  onChange: (text: string) => void
}

function TextField({
  id,
  label,
  value,
  error,
  type = 'text',
  isRequired = false,
  maxLength,
  onChange,
}: TextFieldProps) {
  const fieldLabel = (
    <>
      {label}
      {isRequired && <span className="required-mark"> *</span>}
    </>
  )
  return (
    <FieldLayout id={id} label={fieldLabel} error={error}>
      {(describedBy) => (
        <input
          id={id}
          className="text-input"
          type={type}
          inputMode={type === 'tel' ? 'tel' : undefined}
          autoComplete="off"
          maxLength={maxLength}
          value={value}
          aria-invalid={error !== undefined}
          aria-describedby={describedBy}
          onChange={(event) => {
            onChange(event.target.value)
          }}
        />
      )}
    </FieldLayout>
  )
}

// Gõ xong mới hỏi máy chủ
const phoneCheckDelayMs = 400

/** M21: số điện thoại trùng khách khác thì cảnh báo vàng, vẫn lưu được (Q1 rà giai đoạn 2). */
function PhoneMatchWarning({
  phone,
  exceptCustomerId,
}: {
  phone: string
  exceptCustomerId: number | null
}) {
  const digits = useDebouncedValue(phoneDigitsOf(phone), phoneCheckDelayMs)
  const matchesQuery = usePhoneMatches(digits, exceptCustomerId)
  const matches = matchesQuery.data ?? []
  if (matches.length === 0) {
    return null
  }
  return (
    <p className="customer-warning" role="status">
      Số này trùng với khách: {matches.map((match) => match.name).join(', ')}. Vẫn lưu được.
    </p>
  )
}
