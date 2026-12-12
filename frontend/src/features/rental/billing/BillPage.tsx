import { useQuery } from '@tanstack/react-query'
import { useParams } from 'react-router'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { rentalQueryKeys } from '../useRental'
import { formatPeriod } from './billingPeriod'
import { BillView } from './BillView'

/** PM10: chi tiết một hoá đơn. Thu tiền, số còn nợ và chia sẻ có ở các bước sau. */
export function BillPage() {
  const { property } = usePropertyScope()
  const { billId = '' } = useParams()
  const query = useQuery({
    queryKey: rentalQueryKeys.bill(property.id, billId),
    queryFn: ({ signal }) => rentalApi.getBill(property.id, billId, signal),
  })
  const bill = query.data

  return (
    <div className="rental-page">
      <PropertyPageHeader
        title={bill?.code}
        back={{ to: rentalPaths.bills(property.id, bill?.period), label: 'Hoá đơn' }}
        note={bill && `Phòng ${bill.roomCode} · Tháng ${formatPeriod(bill.period)}`}
      />
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(data) => (
          <div className="rental-form bill-page">
            <BillView bill={data} />
          </div>
        )}
      </ScreenStateView>
    </div>
  )
}
