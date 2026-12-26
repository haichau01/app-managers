import { useState } from 'react'
import { RequiredField } from '../../../shared/form/RequiredField'
import type { TenantSummary } from '../rentalApi'
import { TenantPickerSheet } from './TenantPickerSheet'

export const maxTenantNameLength = 100

interface MainTenantFieldProps {
  /** Khách đã ghi của khu, để chọn lại khách cũ. */
  tenants: readonly TenantSummary[]
  /** Khách cũ đã chọn; undefined là khách mới, chỉ có tên đang gõ. */
  tenant: TenantSummary | undefined
  name: string
  error: string | undefined
  inputRef: (element: HTMLElement | null) => void
  onNameChange: (name: string) => void
  onPick: (tenant: TenantSummary) => void
}

/** Ô "Tên khách" của PM07: gõ thẳng tên, khỏi qua bước thêm khách. Điện thoại, CCCD bổ sung sau ở trang phòng nếu cần. */
export function MainTenantField({
  tenants,
  tenant,
  name,
  error,
  inputRef,
  onNameChange,
  onPick,
}: MainTenantFieldProps) {
  const [isPicking, setIsPicking] = useState(false)
  const hasFreeTenants = tenants.some((candidate) => candidate.currentRoomCode === null)

  return (
    <div className="lease-tenant">
      <RequiredField
        id="lease-tenant"
        label="Tên khách"
        hint={tenant === undefined ? undefined : 'Khách cũ, dùng lại hồ sơ đã có'}
        error={error}
      >
        {(describedBy) => (
          <input
            ref={inputRef}
            id="lease-tenant"
            className="text-input"
            type="text"
            autoCapitalize="words"
            autoComplete="off"
            maxLength={maxTenantNameLength}
            value={name}
            aria-describedby={describedBy}
            aria-required="true"
            aria-invalid={error !== undefined}
            onChange={(event) => {
              onNameChange(event.target.value)
            }}
          />
        )}
      </RequiredField>
      {hasFreeTenants && (
        <button
          type="button"
          className="link-button"
          onClick={() => {
            setIsPicking(true)
          }}
        >
          Chọn khách cũ
        </button>
      )}
      {isPicking && (
        <TenantPickerSheet
          tenants={tenants}
          onPick={(picked) => {
            onPick(picked)
            setIsPicking(false)
          }}
          onClose={() => {
            setIsPicking(false)
          }}
        />
      )}
    </div>
  )
}
