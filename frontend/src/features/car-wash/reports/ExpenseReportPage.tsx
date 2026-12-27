import { useState } from 'react'
import { Link, useLocation } from 'react-router'
import { formatDateTime } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { StrokeIcon } from '../../../shared/icons/StrokeIcon'
import { backToMore } from '../../../shared/morePage'
import { PageHeader } from '../../../shared/PageHeader'
import { periodLabel, writePeriodParams, type Period } from '../../../shared/period/period'
import { PeriodPicker } from '../../../shared/period/PeriodPicker'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { fundEntryDetailPath } from '../cashbook/cashbookPaths'
import { ExportButton } from '../exports/ExportButton'
import { ReportNav, TotalTitle } from './ReportParts'
import type { ExpenseReport, ExpenseReportRow } from './reportsApi'
import { ShareBar } from './RevenueShare'
import { shareLabel } from './shareLabel'
import { useExpenseReport } from './useReports'
import { useReportContext } from './useReportContext'
import './reports.css'

/** M27: khoản chi theo loại (F53), chỉ chủ tiệm. Bấm một loại để mở các phiếu của loại đó. */
export function ExpenseReportPage() {
  const { context, today, changeParams } = useReportContext()
  const { period } = context
  const query = useExpenseReport(period)

  return (
    <div className="report-page">
      <PageHeader
        title="Báo cáo"
        back={backToMore}
        note={<span className="wide-only">Khoản chi</span>}
        actions={
          <ExportButton
            title="Báo cáo khoản chi"
            target={{ report: 'expenses', params: { from: period.from, to: period.to } }}
            filterLines={[periodLabel(period)]}
          />
        }
      />
      <div className="report-toolbar">
        <ReportNav view="EXPENSES" context={context} />
        <div className="report-period">
          <PeriodPicker
            period={period}
            today={today}
            onChange={(next) => {
              changeParams((params) => {
                writePeriodParams(params, next)
              })
            }}
          />
        </div>
      </div>
      <div className="report-main">
        <ScreenStateView
          state={queryScreenState(query, (report) => report.rows.length === 0)}
          emptyMessage="Không có khoản chi trong thời gian này"
          onRetry={() => {
            void query.refetch()
          }}
        >
          {(report) => (
            <>
              <ExpenseTotalCard report={report} period={period} />
              <ul className="card-rows">
                {report.rows.map((row) => (
                  <ExpenseRow
                    key={`${row.source}-${String(row.groupId)}`}
                    row={row}
                    total={report.totalAmount}
                  />
                ))}
              </ul>
            </>
          )}
        </ScreenStateView>
        <p className="note">
          Không gồm chuyển quỹ, hoàn tiền khách, phiếu đã huỷ và phiếu nhập không trả tiền từ quỹ.
        </p>
      </div>
    </div>
  )
}

function ExpenseTotalCard({ report, period }: { report: ExpenseReport; period: Period }) {
  return (
    <dl className="report-total-card">
      <div className="report-total-main">
        <dt>
          <TotalTitle label="Tổng chi" period={period} />
        </dt>
        <dd>{formatMoney(report.totalAmount)}</dd>
      </div>
      <div>
        <dt>Số loại</dt>
        <dd>{report.rows.length}</dd>
      </div>
    </dl>
  )
}

function ExpenseRow({ row, total }: { row: ExpenseReportRow; total: number }) {
  const [isOpen, setIsOpen] = useState(false)
  const { pathname, search } = useLocation()
  return (
    <li>
      <button
        type="button"
        className="report-expense-row"
        aria-expanded={isOpen}
        onClick={() => {
          setIsOpen(!isOpen)
        }}
      >
        <span className="report-row-text">
          <span className="report-row-line">
            <span className="report-row-name">{row.name}</span>
            <span className="amount">{formatMoney(row.amount)}</span>
          </span>
          <span className="report-row-line">
            <span className="note">{row.entries.length} phiếu</span>
            <span className="note">{shareLabel(row.amount, total)}</span>
          </span>
          <ShareBar revenue={row.amount} total={total} />
        </span>
        <StrokeIcon>
          <path d="M6 9l6 6 6-6" />
        </StrokeIcon>
      </button>
      {isOpen && (
        <ul className="report-expense-entries">
          {row.entries.map((entry) => (
            <li key={entry.fundEntryId}>
              <Link
                className="sold-item"
                to={fundEntryDetailPath(entry.fundEntryId)}
                state={{ expenseReport: pathname + search }}
              >
                <span className="report-row-line">
                  <span>{entry.description}</span>
                  <strong className="amount">{formatMoney(entry.amount)}</strong>
                </span>
                <span className="note">
                  <strong className="report-invoice-code">{entry.code}</strong> ·{' '}
                  {formatDateTime(entry.occurredAt)} · {entry.fundName}
                </span>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </li>
  )
}
