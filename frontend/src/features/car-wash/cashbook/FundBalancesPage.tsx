import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { BackLink } from '../../../shared/BackLink'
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
import type { CashbookBalances, FundBalanceSummary, FundScope, FundSummary } from './cashbookApi'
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
    <div className="cashbook-page">
      <BackLink to={`${cashbookPath}?${periodSearch(period)}`} label="Sổ quỹ" />
      <PageHeading title="Chi tiết quỹ" />
      <div className="cashbook-toolbar">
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
      <Link className="button full-width" to={fundsSettingsPath}>
        Thêm, sửa tài khoản
      </Link>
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
      <section className="cashbook-section" aria-label="Tổng quỹ">
        <h2 className="settings-group-title">Tổng quỹ</h2>
        <BalanceView balance={balances.total} />
      </section>
      <section className="cashbook-section" aria-label="Tiền mặt">
        <h2 className="settings-group-title">Tiền mặt</h2>
        <BalanceView balance={balances.cash} />
        {fundRows('CASH')}
      </section>
      <section className="cashbook-section" aria-label="Ngân hàng">
        <h2 className="settings-group-title">Ngân hàng</h2>
        <BalanceView balance={balances.bankAccounts} />
        {fundRows('BANK_ACCOUNT')}
      </section>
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
