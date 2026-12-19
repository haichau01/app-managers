import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { formatDecimal, formatMoney } from '../../../shared/format/money'
import { StrokeIcon } from '../../../shared/icons/StrokeIcon'
import { categoryLink, childCategoryLink } from './categoryLinks'
import type { CategoryRowsViewProps } from './categoryReportView'
import { ProfitNote, SortSelect } from './ReportParts'
import type { CategoryReportRow } from './reportsApi'
import { phoneSortOptions, sortedBy } from './reportSort'
import { ShareBar } from './RevenueShare'
import { shareLabel } from './shareLabel'

/** M15 trên điện thoại: mỗi danh mục một dòng gồm tên, SL, doanh thu, thanh tỷ trọng (1.40). */
export function CategoryList({ report, context, sort, onSort, rows }: CategoryRowsViewProps) {
  const nameOf = (row: CategoryReportRow) => row.name
  const figuresOf = (row: CategoryReportRow) => ({
    row,
    totalRevenue: report.netRevenue,
    showsProfit: context.showsProfit,
  })
  return (
    <section aria-label="Theo danh mục">
      <div className="report-list-tools">
        {rows.toggleAll && (
          <button type="button" className="link-button" onClick={rows.toggleAll.run}>
            {rows.toggleAll.label}
          </button>
        )}
        <SortSelect options={phoneSortOptions} current={sort} onSort={onSort} />
      </div>
      <ul className="card-rows">
        {sortedBy(report.rows, sort, nameOf).flatMap((row) => {
          const isOpen = rows.openIds.has(row.categoryId)
          const children = isOpen ? sortedBy(row.children, sort, nameOf) : []
          return [
            <li key={row.categoryId} className="report-row">
              <FigureRow {...figuresOf(row)} name={row.name} to={categoryLink(context, row)} />
              {row.children.length > 0 && (
                <button
                  type="button"
                  className="icon-button-plain report-row-toggle"
                  aria-expanded={isOpen}
                  aria-label={`${isOpen ? 'Thu gọn' : 'Mở'} danh mục con của ${row.name}`}
                  onClick={() => {
                    rows.onToggle(row.categoryId)
                  }}
                >
                  <StrokeIcon>
                    <path d="M6 9l6 6 6-6" />
                  </StrokeIcon>
                </button>
              )}
            </li>,
            ...children.map((child) => (
              <li
                key={`${String(row.categoryId)}-${child.isDirect ? 'direct' : String(child.categoryId)}`}
                className="report-row report-row-child"
              >
                {/* Bán trực tiếp ở cha không có màn riêng: M16 của cha đã gồm phần này */}
                <FigureRow
                  {...figuresOf(child)}
                  name={child.isDirect ? 'Trực tiếp' : child.name}
                  to={child.isDirect ? null : childCategoryLink(context, child, row)}
                />
              </li>
            )),
          ]
        })}
      </ul>
    </section>
  )
}

interface FigureRowProps {
  row: CategoryReportRow
  name: string
  /** null: dòng không bấm được. */
  to: string | null
  totalRevenue: number
  showsProfit: boolean
}

function FigureRow({ row, name, to, totalRevenue, showsProfit }: FigureRowProps) {
  return (
    <div className="report-row-text">
      <RowLine>
        {to === null ? (
          <span className="report-row-name">{name}</span>
        ) : (
          <Link className="report-row-name" to={to}>
            {name}
          </Link>
        )}
        <span className="amount">{formatMoney(row.netRevenue)}</span>
      </RowLine>
      <RowLine>
        <span className="note">SL {formatDecimal(row.quantity)}</span>
        <span className="note">{shareLabel(row.netRevenue, totalRevenue)}</span>
      </RowLine>
      {showsProfit && <ProfitNote figures={row} />}
      <ShareBar revenue={row.netRevenue} total={totalRevenue} />
    </div>
  )
}

function RowLine({ children }: { children: ReactNode }) {
  return <span className="report-row-line">{children}</span>
}
