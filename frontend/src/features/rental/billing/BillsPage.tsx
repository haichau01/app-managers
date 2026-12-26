import { useQuery } from '@tanstack/react-query'
import { useState, type ReactNode } from 'react'
import { Link, useSearchParams } from 'react-router'
import { formatDateTime } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { matchesSearch } from '../../../shared/format/search'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useIsDesktop } from '../../../shared/useIsDesktop'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type BillListItem } from '../rentalApi'
import { roomName } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import { RentalSearch } from '../RentalSearch'
import { StatusTag } from '../StatusTag'
import { rentalQueryKeys } from '../useRental'
import './billing.css'
import { BillDebtTag } from './BillDebtTag'
import { formatPeriod, periodOrCurrent } from './billingPeriod'
import { BillView } from './BillView'
import { MonthPicker } from './MonthPicker'

const periodParam = 'period'

/** PM09: hoá đơn của một tháng, đã thu và còn nợ, lọc theo nợ (PF06). */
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
            ? `${String(activeBills.length)} hoá đơn · tổng ${formatMoney(totalOf(activeBills))} · còn nợ ${formatMoney(debtOf(activeBills))}`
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

function debtOf(bills: readonly BillListItem[]): number {
  return bills.reduce((total, bill) => total + bill.debtAmount, 0)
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
  const [chosenLabel, setChosenLabel] = useState('Tất cả')
  const [search, setSearch] = useState('')
  // null là chưa chọn hoặc vừa đổi bộ lọc: lấy hoá đơn đầu danh sách
  const [chosenId, setChosenId] = useState<number | null>(null)
  const activeBills = bills.filter(isActive)
  const cancelledBills = bills.filter((bill) => !isActive(bill))
  const filters = [
    { label: 'Tất cả', bills: activeBills },
    { label: 'Còn nợ', bills: activeBills.filter((bill) => bill.debtAmount > 0) },
    { label: 'Đã thu đủ', bills: activeBills.filter((bill) => bill.debtAmount === 0) },
    ...(cancelledBills.length > 0 ? [{ label: 'Đã huỷ', bills: cancelledBills }] : []),
  ]
  const chosenBills = filters.find((filter) => filter.label === chosenLabel)?.bills ?? activeBills
  const shownBills = chosenBills.filter((bill) =>
    matchesSearch(search, bill.roomCode, bill.mainTenantName, bill.code),
  )
  // Vừa thu đủ hay huỷ thì hoá đơn ra khỏi bộ lọc, nhưng khung phải vẫn giữ: nhảy sang phòng khác dễ thu nhầm
  const chosen = bills.find((bill) => bill.id === chosenId) ?? shownBills[0]
  if (chosen !== undefined && chosen.id !== chosenId) {
    setChosenId(chosen.id)
  }
  const filterControls = (
    <>
      <RentalSearch
        label="Phòng, tên khách, mã hoá đơn"
        value={search}
        onChange={(typed) => {
          setSearch(typed)
          setChosenId(null)
        }}
      />
      <div className="filter-buttons rental-chips" role="group" aria-label="Lọc hoá đơn">
        {filters.map((filter) => (
          <button
            key={filter.label}
            type="button"
            className="filter-button"
            aria-pressed={filter.label === chosenLabel}
            onClick={() => {
              setChosenLabel(filter.label)
              setChosenId(null)
            }}
          >
            {filter.label} {filter.bills.length}
          </button>
        ))}
      </div>
    </>
  )

  return isDesktop ? (
    <WideBills
      bills={shownBills}
      chosen={chosen}
      onChoose={setChosenId}
      filterControls={filterControls}
    />
  ) : (
    <NarrowBills
      bills={shownBills}
      activeBills={activeBills}
      period={period}
      filterControls={filterControls}
    />
  )
}

interface NarrowBillsProps {
  bills: readonly BillListItem[]
  activeBills: readonly BillListItem[]
  period: string
  filterControls: ReactNode
}

