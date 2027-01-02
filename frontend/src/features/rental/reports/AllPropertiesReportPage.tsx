import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { formatMoney } from '../../../shared/format/money'
import { matchesSearch } from '../../../shared/format/search'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useIsDesktop } from '../../../shared/useIsDesktop'
import { formatPeriod, periodOrCurrent } from '../billing/billingPeriod'
import { MonthPicker } from '../billing/MonthPicker'
import { rentalApi, type PropertyReport } from '../rentalApi'
import { PageHeader } from '../../../shared/PageHeader'
import { RentalSearch } from '../RentalSearch'
import { rentalPaths } from '../rentalPaths'
import { rentalQueryKeys } from '../useRental'
import { ExportExcelButton } from './ExportExcelButton'
import { totalOf } from './propertyTotals'
import './reports.css'
import { revenueItems } from './revenueItems'

const periodParam = 'period'

const columns: readonly { label: string; pick: (report: PropertyReport) => number }[] = [
  { label: 'Doanh thu', pick: (report) => report.revenue.total },
  { label: 'Đã thu', pick: (report) => report.receivedAmount },
  { label: 'Còn nợ', pick: (report) => report.debtAmount },
  { label: 'Chi phí', pick: (report) => report.expenseAmount },
  { label: 'Lợi nhuận', pick: (report) => report.profit },
  { label: 'Cọc đang giữ', pick: (report) => report.depositHeld },
]

/** PM13 của cấp cao nhất: từng khu và dòng tổng (PF07, PNT07). */
export function AllPropertiesReportPage() {
  const isDesktop = useIsDesktop()
  const [search, setSearch] = useState('')
  const [searchParams, setSearchParams] = useSearchParams()
  const period = periodOrCurrent(searchParams.get(periodParam))
  const query = useQuery({
    queryKey: rentalQueryKeys.allReports(period),
    queryFn: ({ signal }) => rentalApi.getAllPropertiesReport(period, signal),
  })

  return (
    <div className="rental-page">
      <PageHeader
        title={isDesktop ? 'Báo cáo tất cả nhà trọ' : 'Báo cáo'}
        back={{ to: rentalPaths.more, label: 'Thêm' }}
        note={isDesktop ? `Tháng ${formatPeriod(period)}` : 'Tất cả nhà trọ'}
        actions={
          <MonthPicker
            period={period}
            onChange={(chosen) => {
              setSearchParams({ [periodParam]: chosen })
            }}
          />
        }
      />
      <p className="note">
        Doanh thu và còn nợ theo tháng của hoá đơn, đã thu theo ngày thu tiền. Tiền cọc không tính
        doanh thu.
      </p>
      {query.data && query.data.properties.length > 0 && (
        <div className="rental-report-toolbar">
          <RentalSearch
            label="Tìm nhà trọ"
            className="list-search"
            value={search}
            onChange={setSearch}
          />
          <ExportExcelButton
            key={period}
            getFile={() => rentalApi.exportAllPropertiesReport(period)}
          />
        </div>
      )}
      <ScreenStateView
        state={queryScreenState(query, (data) => data.properties.length === 0)}
        emptyMessage="Chưa có nhà trọ nào"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {({ properties }) => {
          const shown = properties.filter((report) => matchesSearch(search, report.propertyName))
          if (shown.length === 0) {
            return <p>Không có nhà trọ nào khớp.</p>
          }
          return isDesktop ? (
            <>
              <PropertiesTable reports={shown} period={period} />
              <RevenueTable reports={shown} />
            </>
          ) : (
            <PropertyCards reports={shown} period={period} />
          )
        }}
      </ScreenStateView>
    </div>
  )
}

interface ReportsProps {
  reports: readonly PropertyReport[]
  period: string
}

function PropertyCards({ reports, period }: ReportsProps) {
  return (
    <>
      <ReportCard title={`Tổng ${String(reports.length)} nhà trọ`} reports={reports} />
      {reports.map((report) => (
        <ReportCard
          key={report.propertyId}
          title={report.propertyName}
          reports={[report]}
          link={report.isDeleted ? undefined : rentalPaths.report(report.propertyId, period)}
        />
      ))}
    </>
  )
}

interface ReportCardProps {
  title: string
  reports: readonly PropertyReport[]
  link?: string
}

function ReportCard({ title, reports, link }: ReportCardProps) {
  return (
    <section className="rental-panel report-lines">
      <h2>{title}</h2>
      <dl>
        {columns.map(({ label, pick }) => (
          <div key={label} className="report-line">
            <dt>{label}</dt>
            <dd>{formatMoney(totalOf(reports, pick))}</dd>
          </div>
        ))}
      </dl>
      {link !== undefined && (
        <Link className="button rental-section-action" to={link}>
          Xem báo cáo<span className="visually-hidden"> {title}</span>
        </Link>
      )}
    </section>
  )
}

function PropertiesTable({ reports, period }: ReportsProps) {
  return (
    <div className="rental-table-frame">
      <table className="rental-table">
        <thead>
          <tr>
            <th scope="col">Nhà trọ</th>
            {columns.map(({ label }) => (
              <th key={label} scope="col" className="rental-number-cell">
                {label}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {reports.map((report) => (
            <tr key={report.propertyId}>
              <th scope="row">
                {report.isDeleted ? (
                  report.propertyName
                ) : (
                  <Link
                    className="rental-table-link"
                    to={rentalPaths.report(report.propertyId, period)}
                  >
                    {report.propertyName}
                  </Link>
                )}
              </th>
              {columns.map(({ label, pick }) => (
                <td key={label} className="rental-number-cell">
                  {formatMoney(pick(report))}
                </td>
              ))}
            </tr>
          ))}
          <tr className="report-total-row">
            {/* Đang tìm thì chỉ cộng các nhà trọ đang hiện, nên ghi rõ số lượng */}
            <th scope="row">Tổng {reports.length} nhà trọ</th>
            {columns.map(({ label, pick }) => (
              <td key={label} className="rental-number-cell">
                {formatMoney(totalOf(reports, pick))}
              </td>
            ))}
          </tr>
        </tbody>
      </table>
    </div>
  )
}

function RevenueTable({ reports }: { reports: readonly PropertyReport[] }) {
  return (
    <div className="rental-table-frame">
      <table className="rental-table">
        <thead>
          <tr>
            <th scope="col">Doanh thu theo khoản</th>
            {reports.map((report) => (
              <th key={report.propertyId} scope="col" className="rental-number-cell">
                {report.propertyName}
              </th>
            ))}
            <th scope="col" className="rental-number-cell">
              Tổng
            </th>
          </tr>
        </thead>
        <tbody>
          {revenueItems.map(({ key, label }) => (
            <tr key={key}>
              <th scope="row">{label}</th>
              {reports.map((report) => (
                <td key={report.propertyId} className="rental-number-cell">
                  {formatMoney(report.revenue[key])}
                </td>
              ))}
              <td className="rental-number-cell">
                <strong>{formatMoney(totalOf(reports, (report) => report.revenue[key]))}</strong>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
