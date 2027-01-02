import { useSession } from '../../auth/session'
import { canDeleteUsedItems } from '../../auth/userRole'
import { DeleteCarWashItem } from '../trash/DeleteCarWashItem'
import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useLocation, useParams } from 'react-router'
import { PageHeader, type PageBack } from '../../../shared/PageHeader'
import { formatDateTime } from '../../../shared/format/dateTime'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { CancelReasonSheet } from '../../../shared/sheet/CancelReasonSheet'
import { orderDetailPath } from '../sales/salesPaths'
import { cashbookApi, type FundEntryDetail, type FundEntryKind } from './cashbookApi'
import { fundEntryKindLabel, signedAmount } from './cashbookLabels'
import { cashbookPath } from './cashbookPaths'
import { useFundEntry, useRefreshFundEntries } from './useCashbook'
import './cashbook.css'

/** Chi tiết phiếu quỹ (M12 → phiếu), chỉ chủ tiệm. Phiếu tạo tay có nút Huỷ phiếu (M14, F27). */
export function FundEntryDetailPage() {
  const fundEntryId = Number(useParams().fundEntryId)
  const entryQuery = useFundEntry(fundEntryId)
  const back = backOf(useLocation().state)
  return (
    <div className="cashbook-form-page">
      {entryQuery.data === undefined && <PageHeader back={back} />}
      <ScreenStateView
        state={queryScreenState(entryQuery)}
        emptyMessage=""
        onRetry={() => {
          void entryQuery.refetch()
        }}
      >
        {(entry) => <FundEntryView entry={entry} back={back} />}
      </ScreenStateView>
    </div>
  )
}

// Mở từ báo cáo khoản chi thì quay lại đúng báo cáo, đúng kỳ đang xem (M27)
function backOf(state: unknown): PageBack {
  const expenseReport = (state as { expenseReport?: string } | null)?.expenseReport
  return expenseReport === undefined
    ? { to: cashbookPath, label: 'Sổ quỹ' }
    : { to: expenseReport, label: 'Khoản chi' }
}

function FundEntryView({ entry, back }: { entry: FundEntryDetail; back: PageBack }) {
  const { user } = useSession()
  const [isCancelling, setIsCancelling] = useState(false)
  const isCancelled = entry.status === 'CANCELLED'
  return (
    <>
      <PageHeader title={`Phiếu ${entry.code}`} back={back} />
      {isCancelled && (
        <p className="cashbook-warning" role="status">
          Phiếu đã huỷ. Tiền của phiếu không còn tính vào quỹ.
        </p>
      )}
      <dl className="cashbook-detail fact-rows">
        <DetailRow label="Loại" value={fundEntryKindLabel(entry.kind)} />
        <DetailRow
          label="Số tiền"
          value={signedAmount(entry.direction, entry.amount)}
          valueClassName={entry.direction === 'OUT' ? 'negative-amount' : undefined}
        />
        <DetailRow label={entry.counterpartFundName ? 'Từ quỹ' : 'Quỹ'} value={fromFundOf(entry)} />
        {entry.counterpartFundName && <DetailRow label="Đến quỹ" value={toFundOf(entry)} />}
        {entry.kind === 'OTHER_OUT' && (
          <DetailRow label="Loại chi" value={entry.expenseTypeName ?? 'Chưa phân loại'} />
        )}
        {/* Để trống ghi chú thì nội dung là tên loại chi, không cần hiện lần nữa */}
        {entry.description !== entry.expenseTypeName && (
          <DetailRow
            label={entry.expenseTypeName === null ? 'Lý do' : 'Ghi chú'}
            value={entry.description}
          />
        )}
        <DetailRow label="Thời gian" value={formatDateTime(entry.occurredAt)} />
        <DetailRow label="Người tạo" value={entry.createdByName} />
        {/* Chỉ khác Thời gian khi phiếu ghi lùi ngày */}
        {formatDateTime(entry.createdAt) !== formatDateTime(entry.occurredAt) && (
          <DetailRow label="Ghi lúc" value={formatDateTime(entry.createdAt)} />
        )}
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
        <p className="note">Ghi sai thì huỷ phiếu này rồi tạo phiếu mới.</p>
      )}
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
      {entry.isManual && canDeleteUsedItems(user.role) && (
        <DeleteCarWashItem
          kind="FUND_ENTRY"
          entityId={entry.id}
          label="Xoá phiếu"
          name={entry.code}
          className="button button-danger full-width"
          nextPath={cashbookPath}
        />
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

function DetailRow({
  label,
  value,
  valueClassName,
}: {
  label: string
  value: string
  valueClassName?: string
}) {
  return (
    <div>
      <dt>{label}</dt>
      <dd className={valueClassName}>{value}</dd>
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
  const refresh = useRefreshFundEntries()
  const cancel = useMutation({
    mutationFn: (trimmedReason: string) => cashbookApi.cancelFundEntry(entry.id, trimmedReason),
    onSuccess: async () => {
      await refresh()
      onClose()
    },
  })

  return (
    <CancelReasonSheet
      title="Huỷ phiếu"
      isPending={cancel.isPending}
      error={cancel.error}
      onConfirm={(reason) => {
        cancel.mutate(reason)
      }}
      onClose={onClose}
    >
      <p>
        Phiếu {entry.code} sẽ bị huỷ và không còn tính vào quỹ ở ngày của phiếu. Phiếu vẫn giữ lại
        để tra cứu.
        {entry.kind === 'FUND_TRANSFER' && ' Chuyển quỹ huỷ cả hai đầu.'}
      </p>
    </CancelReasonSheet>
  )
}
