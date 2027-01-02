import { useMutation, useQuery } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { Sheet } from '../../../shared/sheet/Sheet'
import { useIsDesktop } from '../../../shared/useIsDesktop'
import { rentalApi, type Property } from '../rentalApi'
import { errorOutsideFields, hasErrors, missingFieldErrors, serverFieldErrors } from '../rentalForm'
import { SubmitArea } from '../RentalFormParts'
import { waterPriceUnits, waterPricingLabels } from '../rentalLabels'
import { SectionHeading } from '../RentalSections'
import { rentalQueryKeys, useRefreshRental, useRentalAccess } from '../useRental'
import { DeletePropertyControl } from './DeletePropertyControl'
import { PropertyBillingFields, PropertyInfoFields } from './PropertyFields'
import {
  propertyFieldByCode,
  propertyFieldOrder,
  propertyValuesOf,
  requiredPropertyMessages,
  toPropertySettings,
} from './propertyForm'
import { ServiceFees } from './ServiceFees'
import { usePropertyScope } from './usePropertyScope'

const settingsFormId = 'property-settings-form'
const savedNotice = 'Đã lưu cài đặt nhà trọ.'
const newPriceNote = 'Giá mới chỉ áp dụng cho hoá đơn tạo sau khi lưu; hoá đơn cũ giữ giá cũ.'

/** PM16, mục Cài đặt khu (PF02): máy tính là form, điện thoại là danh sách, chạm một dòng để sửa. */
export function PropertySettingsPage() {
  const { property } = usePropertyScope()
  const isDesktop = useIsDesktop()
  const { data: access } = useRentalAccess()
  const query = useQuery({
    queryKey: rentalQueryKeys.property(property.id),
    queryFn: ({ signal }) => rentalApi.getProperty(property.id, signal),
  })

  return (
    <ScreenStateView
      state={queryScreenState(query)}
      emptyMessage=""
      onRetry={() => {
        void query.refetch()
      }}
    >
      {(settings) => (
        <>
          <div className="page-top">
            <SectionHeading title="Cài đặt nhà trọ" />
            {access?.isSuperAdmin === true && <DeletePropertyControl propertyId={property.id} />}
          </div>
          {isDesktop ? <SettingsForm property={settings} /> : <SettingsRows property={settings} />}
        </>
      )}
    </ScreenStateView>
  )
}

function usePropertySettingsForm(property: Property, onSaved?: () => void) {
  const refresh = useRefreshRental()
  const [values, setValues] = useState(() => propertyValuesOf(property))
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(propertyFieldOrder)

  const save = useMutation({
    mutationFn: () => rentalApi.updateProperty(property.id, toPropertySettings(values)),
    onSuccess: async () => {
      await refresh()
      onSaved?.()
    },
    onError: (error) => {
      showFieldErrors(serverFieldErrors(error, propertyFieldByCode) ?? {})
    },
  })

  return {
    save,
    fields: {
      values,
      errors: fieldErrors,
      inputRef,
      onChange: (changed: typeof values) => {
        // Đang sửa tiếp thì câu "Đã lưu" không còn đúng
        save.reset()
        setValues(changed)
      },
    },
    handleSubmit: (event: SubmitEvent<HTMLFormElement>) => {
      event.preventDefault()
      const errors = missingFieldErrors(values, requiredPropertyMessages)
      showFieldErrors(errors)
      if (!hasErrors(errors)) {
        save.mutate()
      }
    },
  }
}

function SettingsForm({ property }: { property: Property }) {
  const { canWrite } = usePropertyScope()
  const { save, fields, handleSubmit } = usePropertySettingsForm(property)

  return (
    <>
      <form id={settingsFormId} className="form" noValidate onSubmit={handleSubmit}>
        <PropertyInfoFields {...fields} codeField={<FixedCode code={property.code} />} />
        <PropertyBillingFields {...fields} />
      </form>
      <ServiceFees />
      <div className="rental-save-bar">
        <p className="note">{newPriceNote}</p>
        <p className="form-success" role="status">
          {save.isSuccess && savedNotice}
        </p>
        <SubmitArea
          label="Lưu thay đổi"
          formId={settingsFormId}
          isPending={save.isPending}
          error={errorOutsideFields(save.error, propertyFieldByCode)}
          isReadOnly={!canWrite}
        />
      </div>
    </>
  )
}

