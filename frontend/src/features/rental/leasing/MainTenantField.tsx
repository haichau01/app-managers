import { useState } from 'react'
import type { TenantSummary } from '../rentalApi'
import { IdentityTag, TenantPickerSheet } from './TenantPickerSheet'

interface MainTenantFieldProps {
  tenants: readonly TenantSummary[]
  tenant: TenantSummary | undefined
  error: string | undefined
  inputRef: (element: HTMLElement | null) => void
  onPick: (tenantId: number) => void
  onAddNew: () => void
}

/** Ô "Khách chính" của PM07: bấm để chọn khách đã có hoặc thêm khách mới. */
export function MainTenantField({
  tenants,
  tenant,
  error,
  inputRef,
  onPick,
  onAddNew,
}: MainTenantFieldProps) {
  const [isPicking, setIsPicking] = useState(false)

  return (
    <div className="field">
      <span id="lease-tenant-label" className="field-label">
        Khách chính{' '}
        <span className="required-mark" aria-hidden="true">
          *
        </span>
      </span>
      <button
        ref={inputRef}
        id="lease-tenant"
        type="button"
        className="text-input lease-tenant"
        aria-labelledby="lease-tenant-label lease-tenant"
        aria-describedby={error === undefined ? undefined : 'lease-tenant-error'}
        onClick={() => {
          setIsPicking(true)
        }}
      >
        {tenant === undefined ? (
          <span className="rental-muted">Chọn hoặc thêm khách</span>
        ) : (
          <>
            <span>{tenant.fullName}</span>
            <IdentityTag tenant={tenant} />
          </>
        )}
      </button>
      {error !== undefined && (
        <p id="lease-tenant-error" className="field-error">
          {error}
        </p>
      )}
      {isPicking && (
        <TenantPickerSheet
          tenants={tenants}
          onPick={(picked) => {
            onPick(picked.id)
            setIsPicking(false)
          }}
          onAddNew={onAddNew}
          onClose={() => {
            setIsPicking(false)
          }}
        />
      )}
    </div>
  )
}
