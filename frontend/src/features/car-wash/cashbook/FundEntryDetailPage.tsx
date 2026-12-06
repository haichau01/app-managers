import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { BackLink } from '../../../shared/BackLink'
import { formatDateTime } from '../../../shared/format/dateTime'
import { PageHeading } from '../../../shared/PageHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { Sheet } from '../../../shared/sheet/Sheet'
import { orderDetailPath } from '../sales/salesPaths'
import { cashbookApi, type FundEntryDetail, type FundEntryKind } from './cashbookApi'
import { fundEntryKindLabel, signedAmount } from './cashbookLabels'
import { cashbookPath } from './cashbookPaths'
import { useFundEntry, useRefreshFundEntries } from './useCashbook'
import './cashbook.css'

// CancelReasons.MaxLength ở máy chủ: lý do huỷ phiếu 1–200 ký tự
const maxCancelReasonLength = 200

/** Chi tiết phiếu quỹ (M12 → phiếu), chỉ chủ tiệm. Phiếu tạo tay có nút Huỷ phiếu (M14, F27). */
export function FundEntryDetailPage() {
  const fundEntryId = Number(useParams().fundEntryId)
  const entryQuery = useFundEntry(fundEntryId)
  return (
    <div className="cashbook-form-page">
      <BackLink to={cashbookPath} label="Sổ quỹ" />
      <ScreenStateView
        state={queryScreenState(entryQuery)}
        emptyMessage=""
        onRetry={() => {
          void entryQuery.refetch()
        }}
      >
        {(entry) => <FundEntryView entry={entry} />}
      </ScreenStateView>
    </div>
  )
}

function FundEntryView({ entry }: { entry: FundEntryDetail }) {
  const [isCancelling, setIsCancelling] = useState(false)
  const isCancelled = entry.status === 'CANCELLED'
  return (
    <>
      <PageHeading title={`Phiếu ${entry.code}`} />
      {isCancelled && (
        <p className="cashbook-warning" role="status">
          Phiếu đã huỷ. Tiền của phiếu không còn tính vào quỹ.
        </p>
      )}
      <dl className="cashbook-detail">
        <DetailRow label="Loại" value={fundEntryKindLabel(entry.kind)} />
        <DetailRow label="Số tiền" value={signedAmount(entry.direction, entry.amount)} />
        <DetailRow label={entry.counterpartFundName ? 'Từ quỹ' : 'Quỹ'} value={fromFundOf(entry)} />
        {entry.counterpartFundName && <DetailRow label="Đến quỹ" value={toFundOf(entry)} />}
        <DetailRow label="Lý do" value={entry.description} />
        <DetailRow label="Thời gian" value={formatDateTime(entry.occurredAt)} />
        <DetailRow
          label="Người tạo"
          value={`${entry.createdByName}, lúc ${formatDateTime(entry.createdAt)}`}
        />
        {isCancelled && (
          <>
            <DetailRow label="Người huỷ" value={cancelledByText(entry)} />
            <DetailRow label="Lý do huỷ" value={entry.cancelReason ?? ''} />
          </>
        )}
      </dl>
      {entry.orderId !== null && (
        <Link className="button full-width" to={orderDetailPath(entry.orderId)}>
          Xem hoá đơn {entry.invoiceCode}
        </Link>
      )}
      {!entry.isManual && <p className="note">{cancelHintOf(entry.kind)}</p>}
      {entry.isManual && !isCancelled && (
        <button
          type="button"
          className="button button-danger full-width"
          onClick={() => {
            setIsCancelling(true)
          }}
        >
          Huỷ phiếu
        </button>
      )}
      {isCancelling && (
        <CancelFundEntrySheet
          entry={entry}
          onClose={() => {
            setIsCancelling(false)
          }}
        />
      )}
    </>
  )
}

function DetailRow({ label, value }: { label: string; value: string }) {
  return (
    <div>
      <dt>{label}</dt>
      <dd>{value}</dd>
    </div>
  )
}

