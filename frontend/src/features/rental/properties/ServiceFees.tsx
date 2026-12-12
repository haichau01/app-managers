import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { rentalApi, type ServiceFee } from '../rentalApi'
import { serviceFeeBasisLabels } from '../rentalLabels'
import { StatusTag } from '../StatusTag'
import { rentalQueryKeys } from '../useRental'
import { usePropertyScope } from './usePropertyScope'
import { ServiceFeeSheet } from './ServiceFeeSheet'

/** Phí dịch vụ trong Cài đặt khu (PF02): rác, mạng, gửi xe... thu theo phòng, người hoặc xe. Lưu ngay từng phí. */
export function ServiceFees() {
  const { property, canWrite } = usePropertyScope()
  // 'new' là đang thêm; null là không mở bảng
  const [openFee, setOpenFee] = useState<ServiceFee | 'new' | null>(null)
  const query = useQuery({
    queryKey: rentalQueryKeys.serviceFees(property.id),
    queryFn: ({ signal }) => rentalApi.listServiceFees(property.id, signal),
  })

  return (
    <section className="rental-row-group rental-fees">
      <h2>Phí dịch vụ</h2>
      <ScreenStateView
        state={queryScreenState(query, (fees) => fees.length === 0)}
        emptyMessage="Khu chưa có phí dịch vụ nào"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(fees) => (
          <ul className="rental-rows">
            {fees.map((fee) => (
              <li key={fee.id}>
                <button
                  type="button"
                  className="rental-row setting-row"
                  onClick={() => {
                    setOpenFee(fee)
                  }}
                >
                  <span>
                    {fee.name} {!fee.isActive && <StatusTag tone="idle">Ngừng dùng</StatusTag>}
                  </span>
                  <span className="setting-value">
                    {formatMoney(fee.unitPrice)}/
                    {serviceFeeBasisLabels[fee.basis].toLocaleLowerCase('vi')}
                  </span>
                  <span className="rental-chevron narrow-only" aria-hidden="true">
                    ›
                  </span>
                  <span className="rental-edit-word wide-only">Sửa</span>
                </button>
              </li>
            ))}
          </ul>
        )}
      </ScreenStateView>
      {canWrite && (
        <button
          type="button"
          className="button rental-add"
          onClick={() => {
            setOpenFee('new')
          }}
        >
          + Thêm phí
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
    </section>
  )
}
