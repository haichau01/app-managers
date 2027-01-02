import { DeleteRentalItem } from '../DeleteRentalItem'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { DeleteWithConfirm } from '../../../shared/DeleteWithConfirm'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ForbiddenView, ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { maskPhone } from '../leasing/tenantLabels'
import { rentalApi, type TenantSummary } from '../rentalApi'
import { SectionHeading } from '../RentalSections'
import { rentalQueryKeys, useRefreshRental, useRentalAccess } from '../useRental'
import { usePropertyScope } from './usePropertyScope'

/** Khách không còn ở phòng nào; cấp cao nhất xoá ảnh CCCD hoặc xoá hẳn khách (mục 17.2, 17.8, PF26). */
export function FormerTenantsPage() {
  const { property } = usePropertyScope()
  const { data: access } = useRentalAccess()
  const [notice, setNotice] = useState('')
  const query = useQuery({
    queryKey: rentalQueryKeys.tenants(property.id),
    queryFn: ({ signal }) => rentalApi.listTenants(property.id, signal),
    select: (tenants) => tenants.filter((tenant) => tenant.currentRoomCode === null),
  })

  if (access?.isSuperAdmin === false) {
    return <ForbiddenView />
  }
  return (
    <>
      <SectionHeading title="Khách cũ" />
      <p className="note">
        Khách không còn ở phòng nào. Xoá ảnh CCCD thì họ tên, số CCCD và hoá đơn vẫn giữ. Xoá khách
        thì mất cả hợp đồng, hoá đơn và phiếu thu của khách.
      </p>
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(query, (tenants) => tenants.length === 0)}
        emptyMessage="Chưa có khách cũ nào."
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(tenants) => (
          <ul className="rental-cards">
            {tenants.map((tenant) => (
              <FormerTenant key={tenant.id} tenant={tenant} onNotice={setNotice} />
            ))}
          </ul>
        )}
      </ScreenStateView>
    </>
  )
}

function FormerTenant({
  tenant,
  onNotice,
}: {
  tenant: TenantSummary
  onNotice: (notice: string) => void
}) {
  const { property } = usePropertyScope()
  const refresh = useRefreshRental()

  return (
    <li className="rental-card rental-panel">
      <div className="rental-row-text">
        <strong>{tenant.fullName}</strong>
        {tenant.phone !== null && <span className="note">{maskPhone(tenant.phone)}</span>}
      </div>
      {(tenant.hasFrontPhoto || tenant.hasBackPhoto) && (
        <DeleteWithConfirm
          buttonLabel="Xoá ảnh CCCD"
          question={`Xoá ảnh CCCD của ${tenant.fullName}? Xoá rồi không lấy lại được.`}
          remove={() => rentalApi.deleteTenantPhotos(property.id, tenant.id)}
          errorMessageOf={errorMessageOf}
          onAsk={() => {
            onNotice('')
          }}
          onDeleted={async () => {
            onNotice(`Đã xoá ảnh CCCD của ${tenant.fullName}.`)
            await refresh()
          }}
        />
      )}
      <DeleteRentalItem
        kind="TENANT"
        entityId={tenant.id}
        label="Xoá khách"
        name={tenant.fullName}
        isInList
      />
    </li>
  )
}
