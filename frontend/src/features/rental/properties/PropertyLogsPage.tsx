import { rentalApi } from '../rentalApi'
import { RentalLogs } from '../RentalLogs'
import { SectionHeading } from '../RentalSections'
import { rentalQueryKeys } from '../useRental'
import { usePropertyScope } from './usePropertyScope'

/** PM16, mục Nhật ký khu (PF14): chỉ việc của khu này. */
export function PropertyLogsPage() {
  const { property } = usePropertyScope()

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