function FixedCode({ code }: { code: string }) {
  return (
    <div className="field">
      <span className="field-label">Mã ngắn</span>
      <span className="text-input rental-fixed-value">{code} · không đổi được</span>
    </div>
  )
}

type SettingsGroup = 'info' | 'billing'

function SettingsRows({ property }: { property: Property }) {
  const [openGroup, setOpenGroup] = useState<SettingsGroup | null>(null)
  const [notice, setNotice] = useState('')
  const rows: readonly {
    readonly group: SettingsGroup
    readonly label: string
    readonly value: string
  }[] = [
    { group: 'info', label: 'Tên nhà trọ', value: `${property.name} · ${property.code}` },
    { group: 'info', label: 'Địa chỉ', value: property.address ?? 'Chưa có' },
    {
      group: 'billing',
      label: 'Giá điện',
      value: `${formatMoney(property.electricityPrice)}/kWh`,
    },
    {
      group: 'billing',
      label: 'Nước',
      value: `${waterPricingLabels[property.waterPricing]} · ${formatMoney(property.waterPrice)}${waterPriceUnits[property.waterPricing].replace('đ', '')}`,
    },
    {
      group: 'billing',
      label: 'Ngày làm hoá đơn',
      value: property.billingDay === null ? 'Cuối tháng' : `Ngày ${String(property.billingDay)}`,
    },
  ]

  return (
    <>
      <p className="form-success" role="status">
        {notice}
      </p>
      <section className="rental-row-group">
        <h2>Thông tin, điện nước</h2>
        <ul className="rental-rows">
          {rows.map((row) => (
            <li key={row.label}>
              <button
                type="button"
                className="rental-row setting-row"
                onClick={() => {
                  setNotice('')
                  setOpenGroup(row.group)
                }}
              >
                <span>{row.label}</span>
                <span className="setting-value">{row.value}</span>
                <span className="rental-chevron" aria-hidden="true">
                  ›
                </span>
              </button>
            </li>
          ))}
        </ul>
      </section>
      <ServiceFees />
      <p className="note">Chạm một dòng để sửa. {newPriceNote}</p>
      {openGroup !== null && (
        <SettingsSheet
          property={property}
          group={openGroup}
          onClose={() => {
            setOpenGroup(null)
          }}
          onSaved={() => {
            setOpenGroup(null)
            setNotice(savedNotice)
          }}
        />
      )}
    </>
  )
}

interface SettingsSheetProps {
  property: Property
  group: SettingsGroup
  onClose: () => void
  onSaved: () => void
}

function SettingsSheet({ property, group, onClose, onSaved }: SettingsSheetProps) {
  const { canWrite } = usePropertyScope()
  const { save, fields, handleSubmit } = usePropertySettingsForm(property, onSaved)

  return (
    <Sheet
      title="Sửa cài đặt nhà trọ"
      onClose={() => {
        // Đang gửi thì không đóng: đóng rồi máy chủ báo lỗi thì không ai thấy
        if (!save.isPending) {
          onClose()
        }
      }}
    >
      <form className="form" noValidate onSubmit={handleSubmit}>
        {group === 'info' ? (
          <PropertyInfoFields {...fields} codeField={<FixedCode code={property.code} />} />
        ) : (
          <PropertyBillingFields {...fields} />
        )}
        <SubmitArea
          label="Lưu thay đổi"
          isPending={save.isPending}
          error={errorOutsideFields(save.error, propertyFieldByCode)}
          isReadOnly={!canWrite}
        />
      </form>
    </Sheet>
  )
}
