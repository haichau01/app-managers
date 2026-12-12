import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { formatDateTime } from '../../../shared/format/dateTime'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { rentalApi, type PropertySummary } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { useProperties, useRefreshRental } from '../useRental'
import { StartMaintenanceSheet } from './StartMaintenanceSheet'

/** PM14, mục Khu trọ: mọi khu, mở cài đặt, bật tắt bảo trì (PF01, PF21). */
export function PropertiesPage() {
  const query = useProperties()
  const [notice] = useNoticeFromPreviousPage()

  return (
    <div className="rental-page">
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(query, (properties) => properties.length === 0)}
        emptyMessage="Chưa có khu trọ nào"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(properties) => (
          <ul className="rental-cards">
            {properties.map((property) => (
              <li key={property.id}>
                <PropertyCard property={property} />
              </li>
            ))}
          </ul>
        )}
      </ScreenStateView>
      <Link className="button-primary full-width sticky-action" to="properties/new">
        Thêm khu
      </Link>
    </div>
  )
}

function PropertyCard({ property }: { property: PropertySummary }) {
  const refresh = useRefreshRental()
  const isOnline = useOnlineStatus()
  const [isStarting, setIsStarting] = useState(false)
  const end = useMutation({
    mutationFn: () => rentalApi.endMaintenance(property.id),
    onSuccess: refresh,
  })
  const isUnderMaintenance = property.underMaintenanceSince !== null

  return (
    <article className="rental-card" aria-label={property.name}>
      <span className="rental-card-header">
        <span className="rental-card-title">
          {property.name} ({property.code})
        </span>
        <span
          className={`rental-status rental-status-${isUnderMaintenance ? 'warning' : 'success'}`}
        >
          {isUnderMaintenance ? 'Đang bảo trì' : 'Đang hoạt động'}
        </span>
      </span>
      {property.address !== null && <p className="note">{property.address}</p>}
      <p className="note">
        {property.roomCount} phòng, {property.occupiedRoomCount} đang thuê
      </p>
      <p className="note">
        Người quản lý:{' '}
        {property.managerNames.length === 0 ? 'chưa có' : property.managerNames.join(', ')}
      </p>
      {property.underMaintenanceSince !== null && (
        <p className="note">Bảo trì từ {formatDateTime(property.underMaintenanceSince)}</p>
      )}
      <div className="rental-card-actions">
        <Link
          className="button"
          to={rentalPaths.propertySettings(property.id)}
          aria-label={`Cài đặt khu ${property.name}`}
        >
          Cài đặt khu
        </Link>
        {isUnderMaintenance ? (
          <button
            type="button"
            className="button"
            disabled={end.isPending || !isOnline}
            aria-label={`Tắt bảo trì ${property.name}`}
            onClick={() => {
              end.mutate()
            }}
          >
            {end.isPending ? 'Đang lưu...' : 'Tắt bảo trì'}
          </button>
        ) : (
          <button
            type="button"
            className="button"
            aria-label={`Bật bảo trì ${property.name}`}
            onClick={() => {
              setIsStarting(true)
            }}
          >
            Bật bảo trì
          </button>
        )}
      </div>
      <p className="form-error" role="alert">
        {end.error && errorMessageOf(end.error)}
      </p>
      {isStarting && (
        <StartMaintenanceSheet
          property={property}
          onClose={() => {
            setIsStarting(false)
          }}
        />
      )}
    </article>
  )
}
