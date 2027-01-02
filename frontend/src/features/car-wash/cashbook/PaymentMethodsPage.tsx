import { DeleteCarWashItem } from '../trash/DeleteCarWashItem'
import { useState } from 'react'
import { labelWhileSending } from '../../../shared/form/labelWhileSending'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { PageHeader } from '../../../shared/PageHeader'
import { combineScreenStates } from '../../../shared/screen-state/combineScreenStates'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { cashbookApi, type FundSummary, type PaymentMethodSummary } from './cashbookApi'
import { paymentMethodKindLabel } from './cashbookLabels'
import { PaymentMethodSheet } from './PaymentMethodSheet'
import { useCashbookAction, useFunds, usePaymentMethods } from './useCashbook'
import './cashbook.css'

/** M20, mục Hình thức thanh toán: tên, loại, tài khoản nhận tiền, thứ tự; thêm, sửa, ngừng dùng (F16). */
export function PaymentMethodsPage() {
  const methodsQuery = usePaymentMethods()
  const fundsQuery = useFunds()
  const state = combineScreenStates(
    queryScreenState(methodsQuery),
    queryScreenState(fundsQuery),
    (methods, funds) => ({ methods, funds }),
  )

  return (
    <div className="cashbook-settings list-page">
      <PageHeader title="Hình thức thanh toán" back={{ to: '..', label: 'Cài đặt' }} />
      <ScreenStateView
        state={state}
        emptyMessage=""
        onRetry={() => {
          void methodsQuery.refetch()
          void fundsQuery.refetch()
        }}
      >
        {({ methods, funds }) => <PaymentMethodList methods={methods} funds={funds} />}
      </ScreenStateView>
    </div>
  )
}

type EditingMethod =
  { readonly kind: 'new' } | { readonly kind: 'edit'; readonly method: PaymentMethodSummary }

function PaymentMethodList({
  methods,
  funds,
}: {
  methods: readonly PaymentMethodSummary[]
  funds: readonly FundSummary[]
}) {
  const [editing, setEditing] = useState<EditingMethod | null>(null)
  const action = useCashbookAction(
    (input: { method: PaymentMethodSummary; action: 'deactivate' | 'activate' }) =>
      cashbookApi.paymentMethodAction(input.method.id, input.action),
  )

  // Ghi cần máy chủ (bảng 4.10)
  const isOnline = useOnlineStatus()
  // Câu lỗi và chữ "Đang lưu..." hiện ở đúng dòng vừa bấm, không ở đầu danh sách (7.0)
  const isActingOn = (method: PaymentMethodSummary) => action.variables?.method.id === method.id

  return (
    <>
      <OfflineSaveNote isOnline={isOnline} />
      <ul className="card-rows">
        {methods.map((method) => (
          <li key={method.id} className="settings-row">
            <div className="settings-row-text">
              <span className="settings-row-name">{method.name}</span>
              <span className="note">
                {paymentMethodKindLabel(method.kind)} · {receivingFundLabel(method, funds)}
              </span>
              {!method.isActive && <span className="status-chip">Ngừng dùng</span>}
            </div>
            <div className="settings-row-actions">
              <button
                type="button"
                className="button"
                onClick={() => {
                  setEditing({ kind: 'edit', method })
                }}
              >
                Sửa
              </button>
              <button
                type="button"
                className="button"
                disabled={!isOnline || action.isPending}
                onClick={() => {
                  action.mutate({ method, action: method.isActive ? 'deactivate' : 'activate' })
                }}
              >
                {labelWhileSending(
                  action.isPending && isActingOn(method),
                  method.isActive ? 'Ngừng dùng' : 'Dùng lại',
                )}
              </button>
              <DeleteCarWashItem
                kind="PAYMENT_METHOD"
                entityId={method.id}
                label="Xoá"
                name={method.name}
                isInList
              />
            </div>
            {action.error && isActingOn(method) && (
              <p className="form-error" role="alert">
                {errorMessageOf(action.error)}
              </p>
            )}
          </li>
        ))}
      </ul>
      <button
        type="button"
        className="button-primary full-width list-page-action"
        onClick={() => {
          setEditing({ kind: 'new' })
        }}
      >
        + Thêm hình thức
      </button>
      {editing !== null && (
        <PaymentMethodSheet
          method={editing.kind === 'edit' ? editing.method : null}
          funds={funds}
          onClose={() => {
            setEditing(null)
          }}
        />
      )}
    </>
  )
}

// 9.3: tiền mặt vào quỹ tiền mặt; chuyển khoản vào tài khoản đã chọn, trống là tài khoản mặc định lúc thu
function receivingFundLabel(method: PaymentMethodSummary, funds: readonly FundSummary[]): string {
  if (method.kind === 'CASH') {
    return 'Vào quỹ tiền mặt'
  }
  const fund = funds.find((candidate) => candidate.id === method.defaultFundId)
  return fund ? `Vào ${fund.name}` : 'Vào tài khoản mặc định lúc thu'
}
