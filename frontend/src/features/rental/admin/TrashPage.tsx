import { DeletedUserList } from '../../settings/users/DeletedUserList'
import { rentalTrashApi } from '../../../shared/trash/trashApi'
import { TrashList } from '../../../shared/trash/TrashList'
import { useRefreshEverything } from '../../../shared/trash/useRefreshEverything'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { ConfirmCodeField } from '../../../shared/ConfirmCodeField'
import { DeleteWithConfirm } from '../../../shared/DeleteWithConfirm'
import { formatDateTime } from '../../../shared/format/dateTime'
import { RestoreButton } from '../../../shared/RestoreButton'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { rentalApi, type DeletedProperty } from '../rentalApi'
import { SectionHeading } from '../RentalSections'
import { rentalQueryKeys } from '../useRental'

/** PM14, mục Thùng rác: khôi phục nhà trọ, phòng, hoá đơn đã xoá (PF24–PF26). */
export function TrashPage() {
  const refreshEverything = useRefreshEverything()
  const [notice, setNotice] = useState('')
  const query = useQuery({
    queryKey: rentalQueryKeys.trash,
    queryFn: ({ signal }) => rentalApi.getTrash(signal),
  })

  async function finish(message: string) {
    setNotice(message)
    await refreshEverything()
  }

  return (
    <>
      <SectionHeading title="Thùng rác" />
      <p className="note">Nhà trọ và các mục đã xoá của mọi nhà trọ nằm đây 30 ngày rồi mất hẳn.</p>
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(
          query,
          ({ properties, items }) => properties.length === 0 && items.length === 0,
        )}
        emptyMessage="Thùng rác trống"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {({ properties, items }) => (
          <>
            {properties.length > 0 && (
              <ul className="rental-cards rental-form">
                {properties.map((property) => (
                  <li key={property.id}>
                    <PropertyCard property={property} onDone={finish} />
                  </li>
                ))}
              </ul>
            )}
            <TrashList
              items={items}
              apiOf={(item) => rentalTrashApi(item.propertyId ?? 0)}
              canPurge
              onDone={finish}
            />
          </>
        )}
      </ScreenStateView>
      <DeletedUserList isShown={({ role }) => role === 'PROPERTY_MANAGER'} onDone={finish} />
    </>
  )
}

type OnDone = (notice: string) => Promise<void>

function PropertyCard({ property, onDone }: { property: DeletedProperty; onDone: OnDone }) {
  const [confirmedCode, setConfirmedCode] = useState('')

  return (
    <article className="rental-card" aria-label={property.name}>
      <div>
        <strong>{property.name}</strong> <span className="rental-muted">· {property.code}</span>
        <p className="note">
          {property.deletedByName} xoá lúc {formatDateTime(property.deletedAt)}. Tự xoá hẳn sau{' '}
          {formatDateTime(property.permanentlyDeletedAt)}.
        </p>
      </div>
      <RestoreButton
        name={property.name}
        restore={() => rentalApi.restoreProperty(property.id)}
        errorMessageOf={errorMessageOf}
        onRestored={() => onDone(`Đã khôi phục ${property.name}.`)}
      />
      <DeleteWithConfirm
        buttonLabel="Xoá hẳn"
        question={
          <>
            Xoá hẳn <strong>{property.name}</strong> cùng phòng, khách thuê, ảnh CCCD, hợp đồng, hoá
            đơn, sổ quỹ? Không khôi phục được nữa.
          </>
        }
        confirmField={
          <ConfirmCodeField
            code={property.code}
            value={confirmedCode}
            onChange={setConfirmedCode}
          />
        }
        remove={() => rentalApi.deletePropertyPermanently(property.id, confirmedCode)}
        errorMessageOf={errorMessageOf}
        onAsk={() => {
          setConfirmedCode('')
        }}
        onDeleted={() => onDone(`Đã xoá hẳn ${property.name}.`)}
      />
    </article>
  )
}
