import { useMutation } from '@tanstack/react-query'
import { sendUntilKnown } from '../../../shared/api/sendUntilKnown'
import { useId, useRef, useState, type ReactNode, type SubmitEvent } from 'react'
import { emptyToNull } from '../../../shared/form/emptyToNull'
import { OptionalField } from '../../../shared/form/OptionalField'
import { RequiredField } from '../../../shared/form/RequiredField'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import {
  isOtherLocation,
  useUnsavedChangesGuard,
} from '../../../shared/form/useUnsavedChangesGuard'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import { useIsDesktop } from '../../../shared/useIsDesktop'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type DocumentSide, type TenantDetail, type TenantInput } from '../rentalApi'
import { errorOutsideFields, hasErrors, missingFieldErrors, serverFieldErrors } from '../rentalForm'
import { SubmitArea } from '../RentalFormParts'
import { LockIcon } from '../rentalIcons'
import type { PageBack } from '../../../shared/PageHeader'
import { useRefreshRental } from '../useRental'
import { IdentityPhotos, type ChosenPhotos } from './IdentityPhotos'
import { IdNumberField } from './IdNumberField'
import { unclearResultMessageOf } from './unclearResult'
import './leasing.css'

type TenantField = 'fullName' | 'phone' | 'birthDate' | 'idNumber'

const fieldOrder: readonly TenantField[] = ['fullName', 'phone', 'birthDate', 'idNumber']

const fieldByCode: Readonly<Record<string, TenantField>> = {
  INVALID_NAME: 'fullName',
  INVALID_PHONE: 'phone',
  INVALID_BIRTH_DATE: 'birthDate',
  INVALID_ID_NUMBER: 'idNumber',
}

// Tenant.MaxFullNameLength ở máy chủ
const maxFullNameLength = 100

interface TenantFormProps {
  title: string
  /** Tên thẻ thông tin ở máy tính, ví dụ "Khách chính". */
  heading: string
  note: string
  back: PageBack
  /** Bỏ trống khi thêm khách mới. */
  tenant?: TenantDetail
  /** Khách mới là người ở cùng của hợp đồng này; null là khách chưa có phòng. */
  coOccupantOfLeaseId: number | null
  onSaved: (tenantId: number) => Promise<void>
  /** Phần dưới các ô, ví dụ danh sách người ở cùng. */
  children?: ReactNode
}

