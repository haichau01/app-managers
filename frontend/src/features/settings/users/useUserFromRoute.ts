import { useParams } from 'react-router'
import type { ScreenState } from '../../../shared/screen-state/ScreenState'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import type { UserSummary } from './usersApi'
import { useUsers } from './useUsers'

/** Người dùng theo `:userId` trên đường dẫn. Không có trong danh sách thì là trạng thái trống ("không tìm thấy"). */
export function useUserFromRoute(): { state: ScreenState<UserSummary>; retry: () => void } {
  const { userId } = useParams()
  const query = useUsers()
  const listState = queryScreenState(query)
  const retry = () => {
    void query.refetch()
  }

  if (listState.kind !== 'ready') {
    return { state: listState, retry }
  }

  const user = listState.data.find((candidate) => String(candidate.id) === userId)
  return { state: user ? { kind: 'ready', data: user } : { kind: 'empty' }, retry }
}

export const userNotFoundMessage = 'Không tìm thấy người dùng này.'
