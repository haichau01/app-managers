import { useNavigate, useParams } from 'react-router'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalPaths } from '../rentalPaths'
import { useRoom } from '../useRental'
import { TenantForm } from './TenantForm'

/** PM06: thêm người ở cùng vào hợp đồng đang hiệu lực của phòng (PF08). */
export function CoOccupantCreatePage() {
  const { property } = usePropertyScope()
  const navigate = useNavigate()
  const { roomId = '' } = useParams()
  const query = useRoom(property.id, roomId)

  return (
    <>
      {!query.data?.currentLease && (
        <PropertyPageHeader title="Thêm người ở cùng" back={{ to: '../..', label: 'Phòng' }} />
      )}
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {({ id, code, currentLease }) => {
          if (currentLease === null) {
            return <p>Phòng này không có hợp đồng nào đang hiệu lực.</p>
          }
          const mainTenantPath = rentalPaths.tenant(property.id, id, currentLease.mainTenant.id)
          return (
            <TenantForm
              title="Thêm người ở cùng"
              heading="Người ở cùng"
              note={`Phòng ${code} · ${property.name}`}
              back={{ to: mainTenantPath, label: 'Khách thuê' }}
              coOccupantOfLeaseId={currentLease.id}
              onSaved={async () => {
                await navigate(mainTenantPath)
              }}
            />
          )
        }}
      </ScreenStateView>
    </>
  )
}
