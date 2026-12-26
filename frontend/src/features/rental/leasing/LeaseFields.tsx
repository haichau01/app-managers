import type { HTMLInputTypeAttribute, ReactNode } from 'react'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { MoreFields } from '../../../shared/form/MoreFields'
import { OptionalField } from '../../../shared/form/OptionalField'
import { RequiredField } from '../../../shared/form/RequiredField'
import { selectAllOnFocus } from '../../../shared/form/selectAllOnFocus'
import type { FieldErrors } from '../../../shared/form/useFieldErrors'
import type { LeaseField, LeaseValues } from './leaseForm'

interface LeaseFieldsProps {
  values: LeaseValues
  errors: FieldErrors<LeaseField>
  inputRef: (field: LeaseField) => (element: HTMLElement | null) => void
  onChange: (values: LeaseValues) => void
  /** Các phí của khu chọn được cho hợp đồng. */
  serviceFees: readonly { readonly id: number; readonly name: string }[]
  /** Khu tính nước theo khối thì mới cần số nước lúc vào. */
  isWaterMetered: boolean
  maxOccupants: number
  /** Đã có hoá đơn thì khoá ngày vào và chỉ số lúc vào, vì hoá đơn tính từ các số này. */
  isBilled?: boolean
  /** Sửa hợp đồng đang có: mở sẵn các ô phụ. */
  isEditing?: boolean
  /** Hợp đồng đã ghi ngày hết hạn. */
  hasEndDate?: boolean
}

const digitsOnly = (text: string) => text.replace(/\D/g, '')

/** Các ô của PM07, dùng cho tạo và sửa hợp đồng (PF09). */
export function LeaseFields({
  values,
  errors,
  inputRef,
  onChange,
  serviceFees,
  isWaterMetered,
  maxOccupants,
  isBilled = false,
  isEditing = false,
  hasEndDate = false,
}: LeaseFieldsProps) {
  const fieldProps = (field: LeaseField) => ({
    id: `lease-${field}`,
    value: values[field],
    error: errors[field],
    inputRef: inputRef(field),
    onChange: (value: string) => {
      onChange({ ...values, [field]: value })
    },
  })

  return (
    <>
      <div className="rental-pair">
        <LeaseMoneyField {...fieldProps('rent')} label="Giá thuê" />
        <LeaseMoneyField {...fieldProps('depositAmount')} label="Tiền cọc" />
      </div>
      <div className="rental-pair">
        <LeaseInputField
          {...fieldProps('startDate')}
          label="Ngày vào"
          type="date"
          isDisabled={isBilled}
        />
        <LeaseInputField
          {...fieldProps('electricityReading')}
          label="Điện lúc vào"
          isDisabled={isBilled}
          inputMode="decimal"
          unit="kWh"
        />
        {isWaterMetered && (
          <LeaseInputField
            {...fieldProps('waterReading')}
            label="Nước lúc vào"
            isDisabled={isBilled}
            inputMode="decimal"
            unit="m³"
          />
        )}
      </div>
      {isBilled && (
        <p className="note">
          Đã có hoá đơn nên không sửa được ngày vào và chỉ số lúc vào. Muốn sửa thì huỷ hoá đơn
          trước.
        </p>
      )}
      <MoreFields
        label={serviceFees.length > 0 ? 'Số người, số xe, phí dịch vụ' : 'Số người, số xe'}
        isInitiallyOpen={isEditing}
        hasError={
          errors.occupantCount !== undefined ||
          errors.vehicleCount !== undefined ||
          errors.endDate !== undefined
        }
      >
        <div className="rental-pair">
          <LeaseInputField
            {...fieldProps('occupantCount')}
            label="Số người"
            inputMode="numeric"
            maxLength={2}
            clean={digitsOnly}
            hint={
              Number(values.occupantCount) > maxOccupants
                ? `Phòng ghi tối đa ${String(maxOccupants)} người. Vẫn lưu được.`
                : undefined
            }
          />
          <LeaseInputField
            {...fieldProps('vehicleCount')}
            label="Số xe"
            inputMode="numeric"
            maxLength={2}
            clean={digitsOnly}
          />
        </div>
        {/* Cho thuê mới không hỏi ngày hết hạn; hợp đồng cũ đã ghi thì vẫn sửa, xoá được */}
        {hasEndDate && (
          <LeaseInputField
            {...fieldProps('endDate')}
            label="Hết hạn"
            type="date"
            hint="Để trống nếu thuê không thời hạn"
            Field={OptionalField}
          />
        )}
        {serviceFees.length > 0 && (
          <fieldset className="rental-choices">
            <legend className="field-label">Phí dịch vụ áp dụng</legend>
            {serviceFees.map((fee) => (
              <label key={fee.id} className="rental-choice">
                <input
                  type="checkbox"
                  checked={values.serviceFeeIds.includes(fee.id)}
                  onChange={(event) => {
                    const others = values.serviceFeeIds.filter((id) => id !== fee.id)
                    onChange({
                      ...values,
                      serviceFeeIds: event.target.checked ? [...others, fee.id] : others,
                    })
                  }}
                />
                {fee.name}
              </label>
            ))}
          </fieldset>
        )}
      </MoreFields>
    </>
  )
}

interface FieldProps {
  id: string
  label: string
  value: string
  error: string | undefined
  inputRef: (element: HTMLElement | null) => void
  onChange: (value: string) => void
}

interface LeaseInputFieldProps extends FieldProps {
  type?: HTMLInputTypeAttribute
  inputMode?: 'numeric' | 'decimal'
  maxLength?: number
  hint?: string
  unit?: string
  isDisabled?: boolean
  /** Bỏ chữ không nhận ngay khi gõ. */
  clean?: (text: string) => string
  Field?: typeof RequiredField | typeof OptionalField
}

export function LeaseInputField({
  id,
  label,
  value,
  error,
  inputRef,
  onChange,
  type = 'text',
  inputMode,
  maxLength,
  hint,
  unit,
  isDisabled = false,
  clean = (text) => text,
  Field = RequiredField,
}: LeaseInputFieldProps) {
  return (
    <Field id={id} label={label} hint={hint} error={error}>
      {(describedBy) => (
        <WithUnit unit={unit}>
          <input
            ref={inputRef}
            id={id}
            className="text-input"
            type={type}
            inputMode={inputMode}
            maxLength={maxLength}
            autoComplete="off"
            disabled={isDisabled}
            value={value}
            aria-describedby={describedBy}
            aria-required={Field === RequiredField}
            aria-invalid={error !== undefined}
            onFocus={type === 'text' ? selectAllOnFocus : undefined}
            onChange={(event) => {
              onChange(clean(event.target.value))
            }}
          />
        </WithUnit>
      )}
    </Field>
  )
}

function WithUnit({ unit, children }: { unit: string | undefined; children: ReactNode }) {
  return unit === undefined ? (
    children
  ) : (
    <span className="input-with-unit">
      {children}
      <span className="input-unit" aria-hidden="true">
        {unit}
      </span>
    </span>
  )
}

function LeaseMoneyField({ id, label, value, error, inputRef, onChange }: FieldProps) {
  return (
    <RequiredField id={id} label={label} error={error}>
      {(describedBy) => (
        <MoneyInput
          id={id}
          value={value}
          inputRef={inputRef}
          describedBy={describedBy}
          isRequired
          isInvalid={error !== undefined}
          onChange={onChange}
        />
      )}
    </RequiredField>
  )
}