/** PM06: thông tin khách thuê, số và ảnh CCCD (PF08, mục 17.8). Ảnh chỉ gửi khi bấm Lưu. */
export function TenantForm({
  title,
  heading,
  note,
  back,
  tenant,
  coOccupantOfLeaseId,
  onSaved,
  children,
}: TenantFormProps) {
  const { property, canWrite } = usePropertyScope()
  const isDesktop = useIsDesktop()
  const refresh = useRefreshRental()
  const formId = useId()
  // Khách đã ghi mà ảnh gửi lỗi thì lần bấm sau sửa khách đó, không thêm người thứ hai
  const savedTenantId = useRef(tenant?.id)
  // Mỗi lần mở form một mã: mất mạng lúc lưu thì gửi lại vẫn chỉ ghi một khách
  const [idempotencyKey] = useState(() => crypto.randomUUID())
  const [values, setValues] = useState<Record<TenantField, string>>({
    fullName: tenant?.fullName ?? '',
    phone: tenant?.phone ?? '',
    birthDate: tenant?.birthDate ?? '',
    idNumber: tenant?.idNumber ?? '',
  })
  const [photos, setPhotos] = useState<ChosenPhotos>({})
  const [isChanged, setIsChanged] = useState(false)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)
  // Thêm khách lúc tạo hợp đồng là một bước trên cùng trang: lùi về form hợp đồng cũng là rời form này
  const guard = useUnsavedChangesGuard(isChanged, isOtherLocation)

  const save = useMutation({
    // Rời màn là bỏ số và ảnh CCCD khỏi bộ nhớ (mục 17.8)
    gcTime: 0,
    mutationFn: async () => {
      const input: TenantInput = {
        fullName: values.fullName,
        phone: emptyToNull(values.phone),
        birthDate: emptyToNull(values.birthDate),
        idNumber: emptyToNull(values.idNumber),
      }
      if (savedTenantId.current === undefined) {
        savedTenantId.current = await sendUntilKnown(
          () => rentalApi.createTenant(property.id, input, coOccupantOfLeaseId, idempotencyKey),
          () => undefined,
        )
      } else {
        await rentalApi.updateTenant(property.id, savedTenantId.current, input)
      }
      for (const [side, photo] of Object.entries(photos) as [DocumentSide, Blob][]) {
        await rentalApi.saveTenantPhoto(property.id, savedTenantId.current, side, photo)
      }
      return savedTenantId.current
    },
    onSuccess: async (tenantId) => {
      guard.allowLeaving()
      await refresh()
      await onSaved(tenantId)
    },
    onError: (error) => {
      showFieldErrors(serverFieldErrors(error, fieldByCode) ?? {})
    },
  })

  function change(changed: Partial<Record<TenantField, string>>) {
    setIsChanged(true)
    setValues((current) => ({ ...current, ...changed }))
  }

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const errors = missingFieldErrors(values, { fullName: 'Nhập họ tên' })
    showFieldErrors(errors)
    if (!hasErrors(errors)) {
      save.mutate()
    }
  }

  const identityNote = (
    <p className="note identity-note">
      <LockIcon />
      <span>
        Chỉ quản lý {property.name} và cấp cao nhất xem được số, ảnh CCCD. Ảnh không lưu lại trên{' '}
        <span className="narrow-only">điện thoại</span>
        <span className="wide-only">máy</span>.
      </span>
    </p>
  )
  const unclearMessage = unclearResultMessageOf(save.error, 'khách thuê')
  const submitArea = (
    <>
      {unclearMessage !== null && (
        <p className="form-error" role="alert">
          {unclearMessage}
        </p>
      )}
      <SubmitArea
        label="Lưu khách thuê"
        formId={formId}
        isPending={save.isPending}
        error={unclearMessage !== null ? null : errorOutsideFields(save.error, fieldByCode)}
        isReadOnly={!canWrite}
      />
    </>
  )

  return (
    <>
      <PropertyPageHeader title={title} note={note} back={back} actions={isDesktop && submitArea} />
      {guard.prompt}
      <form id={formId} className="tenant-layout" noValidate onSubmit={handleSubmit}>
        <div className="rental-panel rental-form-stack">
          <h2 className="wide-only">{heading}</h2>
          <RequiredField id="tenant-name" label="Họ tên" error={fieldErrors.fullName}>
            {(describedBy) => (
              <input
                ref={inputRef('fullName')}
                id="tenant-name"
                className="text-input"
                type="text"
                maxLength={maxFullNameLength}
                autoComplete="off"
                value={values.fullName}
                aria-describedby={describedBy}
                aria-required="true"
                aria-invalid={fieldErrors.fullName !== undefined}
                onChange={(event) => {
                  change({ fullName: event.target.value })
                }}
              />
            )}
          </RequiredField>
          <div className="rental-pair">
            <OptionalField id="tenant-phone" label="Điện thoại" error={fieldErrors.phone}>
              {(describedBy) => (
                <input
                  ref={inputRef('phone')}
                  id="tenant-phone"
                  className="text-input"
                  type="tel"
                  autoComplete="off"
                  value={values.phone}
                  aria-describedby={describedBy}
                  aria-invalid={fieldErrors.phone !== undefined}
                  onChange={(event) => {
                    change({ phone: event.target.value })
                  }}
                />
              )}
            </OptionalField>
            <OptionalField id="tenant-birth-date" label="Ngày sinh" error={fieldErrors.birthDate}>
              {(describedBy) => (
                <input
                  ref={inputRef('birthDate')}
                  id="tenant-birth-date"
                  className="text-input"
                  type="date"
                  max={vietnamDateOf(new Date())}
                  value={values.birthDate}
                  aria-describedby={describedBy}
                  aria-invalid={fieldErrors.birthDate !== undefined}
                  onChange={(event) => {
                    change({ birthDate: event.target.value })
                  }}
                />
              )}
            </OptionalField>
          </div>
          <IdNumberField
            value={values.idNumber}
            isSaved={tenant !== undefined && tenant.idNumber !== null}
            error={fieldErrors.idNumber}
            inputRef={inputRef('idNumber')}
            onChange={(idNumber) => {
              change({ idNumber })
            }}
          />
          {isDesktop && children}
        </div>
        <section className="rental-panel rental-form-stack">
          <IdentityPhotos
            tenant={tenant}
            photos={photos}
            onChoose={(side, photo) => {
              setIsChanged(true)
              setPhotos((current) => ({ ...current, [side]: photo }))
            }}
          />
          {isDesktop ? identityNote : children}
        </section>
      </form>
      {!isDesktop && identityNote}
      {!isDesktop && <div className="sticky-action tenant-submit">{submitArea}</div>}
    </>
  )
}
