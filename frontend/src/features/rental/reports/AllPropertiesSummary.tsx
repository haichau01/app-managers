import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { rentalApi } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { rentalQueryKeys } from '../useRental'
import { totalOf } from './propertyTotals'

/** Dòng tổng các khu ở PM01, chỉ cấp cao nhất. */
export function AllPropertiesSummary({ period }: { period: string }) {
  const query = useQuery({
    queryKey: rentalQueryKeys.allReports(period),
    queryFn: ({ signal }) => rentalApi.getAllPropertiesReport(period, signal),
  })

  return (
    <section className="rental-section">
      <h2>Tất cả nhà trọ</h2>
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {({ properties }) => (
          <div className="rental-panel all-properties-summary">
            <p>
              {properties.length} nhà trọ: doanh thu{' '}
              <strong>{formatMoney(totalOf(properties, (row) => row.revenue.total))}</strong>, đã
              thu <strong>{formatMoney(totalOf(properties, (row) => row.receivedAmount))}</strong>,
              hoá đơn tháng còn nợ{' '}
              <strong>{formatMoney(totalOf(properties, (row) => row.debtAmount))}</strong>
            </p>
            <Link className="button" to={rentalPaths.allReports(period)}>
              Xem báo cáo
            </Link>
          </div>
        )}
      </ScreenStateView>
    </section>
  )
}
