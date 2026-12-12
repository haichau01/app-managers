import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { rentalApi, type PropertySummary } from '../rentalApi'
import { useRefreshRental } from '../useRental'
import { StartMaintenanceSheet } from './StartMaintenanceSheet'

/** Nút bật, tắt bảo trì một khu (PF21). Bật thì hỏi lại, tắt thì làm ngay. */
export function MaintenanceControl({ property }: { property: PropertySummary }) {
  const refresh = useRefreshRental()
  const isOnline = useOnlineStatus()
  const [isStarting, setIsStarting] = useState(false)
  const end = useMutation({
    mutationFn: () => rentalApi.endMaintenance(property.id),
    onSuccess: refresh,
  })

  if (property.underMaintenanceSince !== null) {
    return (
      <>
        <button
          type="button"
          className="button button-warning"
          disabled={end.isPending || !isOnline}
          aria-label={`Tắt bảo trì ${property.name}`}
          onClick={() => {
            end.mutate()
          }}
        >
          {end.isPending ? 'Đang lưu...' : 'Tắt bảo trì'}
        </button>
        <p className="form-error" role="alert">
          {end.error && errorMessageOf(end.error)}
        </p>
      </>
    )
  }

  return (
    <>
      <button
        type="button"
        className="button button-plain"
        aria-label={`Bật bảo trì ${property.name}`}
        onClick={() => {
          setIsStarting(true)
        }}
      >
        Bật bảo trì
      </button>
      {isStarting && (
        <StartMaintenanceSheet
          property={property}
          onClose={() => {
            setIsStarting(false)
          }}
        />
      )}
    </>
  )
}
