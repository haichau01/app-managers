import { errorMessageForCode, errorMessageOf } from '../../../../shared/api/errorMessages'
import type { useOpenDraft } from './useOpenDraft'

/** Hỏi trước khi thay đơn đang nhập trên máy bằng đơn lưu tạm khác, và báo lỗi khi mở (M08, M09). */
export function OpenDraftPrompt({ openDraft }: { openDraft: ReturnType<typeof useOpenDraft> }) {
  return (
    <>
      {openDraft.orderIdToConfirm !== null && (
        <div className="confirm-panel" role="alertdialog" aria-label="Mở đơn lưu tạm">
          <p>Máy đang có đơn khác chưa xong. Mở đơn này thì đơn trên máy sẽ được thay.</p>
          <div className="confirm-actions">
            <button type="button" className="button" onClick={openDraft.cancel}>
              Ở lại
            </button>
            <button type="button" className="button-primary" onClick={openDraft.confirm}>
              Mở đơn này
            </button>
          </div>
        </div>
      )}
      {openDraft.error && <p className="form-error">{errorMessageOf(openDraft.error)}</p>}
      {openDraft.isNoLongerDraft && (
        <p className="form-error" role="alert">
          {errorMessageForCode('ORDER_NOT_DRAFT')}
        </p>
      )}
    </>
  )
}
