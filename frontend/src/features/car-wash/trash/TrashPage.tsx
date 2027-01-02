import { DeletedUserList } from '../../settings/users/DeletedUserList'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { backToMore } from '../../../shared/morePage'
import { PageHeader } from '../../../shared/PageHeader'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { TrashList } from '../../../shared/trash/TrashList'
import { carWashTrashApi } from '../../../shared/trash/trashApi'
import { useRefreshEverything } from '../../../shared/trash/useRefreshEverything'
import { useSession } from '../../auth/session'
import { canDeleteUsedItems } from '../../auth/userRole'

/** M28: mọi thứ đã xoá ở rửa xe, khôi phục được trong 30 ngày (F54). */
export function TrashPage() {
  const { user } = useSession()
  const refreshEverything = useRefreshEverything()
  const [notice, setNotice] = useState('')
  const query = useQuery({
    queryKey: ['car-wash', 'trash'],
    queryFn: ({ signal }) => carWashTrashApi.list(signal),
  })

  async function finish(message: string) {
    setNotice(message)
    await refreshEverything()
  }

  return (
    <div className="list-page">
      <PageHeader title="Thùng rác" back={backToMore} />
      <p className="note">Mục đã xoá nằm đây 30 ngày rồi mất hẳn.</p>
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
            apiOf={() => carWashTrashApi}
            canPurge={canDeleteUsedItems(user.role)}
            onDone={finish}
          />
        )}
      </ScreenStateView>
      {canDeleteUsedItems(user.role) && (
        <DeletedUserList isShown={({ role }) => role !== 'PROPERTY_MANAGER'} onDone={finish} />
      )}
    </div>
  )
}