function NarrowBills({ bills, activeBills, period, filterControls }: NarrowBillsProps) {
  const { property } = usePropertyScope()
  const debt = debtOf(activeBills)
  const lastCreatedAt = activeBills
    .map((bill) => bill.createdAt)
    .sort()
    .at(-1)

  return (
    <>
      <div className="bill-summaries">
        <section className="rental-panel bill-summary">
          <p className="note">Tổng hoá đơn</p>
          <p className="bill-summary-value">{formatMoney(totalOf(activeBills))}</p>
          <p className="note">{activeBills.length} hoá đơn</p>
        </section>
        <section className="rental-panel bill-summary">
          <p className="note">Còn nợ</p>
          <p className={`bill-summary-value ${debt > 0 ? 'bill-debt' : ''}`}>{formatMoney(debt)}</p>
          <p className="note">{activeBills.filter((bill) => bill.debtAmount > 0).length} hoá đơn</p>
        </section>
      </div>
      {filterControls}
      {bills.length === 0 ? (
        <p>Không có hoá đơn nào như đang lọc.</p>
      ) : (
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
                  <span className="note">{billNoteOf(bill)}</span>
                </span>
                <BillState bill={bill} />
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

function billNoteOf(bill: BillListItem): string {
  return isActive(bill)
    ? `Tổng ${formatMoney(bill.totalAmount)} · đã thu ${formatMoney(bill.paidAmount)}`
    : bill.code
}

/** Điều cần biết nhất của một hoá đơn: còn nợ bao nhiêu, đã thu đủ, hay đã huỷ. */
function BillState({ bill }: { bill: BillListItem }) {
  if (!isActive(bill)) {
    return <StatusTag tone="idle">Đã huỷ</StatusTag>
  }
  return bill.debtAmount > 0 ? (
    <span className="bill-row-amount bill-debt">
      <span className="visually-hidden">Còn nợ </span>
      {formatMoney(bill.debtAmount)}
    </span>
  ) : (
    <BillDebtTag debtAmount={0} />
  )
}

/** Bảng bên trái, hoá đơn đang chọn bên phải (D09). */
function WideBills({
  bills,
  chosen,
  onChoose,
  filterControls,
}: {
  bills: readonly BillListItem[]
  chosen: BillListItem | undefined
  onChoose: (billId: number) => void
  filterControls: ReactNode
}) {
  return (
    <div className="bill-columns">
      <section className="rental-table-frame">
        <div className="bill-filters">{filterControls}</div>
        {bills.length === 0 ? (
          <p className="bill-filters">Không có hoá đơn nào như đang lọc.</p>
        ) : (
          <table className="rental-table">
            <thead>
              <tr>
                <th scope="col">Phòng</th>
                <th scope="col">Khách</th>
                <th scope="col" className="rental-number-cell">
                  Tổng
                </th>
                <th scope="col" className="rental-number-cell">
                  Đã thu
                </th>
                <th scope="col" className="rental-number-cell">
                  Còn nợ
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
                        onChoose(bill.id)
                      }}
                    >
                      <span className="visually-hidden">Phòng </span>
                      {bill.roomCode}
                    </button>
                  </th>
                  <td>{bill.mainTenantName}</td>
                  <td className="rental-number-cell">
                    <span className={isActive(bill) ? undefined : 'bill-cancelled'}>
                      {formatMoney(bill.totalAmount)}
                    </span>
                  </td>
                  <td className="rental-number-cell">{formatMoney(bill.paidAmount)}</td>
                  <td className="rental-number-cell">
                    <BillState bill={bill} />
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
                  {bill.code} · {roomName(bill.roomCode)}
                </h2>
                <p className="note">{bill.mainTenantName}</p>
              </div>
              {isActive(bill) ? (
                <BillDebtTag debtAmount={bill.debtAmount} />
              ) : (
                <StatusTag tone="idle">Đã huỷ</StatusTag>
              )}
            </div>
            <BillView key={bill.id} bill={bill} />
          </>
        )}
      </ScreenStateView>
    </section>
  )
}
