import { ForbiddenView } from '../../../shared/screen-state/ScreenStateView'
import { rentalApi } from '../rentalApi'
import { RentalLogs } from '../RentalLogs'
import { SectionHeading } from '../RentalSections'
import { rentalQueryKeys, useRentalAccess } from '../useRental'
import { usePropertyScope } from './usePropertyScope'

/** PM16, mục Nhật ký khu (PF14): chỉ việc của khu này, chỉ cấp cao nhất xem. */
export function PropertyLogsPage() {
  const { property } = usePropertyScope()
  const { data: access } = useRentalAccess()

  if (access?.isSuperAdmin === false) {
    return <ForbiddenView />
  }
  return (
    <>
      <SectionHeading title="Nhật ký nhà trọ" note="Chỉ xem, mới nhất trước." />
      <RentalLogs
        queryKey={rentalQueryKeys.propertyLogs(property.id)}
        loadPage={(filter, before, signal) =>
          rentalApi.listPropertyLogs(property.id, filter, before, signal)
        }
      />
    </>
  )
}
