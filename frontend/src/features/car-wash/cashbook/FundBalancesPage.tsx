import { useState, type ReactNode } from 'react'
import { Link, useSearchParams } from 'react-router'
import { formatDate, vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { PageHeading } from '../../../shared/PageHeading'
import { PeriodPicker } from '../../../shared/period/PeriodPicker'
import {
  periodFromParams,
  periodSearch,
  writePeriodParams,
  type Period,
} from '../../../shared/period/period'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type {
  BalanceSummary,
  CashbookBalances,
  FundBalanceSummary,
  FundScope,
  FundSummary,
} from './cashbookApi'
import { maskedAccountNumber } from './cashbookLabels'
import { cashbookParams, cashbookPath, fundsSettingsPath } from './cashbookPaths'
import { BalanceView } from './BalanceView'
import { OpeningBalanceSheet } from './OpeningBalanceSheet'
import { useBalances } from './useCashbook'
import { FundReportExportButton } from './FundReportExportButton'
import './cashbook.css'

/**
 * M13: số dư từng quỹ trong kỳ (F25), chỉ chủ tiệm. Bấm một quỹ mở giao dịch của quỹ đó ở M12. Thêm, sửa, ngừng dùng
 * tài khoản ở Cài đặt, mục Tài khoản và quỹ (đã làm ở giai đoạn 2), nên ở đây chỉ có liên kết sang.
 */
export function FundBalancesPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const today = vietnamDateOf(new Date())
  const period = periodFromParams(searchParams, today)
  const balancesQuery = useBalances(period.from, period.to)

  return (
    <div className="cashbook-page cashbook-funds-page">
      {/* Tiêu đề chỉ cho trình đọc màn hình; trang mở từ menu Sổ quỹ nên không cần nút quay lại */}
      <PageHeading title="Chi tiết quỹ" className="visually-hidden" />
      <div className="cashbook-toolbar cashbook-funds-toolbar">
        <PeriodPicker
          period={period}
          today={today}
          onChange={(next: Period) => {
            setSearchParams(
              (current) => {
                const params = new URLSearchParams(current)
                writePeriodParams(params, next)
                return params
              },
              { replace: true },
            )
          }}
        />
        <FundReportExportButton period={period} />
        <Link className="button cashbook-funds-accounts" to={fundsSettingsPath}>
          Thêm, sửa tài khoản
        </Link>
      </div>
      <ScreenStateView
        state={queryScreenState(balancesQuery)}
        emptyMessage=""
        onRetry={() => {
          void balancesQuery.refetch()
        }}
      >
        {(balances) => <FundBalanceList balances={balances} period={period} />}
      </ScreenStateView>
    </div>
  )
}

function FundBalanceList({ balances, period }: { balances: CashbookBalances; period: Period }) {
  const [editingFund, setEditingFund] = useState<FundSummary | null>(null)
  const fundRows = (kind: FundSummary['kind']) =>
    balances.funds
      .filter((item) => item.fund.kind === kind)
      .map((item) => (
        <FundRow
          key={item.fund.id}
          item={item}
          period={period}
          onEditOpening={() => {
            setEditingFund(item.fund)
          }}
        />
      ))

  return (
    <>
      {/* Máy tính: tiêu đề cột của bảng các quỹ (M13, mục Máy tính); điện thoại mỗi khung đã có chữ riêng */}
      <div className="cashbook-fund-head" aria-hidden="true">
        <span>Quỹ</span>
        <span className="cashbook-fund-head-amounts">
          <span>Đầu kỳ</span>
          <span>Tổng thu</span>
          <span>Tổng chi</span>
          <span>Cuối kỳ</span>
        </span>
      </div>
      <FundGroup title="Tổng quỹ" balance={balances.total} />
      <FundGroup title="Tiền mặt" balance={balances.cash} rows={fundRows('CASH')} />
      <FundGroup
        title="Ngân hàng"
        balance={balances.bankAccounts}
        rows={fundRows('BANK_ACCOUNT')}
      />
      {editingFund !== null && (
        <OpeningBalanceSheet
          fund={editingFund}
          onClose={() => {
            setEditingFund(null)
          }}
        />
      )}
    </>
  )
}

interface FundGroupProps {
  title: string
  balance: BalanceSummary
  rows?: ReactNode[]
}

/**
 * Một nhóm (Tổng quỹ, Tiền mặt, Ngân hàng): dòng tổng của nhóm rồi từng quỹ trong nhóm.
 * Nhóm chỉ có một quỹ thì bốn số của nhóm trùng của quỹ: chỉ giữ tên nhóm (C11 rà soát giao diện).
 */
function FundGroup({ title, balance, rows = [] }: FundGroupProps) {
  const hasOwnTotals = rows.length !== 1
  return (
    <section className="cashbook-section" aria-label={title}>
      <div className="cashbook-fund-group">
        <h2 className="settings-group-title">{title}</h2>
        {hasOwnTotals && <BalanceView balance={balance} />}
      </div>
      {rows}
    </section>
  )
}

interface FundRowProps {
  item: FundBalanceSummary
  period: Period
  onEditOpening: () => void
}

/** Một quỹ: tên, nhãn Mặc định, Ngừng dùng, 3 số cuối số tài khoản, bốn số của kỳ (M13). */
function FundRow({ item, period, onEditOpening }: FundRowProps) {
  const { fund, balance } = item
  const details = [fund.bankName, maskedAccountNumber(fund.accountNumber)].filter(Boolean)
  return (
    <div className="settings-row cashbook-fund">
      <div className="settings-row-text">
        <span className="settings-row-name">{fund.name}</span>
        {details.length > 0 && <span className="note">{details.join(' · ')}</span>}
        {fund.isDefault && <span className="settings-label">Mặc định</span>}
        {!fund.isActive && <span className="settings-label">Ngừng dùng</span>}
        <span className="note">
          Số dư ban đầu {formatMoney(fund.openingBalance)} từ ngày {formatDate(fund.startDate)}
        </span>
      </div>
      <BalanceView balance={balance} />
      <div className="settings-row-actions">
        <Link className="button" to={fundEntriesLink(fund, period)}>
          Xem giao dịch
        </Link>
        <button type="button" className="button" onClick={onEditOpening}>
          Sửa số dư ban đầu
        </button>
      </div>
    </div>
  )
}

function fundEntriesLink(fund: FundSummary, period: Period): string {
  const scope: FundScope = fund.kind === 'CASH' ? 'CASH' : 'BANK_ACCOUNTS'
  const params = new URLSearchParams(periodSearch(period))
  params.set(cashbookParams.scope, scope)
  params.set(cashbookParams.fundId, String(fund.id))
  return `${cashbookPath}?${params.toString()}`
}
