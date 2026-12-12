import { useQuery } from '@tanstack/react-query'
import { useState, type ReactNode } from 'react'
import { Link, useSearchParams } from 'react-router'
import { formatDateTime } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useIsDesktop } from '../../../shared/useIsDesktop'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type BillListItem } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { StatusTag } from '../StatusTag'
import { rentalQueryKeys } from '../useRental'
import './billing.css'
import { formatPeriod, periodOrCurrent } from './billingPeriod'
import { BillView } from './BillView'
import { MonthPicker } from './MonthPicker'

const periodParam = 'period'

/** PM09: hoá đơn của một tháng. Đã thu, còn nợ và bộ lọc theo nợ có khi làm xong thu tiền. */
export function BillsPage() {
  const { property } = usePropertyScope()
  const isDesktop = useIsDesktop()
  const [notice] = useNoticeFromPreviousPage()
  const [searchParams, setSearchParams] = useSearchParams()
  const period = periodOrCurrent(searchParams.get(periodParam))
  const query = useQuery({
    queryKey: rentalQueryKeys.bills(property.id, period),
    queryFn: ({ signal }) => rentalApi.listBills(property.id, period, signal),
  })
  const activeBills = query.data?.filter(isActive)

  return (
    <div className="rental-page">
      <PropertyPageHeader
        title={isDesktop ? `Hoá đơn tháng ${formatPeriod(period)}` : 'Hoá đơn'}
        summary={
          isDesktop && activeBills
            ? `${String(activeBills.length)} hoá đơn · tổng ${formatMoney(totalOf(activeBills))}`
            : undefined
        }
        actions={
          <MonthPicker
            period={period}
            onChange={(chosen) => {
              setSearchParams({ [periodParam]: chosen })
            }}
          />
        }
      />
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(bills) =>
          bills.length === 0 ? (
            <NoBills period={period} />
          ) : (
            <BillList key={period} bills={bills} period={period} />
          )
        }
      </ScreenStateView>
    </div>
  )
}

function isActive(bill: BillListItem): boolean {
  return bill.status === 'ACTIVE'
}

function totalOf(bills: readonly BillListItem[]): number {
  return bills.reduce((total, bill) => total + bill.totalAmount, 0)
}

function NoBills({ period }: { period: string }) {
  const { property, canWrite } = usePropertyScope()
  return (
    <section className="rental-panel rental-page">
      <p>Tháng {formatPeriod(period)} chưa có hoá đơn nào.</p>
      {canWrite && (
        <Link
          className="button-primary rental-section-action"
          to={rentalPaths.meterSheet(property.id, period)}
        >
          Chốt chỉ số và tạo hoá đơn
        </Link>
      )}
    </section>
  )
}

function BillList({ bills, period }: { bills: readonly BillListItem[]; period: string }) {
  const isDesktop = useIsDesktop()
  const [isShowingCancelled, setIsShowingCancelled] = useState(false)
  const activeBills = bills.filter(isActive)
  const cancelledBills = bills.filter((bill) => !isActive(bill))
  const shownBills = isShowingCancelled ? cancelledBills : activeBills
  const filters = [
    { label: 'Đang tính', count: activeBills.length, isCancelled: false },
    { label: 'Đã huỷ', count: cancelledBills.length, isCancelled: true },
  ]
  const chips = cancelledBills.length > 0 && (
    <div className="filter-buttons rental-chips" role="group" aria-label="Lọc hoá đơn">
      {filters.map((filter) => (
        <button
          key={filter.label}
          type="button"
          className="filter-button"
          aria-pressed={filter.isCancelled === isShowingCancelled}
          onClick={() => {
            setIsShowingCancelled(filter.isCancelled)
          }}
        >
          {filter.label} {filter.count}
        </button>
      ))}
    </div>
  )

  return isDesktop ? (
    <WideBills bills={shownBills} chips={chips} />
  ) : (
    <NarrowBills bills={shownBills} activeBills={activeBills} period={period} chips={chips} />
  )
}

interface NarrowBillsProps {
  bills: readonly BillListItem[]
  activeBills: readonly BillListItem[]
  period: string
  chips: ReactNode
}

