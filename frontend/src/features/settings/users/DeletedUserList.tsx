import { useQuery } from '@tanstack/react-query'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { formatDateTime } from '../../../shared/format/dateTime'
import { RestoreButton } from '../../../shared/RestoreButton'
import '../../../shared/trash/trash.css'
import { usersApi, usersTrashQueryKey, type DeletedUser } from './usersApi'

interface DeletedUserListProps {
  /** Rửa xe thấy tài khoản của tiệm, nhà trọ thấy quản lý nhà trọ. */
  isShown: (user: DeletedUser) => boolean
  onDone: (notice: string) => Promise<void>
}

/** Tài khoản đã xoá còn khôi phục được; không có thì không hiện gì (M28, PM14). */
export function DeletedUserList({ isShown, onDone }: DeletedUserListProps) {
  const query = useQuery({
    queryKey: usersTrashQueryKey,
    queryFn: ({ signal }) => usersApi.listTrash(signal),
  })
  const users = query.data?.filter(isShown) ?? []

  if (query.error) {
    return (
      <p className="form-error" role="alert">
        {errorMessageOf(query.error)}
      </p>
    )
  }
  if (users.length === 0) {
    return null
  }
  return (
    <section aria-label="Tài khoản đã xoá">
      <h2 className="section-label">Tài khoản</h2>
      <ul className="trash-list">
        {users.map((user) => (
          <li key={user.id}>
            <article className="trash-card" aria-label={`Tài khoản ${user.username}`}>
              <div>
                <p>
                  <strong>{user.fullName}</strong> · {user.username}
                </p>
                <p className="note">
                  {user.deletedByName} xoá lúc {formatDateTime(user.deletedAt)}. Khôi phục được đến{' '}
                  {formatDateTime(user.restorableUntil)}, sau đó mất hẳn.
                </p>
              </div>
              <RestoreButton
                name={`tài khoản ${user.username}`}
                restore={() => usersApi.restore(user.id)}
                errorMessageOf={errorMessageOf}
                onRestored={() => onDone(`Đã khôi phục tài khoản ${user.username}.`)}
              />
            </article>
          </li>
        ))}
      </ul>
    </section>
  )
}
