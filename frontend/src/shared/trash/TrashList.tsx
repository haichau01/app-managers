import { trashKindLabels } from './trashKindLabels'
import { useState } from 'react'
import { errorMessageOf } from '../api/errorMessages'
import { ConfirmCodeField } from '../ConfirmCodeField'
import { DeleteWithConfirm } from '../DeleteWithConfirm'
import { formatDateTime } from '../format/dateTime'
import { ImpactSheet } from './ImpactSheet'
import './trash.css'
import type { TrashApi, TrashItem, TrashKind } from './trashApi'

interface TrashListProps {
  items: readonly TrashItem[]
  apiOf: (item: TrashItem) => TrashApi
  /** Xoá hẳn sớm: chỉ cấp cao nhất và quản trị (bảng 2.2). */
  canPurge: boolean
  onDone: (notice: string) => Promise<void>
}

/** Các mục đã xoá, lọc theo loại; khôi phục thì xem ảnh hưởng trước, xoá hẳn thì gõ lại tên (M28). */
export function TrashList({ items, apiOf, canPurge, onDone }: TrashListProps) {
  const [chosenKind, setChosenKind] = useState<TrashKind | null>(null)
  const kinds = [...new Set(items.map((item) => item.kind))]
  // Loại đang lọc vừa hết mục thì hiện lại tất cả, không để danh sách trống khó hiểu
  const activeKind = kinds.find((kind) => kind === chosenKind) ?? null
  const shown = items.filter((item) => activeKind === null || item.kind === activeKind)

  return (
    <>
      {kinds.length > 1 && (
        <div className="filter-buttons" role="group" aria-label="Lọc theo loại">
          {[null, ...kinds].map((kind) => (
            <button
              key={kind ?? 'ALL'}
              type="button"
              className="filter-button"
              aria-pressed={kind === activeKind}
              onClick={() => {
                setChosenKind(kind)
              }}
            >
              {kind === null ? 'Tất cả' : trashKindLabels[kind]}
            </button>
          ))}
        </div>
      )}
      <ul className="trash-list">
        {shown.map((item) => (
          <li key={`${String(item.propertyId)}-${String(item.id)}`}>
            <TrashCard item={item} api={apiOf(item)} canPurge={canPurge} onDone={onDone} />
          </li>
        ))}
      </ul>
    </>
  )
}

interface TrashCardProps {
  item: TrashItem
  api: TrashApi
  canPurge: boolean
  onDone: (notice: string) => Promise<void>
}

function TrashCard({ item, api, canPurge, onDone }: TrashCardProps) {
  const [isRestoring, setIsRestoring] = useState(false)
  const [confirmedName, setConfirmedName] = useState('')
  const label = `${trashKindLabels[item.kind]} ${item.name}`

  return (
    <article className="trash-card" aria-label={label}>
      <div>
        <p>
          <strong>{label}</strong>
          {item.propertyName !== null && ` · ${item.propertyName}`}
        </p>
        <p className="note">
          {item.deletedByName === null ? 'Xoá' : `${item.deletedByName} xoá`} lúc{' '}
          {formatDateTime(item.deletedAt)}. Khôi phục được đến{' '}
          {formatDateTime(item.restorableUntil)}, sau đó mất hẳn.
        </p>
      </div>
      <button
        type="button"
        className="button full-width"
        aria-label={`Khôi phục ${label}`}
        onClick={() => {
          setIsRestoring(true)
        }}
      >
        Khôi phục
      </button>
      {canPurge && (
        <DeleteWithConfirm
          buttonLabel="Xoá hẳn"
          question={
            <>
              Xoá hẳn <strong>{label}</strong> cùng mọi dữ liệu đã xoá theo? Không lấy lại được.
            </>
          }
          confirmField={
            <ConfirmCodeField code={item.name} value={confirmedName} onChange={setConfirmedName} />
          }
          remove={() => api.purge(item.id, confirmedName)}
          errorMessageOf={errorMessageOf}
          onAsk={() => {
            setConfirmedName('')
          }}
          onDeleted={() => onDone(`Đã xoá hẳn ${label}.`)}
        />
      )}
      {isRestoring && (
        <ImpactSheet
          title={`Khôi phục ${label}`}
          confirmLabel="Khôi phục"
          isRestoring
          loadImpact={(signal) => api.restoreImpact(item.id, signal)}
          confirm={(impact) => api.restore(item.id, impact.fingerprint)}
          onDone={async () => {
            setIsRestoring(false)
            await onDone(`Đã khôi phục ${label}.`)
          }}
          onClose={() => {
            setIsRestoring(false)
          }}
          note="Mục này và dữ liệu đi cùng trở lại như trước khi xoá."
        />
      )}
    </article>
  )
}