function NarrowBills({ bills, activeBills, period, chips }: NarrowBillsProps) {
  const { property } = usePropertyScope()
  const lastCreatedAt = activeBills
    .map((bill) => bill.createdAt)
    .sort()
    .at(-1)

  return (
    <>
      <section className="rental-panel bill-summary">
        <p className="note">Tổng hoá đơn</p>
        <p className="bill-summary-value">{formatMoney(totalOf(activeBills))}</p>
        <p className="note">{activeBills.length} hoá đơn</p>
      </section>
      {chips}
      {bills.length > 0 && (
        <ul className="rental-rows">
          {bills.map((bill) => (
            <li key={bill.id}>
              <Link className="rental-row bill-row" to={rentalPaths.bill(property.id, bill.id)}>
                <span className="room-code">
                  <span className="visually-hidden">Phòng </span>
                  {bill.roomCode}
                </span>
                <span className="rental-row-text">
                  <span>{bill.mainTenantName}</span>
                  <span className="note">{bill.code}</span>
                </span>
                <BillAmount bill={bill} />
              </Link>
            </li>
          ))}
        </ul>
      )}
      <section className="rental-panel bill-created">
        <p className="note">
          {lastCreatedAt === undefined
            ? `Tháng ${formatPeriod(period)} không còn hoá đơn nào đang tính.`
            : `Tạo gần nhất lúc ${formatDateTime(lastCreatedAt)}.`}
        </p>
        <Link className="room-link" to={rentalPaths.meterSheet(property.id, period)}>
          Xem chỉ số
        </Link>
      </section>
    </>
  )
}

function BillAmount({ bill }: { bill: BillListItem }) {
  return (
    <span className={`bill-row-amount ${isActive(bill) ? '' : 'bill-cancelled'}`}>
      {formatMoney(bill.totalAmount)}
    </span>
  )
}

/** Bảng bên trái, hoá đơn đang chọn bên phải (D09). */
function WideBills({ bills, chips }: { bills: readonly BillListItem[]; chips: ReactNode }) {
  const [chosenId, setChosenId] = useState<number | null>(null)
  const chosen = bills.find((bill) => bill.id === chosenId) ?? bills[0]

  return (
    <div className="bill-columns">
      <section className="rental-table-frame">
        {chips && <div className="bill-filters">{chips}</div>}
        {chosen === undefined ? (
          <p className="bill-filters">Không còn hoá đơn nào đang tính.</p>
        ) : (
          <table className="rental-table">
            <thead>
              <tr>
                <th scope="col">Phòng</th>
                <th scope="col">Khách</th>
                <th scope="col" className="rental-number-cell">
                  Tổng
                </th>
              </tr>
            </thead>
            <tbody>
              {bills.map((bill) => (
                <tr key={bill.id} className={bill === chosen ? 'bill-chosen' : undefined}>
                  <th scope="row">
                    <button
                      type="button"
                      className="bill-choose"
                      aria-pressed={bill === chosen}
                      onClick={() => {
                        setChosenId(bill.id)
                      }}
                    >
                      <span className="visually-hidden">Phòng </span>
                      {bill.roomCode}
                    </button>
                  </th>
                  <td>{bill.mainTenantName}</td>
                  <td className="rental-number-cell">
                    <BillAmount bill={bill} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>
      {chosen && <BillPanel billId={chosen.id} />}
    </div>
  )
}

function BillPanel({ billId }: { billId: number }) {
  const { property } = usePropertyScope()
  const id = String(billId)
  const query = useQuery({
    queryKey: rentalQueryKeys.bill(property.id, id),
    queryFn: ({ signal }) => rentalApi.getBill(property.id, id, signal),
  })

  return (
    <section className="rental-panel" aria-label="Chi tiết hoá đơn">
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(bill) => (
          <>
            <div className="bill-panel-header">
              <div>
                <h2>
                  {bill.code} · Phòng {bill.roomCode}
                </h2>
                <p className="note">{bill.mainTenantName}</p>
              </div>
              {!isActive(bill) && <StatusTag tone="idle">Đã huỷ</StatusTag>}
            </div>
            <BillView key={bill.id} bill={bill} />
          </>
        )}
      </ScreenStateView>
    </section>
  )
}
