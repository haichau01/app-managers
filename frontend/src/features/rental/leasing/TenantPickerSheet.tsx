import { useState } from 'react'
import { matchesSearch } from '../../../shared/format/search'
import { SearchIcon } from '../../../shared/SearchIcon'
import { Sheet } from '../../../shared/sheet/Sheet'
import type { TenantSummary } from '../rentalApi'
import { StatusTag } from '../StatusTag'
import { hasFullIdentity } from './tenantLabels'

interface TenantPickerSheetProps {
  tenants: readonly TenantSummary[]
  onPick: (tenant: TenantSummary) => void
  onClose: () => void
}

/** Chọn lại khách đã ghi mà chưa ở phòng nào (PM07). */
export function TenantPickerSheet({ tenants, onPick, onClose }: TenantPickerSheetProps) {
  const [search, setSearch] = useState('')
  const freeTenants = tenants.filter((tenant) => tenant.currentRoomCode === null)
  const shownTenants = freeTenants.filter((tenant) =>
    matchesSearch(search, tenant.fullName, tenant.phone),
  )

  return (
    <Sheet title="Chọn khách cũ" onClose={onClose}>
      <div className="rental-page">
        {freeTenants.length > 0 && (
          <div className="search-field">
            <SearchIcon />
            <input
              className="text-input"
              type="search"
              placeholder="Tìm tên, số điện thoại"
              aria-label="Tìm tên, số điện thoại"
              value={search}
              onChange={(event) => {
                setSearch(event.target.value)
              }}
            />
          </div>
        )}
        {shownTenants.length === 0 ? (
          <p className="note">
            {freeTenants.length === 0
              ? 'Chưa có khách nào đang chờ phòng. Khách đang ở phòng khác không hiện ở đây.'
              : 'Không tìm thấy khách này.'}
          </p>
        ) : (
          <ul className="rental-rows">
            {shownTenants.map((tenant) => (
              <li key={tenant.id}>
                <button
                  type="button"
                  className="rental-row"
                  onClick={() => {
                    onPick(tenant)
                  }}
                >
                  <span className="rental-row-text">
                    <span>{tenant.fullName}</span>
                    {tenant.phone !== null && <span className="note">{tenant.phone}</span>}
                  </span>
                  <IdentityTag tenant={tenant} />
                </button>
              </li>
            ))}
          </ul>
        )}
      </div>
    </Sheet>
  )
}

export function IdentityTag({ tenant }: { tenant: TenantSummary }) {
  return hasFullIdentity(tenant) ? (
    <StatusTag tone="ok">Đủ CCCD</StatusTag>
  ) : (
    <StatusTag tone="warn">Thiếu CCCD</StatusTag>
  )
}
