import { BreadcrumbHeading } from '../../../shared/BreadcrumbHeading'
import { useUsers } from '../users/useUsers'
import { auditLogsApi, auditLogsQueryKey } from './auditLogsApi'
import { AuditLogView } from './AuditLogView'

/** M20, mục Nhật ký (F36): chỉ xem; mới nhất trước, lọc theo khoảng ngày và người (T31). */
export function AuditLogsPage() {
  const users = useUsers()

  return (
    <>
      <BreadcrumbHeading to=".." parentLabel="Cài đặt" title="Nhật ký" />
      {users.isError && (
        <UsersLoadError
          onRetry={() => {
            void users.refetch()
          }}
        />
      )}
      <AuditLogView
        people={users.data ?? []}
        queryKey={auditLogsQueryKey}
        loadPage={(filter, before, signal) => auditLogsApi.list(filter, before, signal)}
      />
    </>
  )
}

/** Nhật ký vẫn xem được khi không tải được danh sách người dùng; chỉ thiếu lọc theo người và tên người bị tác động. */
function UsersLoadError({ onRetry }: { onRetry: () => void }) {
  return (
    <div className="audit-users-error">
      <p className="form-error" role="alert">
        Không tải được danh sách người dùng: chưa lọc theo người được.
      </p>
      <button type="button" className="button" onClick={onRetry}>
        Thử lại
      </button>
    </div>
  )
}
