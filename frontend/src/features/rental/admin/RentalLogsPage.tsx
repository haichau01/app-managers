import { useState } from 'react'
import { useSession } from '../../auth/session'
import { rentalApi } from '../rentalApi'
import { RentalLogs } from '../RentalLogs'
import { SectionHeading } from '../RentalSections'
import { rentalQueryKeys, useManagers, useProperties } from '../useRental'

/** PM14, mục Nhật ký (PF14): nhật ký mọi khu, lọc theo khu, ngày và người. */
export function RentalLogsPage() {
  const { user } = useSession()
  const properties = useProperties()
  const managers = useManagers()
  const [propertyId, setPropertyId] = useState('')
  const people = [
    { id: user.userId, fullName: user.fullName },
    ...(managers.data ?? []).map((manager) => ({
      id: manager.userId,
      fullName: manager.fullName,
    })),
  ]

  return (
    <>
      <SectionHeading
        title="Nhật ký phòng trọ"
        note="Chỉ xem. Lưu riêng với nhật ký rửa xe; chủ tiệm rửa xe không thấy."
      />
      <RentalLogs
        people={people}
        filters={
          <div className="field">
            <label className="visually-hidden" htmlFor="rental-log-property">
              Nhà trọ
            </label>
            <select
              id="rental-log-property"
              className="text-input"
              value={propertyId}
              onChange={(event) => {
                setPropertyId(event.target.value)
              }}
            >
              <option value="">Mọi nhà trọ</option>
              {(properties.data ?? []).map((property) => (
                <option key={property.id} value={String(property.id)}>
                  {property.name}
                </option>
              ))}
            </select>
          </div>
        }
        queryKey={rentalQueryKeys.allLogs(propertyId)}
        loadPage={(filter, before, signal) =>
          rentalApi.listAllLogs(propertyId, filter, before, signal)
        }
      />
    </>
  )
}
