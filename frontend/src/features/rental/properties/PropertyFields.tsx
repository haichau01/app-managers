import type { ReactNode } from 'react'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { OptionalField } from '../../../shared/form/OptionalField'
import { RequiredField } from '../../../shared/form/RequiredField'
import type { FieldErrors } from '../../../shared/form/useFieldErrors'
import { ChoiceField, FieldGroup } from '../RentalFormParts'
import { choicesOf, waterPriceUnits, waterPricingLabels } from '../rentalLabels'
import type { PropertyField, PropertyFormValues } from './propertyForm'

const maxNameLength = 50
const maxAddressLength = 200
// Mục 17.9: ngày 1–28 để tháng nào cũng có; trống là cuối tháng
const billingDays = Array.from({ length: 28 }, (_, index) => String(index + 1))

interface PropertyFieldsProps {
  values: PropertyFormValues
  errors: FieldErrors<PropertyField>
  inputRef: (field: PropertyField) => (element: HTMLElement | null) => void
  onChange: (values: PropertyFormValues) => void
}

interface PropertyInfoFieldsProps extends PropertyFieldsProps {
  /** Ô mã ngắn: nhập khi thêm khu, chỉ xem khi sửa. */
  codeField: ReactNode
}

/** Tên, mã ngắn, địa chỉ: dùng khi thêm khu (PM14) và sửa cài đặt khu (PM16). */
export function PropertyInfoFields({
  values,
  errors,
  inputRef,
  onChange,
  codeField,
}: PropertyInfoFieldsProps) {
  return (
    <FieldGroup legend="Thông tin">
      <RequiredField id="property-name" label="Tên nhà trọ" error={errors.name}>
        {(describedBy) => (
          <input
            ref={inputRef('name')}
            id="property-name"
            className="text-input"
            type="text"
            maxLength={maxNameLength}
            autoComplete="off"
            value={values.name}
            aria-describedby={describedBy}
            aria-required="true"
            aria-invalid={errors.name !== undefined}
            onChange={(event) => {
              onChange({ ...values, name: event.target.value })
            }}
          />
        )}
      </RequiredField>
      {codeField}
      <div className="rental-field-wide">
        <OptionalField id="property-address" label="Địa chỉ" error={errors.address}>
          {(describedBy) => (
            <input
              ref={inputRef('address')}
              id="property-address"
              className="text-input"
              type="text"
              maxLength={maxAddressLength}
              autoComplete="off"
              value={values.address}
              aria-describedby={describedBy}
              aria-invalid={errors.address !== undefined}
              onChange={(event) => {
                onChange({ ...values, address: event.target.value })
              }}
            />
          )}
        </OptionalField>
      </div>
    </FieldGroup>
  )
}

/** Giá điện, nước và ngày làm hoá đơn (PF02). */
export function PropertyBillingFields({ values, errors, inputRef, onChange }: PropertyFieldsProps) {
  return (
    <FieldGroup legend="Điện nước và hoá đơn">
      <RequiredField
        id="property-electricity-price"
        label="Giá điện (đ/kWh)"
        error={errors.electricityPrice}
      >
        {(describedBy) => (
          <MoneyInput
            id="property-electricity-price"
            value={values.electricityPrice}
            inputRef={inputRef('electricityPrice')}
            describedBy={describedBy}
            isRequired
            isInvalid={errors.electricityPrice !== undefined}
            onChange={(electricityPrice) => {
              onChange({ ...values, electricityPrice })
            }}
          />
        )}
      </RequiredField>
      <OptionalField
        id="property-billing-day"
        label="Ngày làm hoá đơn"
        hint="App nhắc chốt chỉ số vào ngày này"
        error={errors.billingDay}
      >
        {(describedBy) => (
          <select
            ref={inputRef('billingDay')}
            id="property-billing-day"
            className="text-input"
            value={values.billingDay}
            aria-describedby={describedBy}
            aria-invalid={errors.billingDay !== undefined}
            onChange={(event) => {
              onChange({ ...values, billingDay: event.target.value })
            }}
          >
            <option value="">Ngày cuối tháng</option>
            {billingDays.map((day) => (
              <option key={day} value={day}>
                Ngày {day}
              </option>
            ))}
          </select>
        )}
      </OptionalField>
      <ChoiceField
        name="property-water-pricing"
        legend="Cách tính nước"
        choices={choicesOf(waterPricingLabels)}
        value={values.waterPricing}
        onChange={(waterPricing) => {
          onChange({ ...values, waterPricing })
        }}
      />
      <RequiredField
        id="property-water-price"
        label={`Giá nước (${waterPriceUnits[values.waterPricing]})`}
        error={errors.waterPrice}
      >
        {(describedBy) => (
          <MoneyInput
            id="property-water-price"
            value={values.waterPrice}
            inputRef={inputRef('waterPrice')}
            describedBy={describedBy}
            isRequired
            isInvalid={errors.waterPrice !== undefined}
            onChange={(waterPrice) => {
              onChange({ ...values, waterPrice })
            }}
          />
        )}
      </RequiredField>
    </FieldGroup>
  )
}
