import { useMutation, useQuery } from '@tanstack/react-query'
import { useState, type ReactNode } from 'react'
import { ApiError } from '../api/ApiError'
import { errorMessageOf } from '../api/errorMessages'
import { ConfirmCodeField } from '../ConfirmCodeField'
import { OfflineSaveNote } from '../network/OfflineSaveNote'
import { useOnlineStatus } from '../network/useOnlineStatus'
import { Sheet } from '../sheet/Sheet'
import { ImpactView } from './ImpactView'
import type { DeletionImpact } from './trashApi'

interface ImpactSheetProps {
  title: string
  /** Chữ trên nút xác nhận. */
  confirmLabel: string
  loadImpact: (signal: AbortSignal) => Promise<DeletionImpact>
  confirm: (impact: DeletionImpact, confirmedName: string) => Promise<void>
  onDone: () => Promise<void>
  onClose: () => void
  /** Câu cuối: khôi phục được tới khi nào, ở đâu. */
  note: ReactNode
  isRestoring?: boolean
}

/**
 * Bảng cảnh báo trước khi xoá, khôi phục (mục 4.12): máy chủ tính ảnh hưởng mỗi lần mở. Dữ liệu đổi trước khi xác nhận thì máy chủ
 * từ chối, bảng tự tính lại để xem số mới.
 */
export function ImpactSheet({
  title,
  confirmLabel,
  loadImpact,
  confirm,
  onDone,
  onClose,
  note,
  isRestoring = false,
}: ImpactSheetProps) {
  const isOnline = useOnlineStatus()
  const [confirmedName, setConfirmedName] = useState('')
  const query = useQuery({
    queryKey: ['deletion-impact', title],
    queryFn: ({ signal }) => loadImpact(signal),
    // Luôn tính lại: số cũ không được dùng để xác nhận
    gcTime: 0,
    staleTime: 0,
    retry: false,
  })
  const mutation = useMutation({
    mutationFn: (impact: DeletionImpact) => confirm(impact, confirmedName),
    onSuccess: onDone,
    onError: async (error) => {
      if (error instanceof ApiError && error.code === 'IMPACT_CHANGED') {
        await query.refetch()
      }
    },
  })
  const impact = query.data
  const mustTypeName = impact?.isUsed === true && !isRestoring

  return (
    <Sheet title={title} onClose={onClose}>
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          // Bảng vẽ qua portal nhưng sự kiện vẫn nổi tới form chứa nút xoá
          event.stopPropagation()
          if (impact !== undefined) {
            mutation.mutate(impact)
          }
        }}
      >
        {query.isPending && <p role="status">Đang tính ảnh hưởng…</p>}
        {query.error && (
          <p className="form-error" role="alert">
            {errorMessageOf(query.error)}
          </p>
        )}
        {impact !== undefined && (
          <>
            <ImpactView impact={impact} isRestoring={isRestoring} />
            <p className="note">{note}</p>
            {mustTypeName && (
              <ConfirmCodeField
                code={impact.name}
                value={confirmedName}
                onChange={setConfirmedName}
              />
            )}
          </>
        )}
        <OfflineSaveNote isOnline={isOnline} />
        {mutation.error && (
          <p className="form-error" role="alert">
            {errorMessageOf(mutation.error)}
          </p>
        )}
        <div className="sheet-actions">
          <button type="button" className="button" disabled={mutation.isPending} onClick={onClose}>
            {impact === undefined ? 'Đóng' : isRestoring ? 'Để sau' : 'Không xoá'}
          </button>
          {impact !== undefined && (
            <button
              type="submit"
              className={isRestoring ? 'button-primary' : 'button button-danger'}
              disabled={!isOnline || mutation.isPending || query.isFetching}
            >
              {mutation.isPending ? 'Đang lưu…' : confirmLabel}
            </button>
          )}
        </div>
      </form>
    </Sheet>
  )
}
