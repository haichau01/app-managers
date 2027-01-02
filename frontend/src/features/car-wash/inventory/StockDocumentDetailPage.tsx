import { useSession } from '../../auth/session'
import { canDeleteUsedItems } from '../../auth/userRole'
import { DeleteCarWashItem } from '../trash/DeleteCarWashItem'
import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { PageHeader } from '../../../shared/PageHeader'
import { formatDateTime } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { CancelReasonSheet } from '../../../shared/sheet/CancelReasonSheet'
import { fundEntryDetailPath } from '../cashbook/cashbookPaths'
import { formatStockQuantity } from '../common/stockQuantity'
import {
  stockDocumentsApi,
  type StockDocumentDetail,
  type StockDocumentKind,
  type StockDocumentLine,
} from './inventoryApi'
import { inventoryPath } from './inventoryPaths'
import { useRefreshInventory, useStockDocument } from './useInventory'
import './inventory.css'

const kindLabels: Record<StockDocumentKind, string> = {
  PURCHASE: 'Nhập hàng',
  STOCKTAKE: 'Kiểm kho',
  OPENING: 'Tồn ban đầu',
}

/** Chi tiết phiếu kho (M24). Chỉ phiếu nhập còn hiệu lực có Huỷ phiếu; kiểm kho sai thì lập phiếu mới. */
export function StockDocumentDetailPage() {
  const stockDocumentId = Number(useParams().stockDocumentId)
  const documentQuery = useStockDocument(stockDocumentId)
  return (
    <div className="inventory-page">
      {documentQuery.data === undefined && (
        <PageHeader back={{ to: inventoryPath, label: 'Tồn kho' }} />
      )}
      <ScreenStateView
        state={queryScreenState(documentQuery)}
        emptyMessage=""
        onRetry={() => {
          void documentQuery.refetch()
        }}
      >
        {(document) => <StockDocumentView document={document} />}
      </ScreenStateView>
    </div>
  )
}

function StockDocumentView({ document }: { document: StockDocumentDetail }) {
  const { user } = useSession()
  const [isCancelling, setIsCancelling] = useState(false)
  const isCancelled = document.status === 'CANCELLED'
  const isPurchase = document.kind === 'PURCHASE'
  return (
    <>
      <PageHeader title={`Phiếu ${document.code}`} back={{ to: inventoryPath, label: 'Tồn kho' }} />
      {isCancelled && (
        <p className="inventory-warning" role="status">
          Phiếu đã huỷ. Số lượng và giá của phiếu không còn tính vào kho.
        </p>
      )}
      <dl className="inventory-detail fact-rows">
        <DetailRow label="Loại" value={kindLabels[document.kind]} />
        {document.supplierName !== null && (
          <DetailRow label="Nhà cung cấp" value={document.supplierName} />
        )}
        {document.kind !== 'STOCKTAKE' && (
          <DetailRow label="Tổng" value={formatMoney(document.totalAmount)} />
        )}
        {document.fundName !== null && (
          <DetailRow label="Trả tiền từ quỹ" value={document.fundName} />
        )}
        {document.note !== null && <DetailRow label="Ghi chú" value={document.note} />}
        <DetailRow label="Thời gian" value={formatDateTime(document.createdAt)} />
        <DetailRow label="Người tạo" value={document.createdByName} />
        {isCancelled && (
          <>
            <DetailRow label="Người huỷ" value={cancelledByText(document)} />
            <DetailRow label="Lý do huỷ" value={document.cancelReason ?? ''} />
          </>
        )}
      </dl>
      <ul className="inventory-rows card-rows" aria-label="Các dòng hàng">
        {document.lines.map((line) => (
          <li key={line.productId} className="inventory-line">
            <LineView kind={document.kind} line={line} />
          </li>
        ))}
      </ul>
      {document.fundEntryId !== null && (
        <Link className="button full-width" to={fundEntryDetailPath(document.fundEntryId)}>
          Xem phiếu chi {document.fundEntryCode}
        </Link>
      )}
      {!isPurchase && <p className="note">Phiếu sai thì lập phiếu kiểm kho mới, không huỷ.</p>}
      {isPurchase && !isCancelled && (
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
      {canDeleteUsedItems(user.role) && (
        <DeleteCarWashItem
          kind="STOCK_DOCUMENT"
          entityId={document.id}
          label="Xoá phiếu"
          name={document.code}
          className="button button-danger full-width"
          nextPath={inventoryPath}
        />
      )}
      {isCancelling && (
        <CancelStockDocumentSheet
          document={document}
          onClose={() => {
            setIsCancelling(false)
          }}
        />
      )}
    </>
  )
}

function LineView({ kind, line }: { kind: StockDocumentKind; line: StockDocumentLine }) {
  return (
    <>
      <span className="inventory-row-name">
        {line.productCode} {line.productName}
      </span>
      {line.bookQuantity !== null && (
        <span>Tồn sổ {formatStockQuantity(line.bookQuantity, line.unit)}</span>
      )}
      <span>
        {kind === 'PURCHASE' ? 'Số lượng' : 'Số đếm'}{' '}
        {formatStockQuantity(line.quantity, line.unit)}
      </span>
      {kind !== 'STOCKTAKE' && (
        <span className="note">
          Giá {formatMoney(line.unitPrice)} · Thành tiền {formatMoney(line.lineAmount)}
        </span>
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

function cancelledByText(document: StockDocumentDetail): string {
  const at = document.cancelledAt === null ? '' : `, lúc ${formatDateTime(document.cancelledAt)}`
  return `${document.cancelledByName ?? ''}${at}`
}

/** Huỷ phiếu nhập: trừ lại kho, bỏ khỏi giá vốn, huỷ phiếu chi đi kèm (6.6 quy tắc 7). */
function CancelStockDocumentSheet({
  document,
  onClose,
}: {
  document: StockDocumentDetail
  onClose: () => void
}) {
  const refresh = useRefreshInventory()
  const cancel = useMutation({
    mutationFn: (trimmedReason: string) => stockDocumentsApi.cancel(document.id, trimmedReason),
    onSuccess: async () => {
      await refresh()
      onClose()
    },
  })

  return (
    <CancelReasonSheet
      title="Huỷ phiếu nhập"
      isPending={cancel.isPending}
      error={cancel.error}
      onConfirm={(reason) => {
        cancel.mutate(reason)
      }}
      onClose={onClose}
    >
      <p>
        Phiếu {document.code} sẽ bị huỷ: kho trừ lại số đã nhập, giá vốn tính lại như chưa nhập.
        {document.fundEntryCode !== null &&
          ` Phiếu chi ${document.fundEntryCode} cũng bị huỷ, tiền trả lại quỹ ở ngày của phiếu.`}{' '}
        Phiếu vẫn giữ lại để tra cứu.
      </p>
    </CancelReasonSheet>
  )
}
