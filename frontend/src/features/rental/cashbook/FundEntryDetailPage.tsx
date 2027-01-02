import { DeleteRentalItem } from '../DeleteRentalItem'
import { useMutation, useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { useParams } from 'react-router'
import { formatDateTime } from '../../../shared/format/dateTime'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { CancelReasonSheet } from '../../../shared/sheet/CancelReasonSheet'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type FundEntryDetail } from '../rentalApi'
import { fundEntryKindLabels, signedAmount } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import { rentalQueryKeys, useRefreshRental, useRentalAccess } from '../useRental'
import './cashbook.css'

/** Chi tiết một phiếu quỹ của khu và huỷ phiếu kèm lý do (PF22). */
export function FundEntryDetailPage() {
  const { property } = usePropertyScope()
  const { fundEntryId = '' } = useParams()
  const query = useQuery({
    queryKey: rentalQueryKeys.fundEntry(property.id, fundEntryId),
    queryFn: ({ signal }) => rentalApi.getFundEntry(property.id, fundEntryId, signal),
  })

  return (
    <>
      <PropertyPageHeader
        title={query.data && `Phiếu ${query.data.code}`}
        back={{ to: rentalPaths.cashbook(property.id), label: 'Sổ quỹ' }}
      />
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(entry) => (
          <div className="rental-panel rental-form rental-page">
            <FundEntryView entry={entry} />
          </div>
        )}
      </ScreenStateView>
    </>
  )
}

function FundEntryView({ entry }: { entry: FundEntryDetail }) {
  const { property, canWrite } = usePropertyScope()
  const { data: access } = useRentalAccess()
  const [isCancelling, setIsCancelling] = useState(false)
  const isCancelled = entry.status === 'CANCELLED'
  // Huỷ một đầu là huỷ cả phiếu của khu kia, nên chỉ cấp cao nhất làm (mục 17.2)
  const isForSuperAdminOnly = entry.isBetweenProperties && access?.isSuperAdmin !== true
  const isRentRefund = entry.kind === 'RENT_OUT'

  return (
    <>
      {isCancelled && (
        <p className="fund-warning" role="status">
          Phiếu đã huỷ. Tiền của phiếu không còn tính vào quỹ.
        </p>
      )}
      <dl className="fund-entry-facts fact-rows">
        {factsOf(entry).map(({ label, value }) => (
          <div key={label}>
            <dt>{label}</dt>
            <dd>{value}</dd>
          </div>
        ))}
      </dl>
      {!isCancelled && isForSuperAdminOnly && (
        <p className="note">Phiếu chuyển quỹ với nhà trọ khác, chỉ quản trị huỷ được.</p>
      )}
      {!isCancelled && isRentRefund && (
        <p className="note">
          Phiếu này đi cùng lần trả phòng. Muốn huỷ thì mở phòng và bấm Huỷ trả phòng.
        </p>
      )}
      {!isCancelled && !isForSuperAdminOnly && !isRentRefund && canWrite && (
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
      {access?.isSuperAdmin === true && !(isRentRefund && !isCancelled) && (
        <DeleteRentalItem
          kind="FUND_ENTRY"
          entityId={entry.id}
          label="Xoá phiếu"
          name={entry.code}
          nextPath={rentalPaths.cashbook(property.id)}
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

interface Fact {
  readonly label: string
  readonly value: string
}

function factsOf(entry: FundEntryDetail): readonly Fact[] {
  const facts: Fact[] = [
    { label: 'Loại', value: fundEntryKindLabels[entry.kind] },
    { label: 'Số tiền', value: signedAmount(entry.direction, entry.amount) },
    ...fundFactsOf(entry),
    { label: 'Lý do', value: entry.description },
    { label: 'Thời gian', value: formatDateTime(entry.occurredAt) },
    { label: 'Người tạo', value: entry.createdByName },
  ]
  // Chỉ khác Thời gian khi phiếu ghi lùi ngày
  if (formatDateTime(entry.createdAt) !== formatDateTime(entry.occurredAt)) {
    facts.push({ label: 'Ghi lúc', value: formatDateTime(entry.createdAt) })
  }
  if (entry.cancelledAt !== null) {
    facts.push(
      {
        label: 'Người huỷ',
        value: `${entry.cancelledByName ?? ''}, lúc ${formatDateTime(entry.cancelledAt)}`,
      },
      { label: 'Lý do huỷ', value: entry.cancelReason ?? '' },
    )
  }
  return facts
}

function fundFactsOf(entry: FundEntryDetail): readonly Fact[] {
  if (entry.kind !== 'FUND_TRANSFER') {
    return [{ label: 'Quỹ', value: entry.fundName }]
  }
  const otherSide = otherSideOf(entry)
  return entry.direction === 'OUT'
    ? [
        { label: 'Từ quỹ', value: entry.fundName },
        { label: 'Đến quỹ', value: otherSide },
      ]
    : [
        { label: 'Từ quỹ', value: otherSide },
        { label: 'Đến quỹ', value: entry.fundName },
      ]
}

function otherSideOf(entry: FundEntryDetail): string {
  if (!entry.isBetweenProperties) {
    return entry.counterpartFundName ?? ''
  }
  // Không phải cấp cao nhất thì máy chủ không gửi tên khu kia (mục 17.2)
  return entry.counterpartPropertyName === null
    ? 'Nhà trọ khác'
    : `${entry.counterpartFundName ?? ''}, ${entry.counterpartPropertyName} (${entry.counterpartCode ?? ''})`
}

function CancelFundEntrySheet({ entry, onClose }: { entry: FundEntryDetail; onClose: () => void }) {
  const { property } = usePropertyScope()
  const refresh = useRefreshRental()
  const cancel = useMutation({
    mutationFn: (reason: string) => rentalApi.cancelFundEntry(property.id, entry.id, reason),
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
        {entry.kind === 'RENT_IN' && ' Số nợ của khách tăng lại.'}
      </p>
    </CancelReasonSheet>
  )
}
