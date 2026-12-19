import { useQuery } from '@tanstack/react-query'
import { Link, useSearchParams } from 'react-router'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useIsDesktop } from '../../../shared/useIsDesktop'
import { periodOrCurrent } from '../billing/billingPeriod'
import { MonthPicker } from '../billing/MonthPicker'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type PropertyReport } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { rentalQueryKeys, useRentalAccess } from '../useRental'
import { ExportExcelButton } from './ExportExcelButton'
import { Figure, Figures } from './Figures'
import './reports.css'
import { revenueItems, sharePercentOf } from './revenueItems'

const periodParam = 'period'

/** PM13: báo cáo một tháng của khu (PF07, PF17). */
export function PropertyReportPage() {
  const { property } = usePropertyScope()
  const isDesktop = useIsDesktop()
  const { data: access } = useRentalAccess()
  const [searchParams, setSearchParams] = useSearchParams()
  const period = periodOrCurrent(searchParams.get(periodParam))
  const query = useQuery({
    queryKey: rentalQueryKeys.report(property.id, period),
    queryFn: ({ signal }) => rentalApi.getReport(property.id, period, signal),
  })

  return (
    <div className="rental-page">
      <PropertyPageHeader
        title="Báo cáo"
        actions={
          <MonthPicker
            period={period}
            onChange={(chosen) => {
              setSearchParams({ [periodParam]: chosen })
            }}
          />
        }
      />
      <div className="rental-report-toolbar">
        <p className="note">
          Doanh thu theo tháng của hoá đơn, đã thu theo ngày thu tiền. Tiền cọc không tính doanh
          thu.
        </p>
        {access?.isSuperAdmin && (
          <Link className="button" to={rentalPaths.allReports(period)}>
            Báo cáo tất cả nhà trọ
          </Link>
        )}
        {query.data && (
          <ExportExcelButton
            key={period}
            getFile={() => rentalApi.exportReport(property.id, period)}
          />
        )}
      </div>
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(report) =>
          isDesktop ? <WideReport report={report} /> : <NarrowReport report={report} />
        }
      </ScreenStateView>
    </div>
  )
}

function NarrowReport({ report }: { report: PropertyReport }) {
  const total = report.revenue.total
  return (
    <>
      <section className="rental-panel report-lines">
        <h2>Doanh thu theo khoản</h2>
        <dl>
          {revenueItems.map((item) => (
            <div key={item.key} className="report-item">
              <dt>{item.label}</dt>
              <dd>{formatMoney(report.revenue[item.key])}</dd>
              <dd className="report-item-bar" aria-hidden="true">
                <ShareBar percent={sharePercentOf(report.revenue[item.key], total)} />
              </dd>
            </div>
          ))}
          <div className="report-line report-strong">
            <dt>Doanh thu</dt>
            <dd>{formatMoney(total)}</dd>
          </div>
        </dl>
      </section>
      <section className="rental-panel report-lines">
        <h2>Lợi nhuận và thu tiền</h2>
        <dl>
          {figuresOf(report).map(({ label, value, tone }) => (
            <div
              key={label}
              className={`report-line ${tone === undefined ? '' : `figure-${tone}`}`}
            >
              <dt>{label}</dt>
              <dd>{value}</dd>
            </div>
          ))}
        </dl>
      </section>
    </>
  )
}

function WideReport({ report }: { report: PropertyReport }) {
  const total = report.revenue.total
  return (
    <>
      <Figures label="Số của tháng">
        <Figure label="Doanh thu" value={formatMoney(total)} />
        {figuresOf(report).map((figure) => (
          <Figure key={figure.label} {...figure} />
        ))}
      </Figures>
      <div className="rental-table-frame">
        <table className="rental-table">
          <thead>
            <tr>
              <th scope="col">Doanh thu theo khoản</th>
              <th scope="col" className="rental-number-cell">
                Số tiền
              </th>
              <th scope="col">Tỉ lệ</th>
            </tr>
          </thead>
          <tbody>
            {revenueItems.map((item) => {
              const percent = sharePercentOf(report.revenue[item.key], total)
              return (
                <tr key={item.key}>
                  <th scope="row">{item.label}</th>
                  <td className="rental-number-cell">{formatMoney(report.revenue[item.key])}</td>
                  <td className="report-share-cell">
                    <div className="report-share">
                      <ShareBar percent={percent} />
                      <span className="note">{String(percent).replace('.', ',')}%</span>
                    </div>
                  </td>
                </tr>
              )
            })}
            <tr className="report-total-row">
              <th scope="row">Doanh thu</th>
              <td className="rental-number-cell">{formatMoney(total)}</td>
              <td />
            </tr>
          </tbody>
        </table>
      </div>
    </>
  )
}

/** Các số ngoài doanh thu, cùng thứ tự ở điện thoại và máy tính. */
function figuresOf(
  report: PropertyReport,
): readonly { label: string; value: string; tone?: 'good' | 'bad' }[] {
  return [
    { label: 'Chi phí (phiếu chi)', value: formatMoney(report.expenseAmount) },
    {
      label: 'Lợi nhuận',
      value: formatMoney(report.profit),
      tone: report.profit < 0 ? 'bad' : 'good',
    },
    { label: 'Đã thu trong tháng', value: formatMoney(report.receivedAmount) },
    {
      label: 'Còn nợ của hoá đơn tháng',
      value: formatMoney(report.debtAmount),
      tone: report.debtAmount > 0 ? 'bad' : undefined,
    },
    { label: 'Cọc đang giữ hiện nay', value: formatMoney(report.depositHeld) },
  ]
}

function ShareBar({ percent }: { percent: number }) {
  return (
    <span className="share-bar">
      <span style={{ width: `${String(percent)}%` }} />
    </span>
  )
}
