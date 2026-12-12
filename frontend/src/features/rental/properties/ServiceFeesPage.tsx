import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { rentalApi, type ServiceFee } from '../rentalApi'
import { serviceFeeBasisLabels } from '../rentalLabels'
import { rentalQueryKeys } from '../useRental'
import { usePropertyScope } from './usePropertyScope'
import { ServiceFeeSheet } from './ServiceFeeSheet'

/** PM16, mục Phí dịch vụ (PF02): rác, mạng, gửi xe... thu theo phòng, người hoặc xe. */
export function ServiceFeesPage() {
  const { property, canWrite } = usePropertyScope()
  // 'new' là đang thêm; null là không mở bảng
  const [openFee, setOpenFee] = useState<ServiceFee | 'new' | null>(null)
  const query = useQuery({
    queryKey: rentalQueryKeys.serviceFees(property.id),
    queryFn: ({ signal }) => rentalApi.listServiceFees(property.id, signal),
  })

  return (
    <div className="rental-page">
      <ScreenStateView
        state={queryScreenState(query, (fees) => fees.length === 0)}
        emptyMessage="Khu chưa có phí dịch vụ nào"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(fees) => (
          <ul className="rental-cards">
            {fees.map((fee) => (
              <li key={fee.id}>
                <button
                  type="button"
                  className="rental-card"
                  onClick={() => {
                    setOpenFee(fee)
                  }}
                >
                  <span className="rental-card-header">
                    <span className="rental-card-title">{fee.name}</span>
                    {!fee.isActive && (
                      <span className="rental-status rental-status-danger">Ngừng dùng</span>
                    )}
                  </span>
                  <span className="note">
                    {formatMoney(fee.unitPrice)}/{serviceFeeBasisLabels[fee.basis].toLowerCase()}
                  </span>
                </button>
              </li>
            ))}
          </ul>
        )}
      </ScreenStateView>
      {canWrite && (
        <button
          type="button"
          className="button-primary full-width sticky-action"
          onClick={() => {
            setOpenFee('new')
          }}
        >
          Thêm phí dịch vụ
        </button>
      )}
      {openFee !== null && (
        <ServiceFeeSheet
          fee={openFee === 'new' ? undefined : openFee}
          onClose={() => {
            setOpenFee(null)
          }}
        />
      )}
    </div>
  )
}