function cancelledByText(entry: FundEntryDetail): string {
  const at = entry.cancelledAt === null ? '' : `, lúc ${formatDateTime(entry.cancelledAt)}`
  return `${entry.cancelledByName ?? ''}${at}`
}

// Chuyển quỹ có hai dòng: dòng chi ở quỹ đi, dòng thu ở quỹ đến
function fromFundOf(entry: FundEntryDetail): string {
  return entry.direction === 'IN' && entry.counterpartFundName
    ? entry.counterpartFundName
    : entry.fundName
}

function toFundOf(entry: FundEntryDetail): string {
  return entry.direction === 'IN' ? entry.fundName : (entry.counterpartFundName ?? '')
}

/** Phiếu tự tạo không huỷ tay (M14): huỷ chứng từ gốc thì phiếu tự huỷ hoặc có phiếu hoàn. */
function cancelHintOf(kind: FundEntryKind): string {
  switch (kind) {
    case 'DEBT_COLLECTION':
      return 'Phiếu tự tạo từ thu nợ. Muốn huỷ, hãy huỷ phiếu thu nợ.'
    case 'STOCK_PURCHASE':
      return 'Phiếu tự tạo từ phiếu nhập hàng. Muốn huỷ, hãy huỷ phiếu nhập.'
    default:
      return 'Phiếu tự tạo từ hoá đơn. Muốn huỷ, hãy huỷ hoá đơn.'
  }
}

/** Huỷ phiếu kèm lý do; chuyển quỹ huỷ cả hai đầu, tiền bị loại ở ngày của phiếu (6.1 quy tắc 18). */
function CancelFundEntrySheet({ entry, onClose }: { entry: FundEntryDetail; onClose: () => void }) {
  const [reason, setReason] = useState('')
  const [reasonError, setReasonError] = useState('')
  const refresh = useRefreshFundEntries()
  const cancel = useMutation({
    mutationFn: (trimmedReason: string) => cashbookApi.cancelFundEntry(entry.id, trimmedReason),
    onSuccess: async () => {
      await refresh()
      onClose()
    },
  })

  return (
    <Sheet title="Huỷ phiếu" onClose={onClose}>
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          const trimmed = reason.trim()
          if (trimmed === '') {
            setReasonError('Nhập lý do huỷ')
            return
          }
          setReasonError('')
          cancel.mutate(trimmed)
        }}
      >
        <p>
          Phiếu {entry.code} sẽ bị huỷ và không còn tính vào quỹ ở ngày của phiếu. Phiếu vẫn giữ lại
          để tra cứu.
          {entry.kind === 'FUND_TRANSFER' && ' Chuyển quỹ huỷ cả hai đầu.'}
        </p>
        <div className="field">
          <label className="field-label" htmlFor="cancel-entry-reason">
            Lý do huỷ<span className="required-mark"> *</span>
          </label>
          <input
            id="cancel-entry-reason"
            className="text-input"
            type="text"
            maxLength={maxCancelReasonLength}
            value={reason}
            aria-invalid={reasonError !== ''}
            aria-describedby={reasonError === '' ? undefined : 'cancel-entry-reason-error'}
            onChange={(event) => {
              setReason(event.target.value)
            }}
          />
          {reasonError && (
            <p id="cancel-entry-reason-error" className="field-error">
              {reasonError}
            </p>
          )}
        </div>
        {cancel.error && (
          <p className="form-error" role="alert">
            {errorMessageOf(cancel.error)}
          </p>
        )}
        <div className="sheet-actions">
          <button type="button" className="button" onClick={onClose}>
            Ở lại
          </button>
          <button type="submit" className="button button-danger" disabled={cancel.isPending}>
            {cancel.isPending ? 'Đang huỷ...' : 'Xác nhận huỷ'}
          </button>
        </div>
      </form>
    </Sheet>
  )
}
