import { useState } from 'react'
import { labelWhileSending } from '../../../shared/form/labelWhileSending'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { BreadcrumbHeading } from '../../../shared/BreadcrumbHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { BankAccountSheet } from './BankAccountSheet'
import { cashbookApi, type FundSummary } from './cashbookApi'
import { maskedAccountNumber } from './cashbookLabels'
import { useCashbookAction, useFunds } from './useCashbook'
import './cashbook.css'

type FundAction = 'set-default' | 'deactivate' | 'activate'
type EditingAccount =
  { readonly kind: 'new' } | { readonly kind: 'edit'; readonly fund: FundSummary }

/**
 * M20, mục Tài khoản và quỹ: phần form của M13 ở giai đoạn 2 (F17). Số dư, giao dịch, số dư ban đầu có ở giai đoạn 3
 * cùng sổ quỹ.
 */
export function FundsPage() {
  const fundsQuery = useFunds()
  return (
    <div className="cashbook-settings">
      <BreadcrumbHeading to=".." parentLabel="Cài đặt" title="Tài khoản và quỹ" />
      <ScreenStateView
        state={queryScreenState(fundsQuery)}
        emptyMessage=""
        onRetry={() => {
          void fundsQuery.refetch()
        }}
      >
        {(funds) => <FundList funds={funds} />}
      </ScreenStateView>
    </div>
  )
}

function FundList({ funds }: { funds: readonly FundSummary[] }) {
  const [editing, setEditing] = useState<EditingAccount | null>(null)
  const action = useCashbookAction((input: { fund: FundSummary; action: FundAction }) =>
    cashbookApi.fundAction(input.fund.id, input.action),
  )
  // Quỹ không làm được khi ngoại tuyến (bảng 4.10)
  const isOnline = useOnlineStatus()
  // Câu lỗi và chữ "Đang lưu..." hiện ở đúng dòng vừa bấm, không ở đầu danh sách (7.0)
  const isActingOn = (fund: FundSummary) => action.variables?.fund.id === fund.id
  const cashFunds = funds.filter((fund) => fund.kind === 'CASH')
  const accounts = funds.filter((fund) => fund.kind === 'BANK_ACCOUNT')

  return (
    <>
      <OfflineSaveNote isOnline={isOnline} />
      <h2 className="settings-group-title">Tiền mặt</h2>
      <ul className="settings-rows">
        {cashFunds.map((fund) => (
          <li key={fund.id} className="settings-row">
            <span className="settings-row-name">{fund.name}</span>
          </li>
        ))}
      </ul>
      <h2 className="settings-group-title">Ngân hàng</h2>
      {accounts.length === 0 && <p className="note">Chưa có tài khoản nhận tiền.</p>}
      <ul className="settings-rows">
        {accounts.map((fund) => (
          <li key={fund.id} className="settings-row">
            <div className="settings-row-text">
              <span className="settings-row-name">{fund.name}</span>
              <span className="note">
                {[fund.bankName, maskedAccountNumber(fund.accountNumber)]
                  .filter(Boolean)
                  .join(' · ')}
              </span>
              {fund.isDefault && <span className="settings-label">Mặc định</span>}
              {!fund.isActive && <span className="settings-label">Ngừng dùng</span>}
            </div>
            <div className="settings-row-actions">
              <button
                type="button"
                className="button"
                onClick={() => {
                  setEditing({ kind: 'edit', fund })
                }}
              >
                Sửa
              </button>
              {fund.isActive && !fund.isDefault && (
                <button
                  type="button"
                  className="button"
                  disabled={!isOnline || action.isPending}
                  onClick={() => {
                    action.mutate({ fund, action: 'set-default' })
                  }}
                >
                  {labelWhileSending(
                    action.isPending &&
                      isActingOn(fund) &&
                      action.variables.action === 'set-default',
                    'Đặt mặc định',
                  )}
                </button>
              )}
              <button
                type="button"
                className="button"
                disabled={!isOnline || action.isPending}
                onClick={() => {
                  action.mutate({ fund, action: fund.isActive ? 'deactivate' : 'activate' })
                }}
              >
                {labelWhileSending(
                  action.isPending && isActingOn(fund) && action.variables.action !== 'set-default',
                  fund.isActive ? 'Ngừng dùng' : 'Dùng lại',
                )}
              </button>
            </div>
            {action.error && isActingOn(fund) && (
              <p className="form-error" role="alert">
                {errorMessageOf(action.error)}
              </p>
            )}
          </li>
        ))}
      </ul>
      <button
        type="button"
        className="button-primary full-width"
        onClick={() => {
          setEditing({ kind: 'new' })
        }}
      >
        + Thêm tài khoản
      </button>
      {editing !== null && (
        <BankAccountSheet
          account={editing.kind === 'edit' ? editing.fund : null}
          onClose={() => {
            setEditing(null)
          }}
        />
      )}
    </>
  )
}
