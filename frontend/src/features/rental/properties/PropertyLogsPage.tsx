import { AuditLogView } from '../../settings/audit-logs/AuditLogView'
import { rentalApi } from '../rentalApi'
import { rentalQueryKeys } from '../useRental'
import { usePropertyScope } from './usePropertyScope'

/** PM16, mục Nhật ký khu (PF14): chỉ việc của khu này. */
export function PropertyLogsPage() {
  const { property } = usePropertyScope()

  return (
    <AuditLogView
      queryKey={rentalQueryKeys.propertyLogs(property.id)}
      loadPage={(filter, before, signal) =>
        rentalApi.listPropertyLogs(property.id, filter, before, signal)
      }
    />
  )
}
