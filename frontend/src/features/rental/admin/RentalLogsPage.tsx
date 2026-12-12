import { useState } from 'react'
import { useSession } from '../../auth/session'
import { AuditLogView } from '../../settings/audit-logs/AuditLogView'
import { rentalApi } from '../rentalApi'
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
      <div className="field rental-log-filter">
        <label className="field-label" htmlFor="rental-log-property">
          Khu
        </label>
        <select
          id="rental-log-property"
          className="text-input"
          value={propertyId}
          onChange={(event) => {
            setPropertyId(event.target.value)
          }}
        >
          <option value="">Mọi khu</option>
          {(properties.data ?? []).map((property) => (
            <option key={property.id} value={String(property.id)}>
              {property.name}
            </option>
          ))}
        </select>
      </div>
      <AuditLogView
        people={people}
        queryKey={rentalQueryKeys.allLogs(propertyId)}
        loadPage={(filter, before, signal) =>
          rentalApi.listAllLogs(propertyId, filter, before, signal)
        }
      />
    </>
  )
}
