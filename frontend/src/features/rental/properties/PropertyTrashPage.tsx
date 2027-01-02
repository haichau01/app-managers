import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { rentalTrashApi } from '../../../shared/trash/trashApi'
import { TrashList } from '../../../shared/trash/TrashList'
import { useRefreshEverything } from '../../../shared/trash/useRefreshEverything'
import { SectionHeading } from '../RentalSections'
import { rentalQueryKeys, useRentalAccess } from '../useRental'
import { usePropertyScope } from './usePropertyScope'

/** PM16, mục Thùng rác: những gì đã xoá của nhà trọ này, khôi phục được trong 30 ngày (PF26). */
export function PropertyTrashPage() {
  const { property } = usePropertyScope()
  const { data: access } = useRentalAccess()
  const refreshEverything = useRefreshEverything()
  const [notice, setNotice] = useState('')
  const api = rentalTrashApi(property.id)
  const query = useQuery({
    queryKey: rentalQueryKeys.propertyTrash(property.id),
    queryFn: ({ signal }) => api.list(signal),
  })

  return (
    <>
      <SectionHeading title="Thùng rác" note="Mục đã xoá nằm đây 30 ngày rồi mất hẳn." />
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(query, (items) => items.length === 0)}
        emptyMessage="Thùng rác trống"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(items) => (
          <TrashList
            items={items}
            apiOf={() => api}
            canPurge={access?.isSuperAdmin === true}
            onDone={async (message) => {
              setNotice(message)
              await refreshEverything()
            }}
          />
        )}
      </ScreenStateView>
    </>
  )
}
