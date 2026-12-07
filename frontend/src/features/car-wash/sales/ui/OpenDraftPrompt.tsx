import { errorMessageForCode, errorMessageOf } from '../../../../shared/api/errorMessages'
import { ConfirmPanel } from '../../../../shared/ConfirmPanel'
import type { useOpenDraft } from './useOpenDraft'

/** Hỏi trước khi thay đơn đang nhập trên máy bằng đơn lưu tạm khác, và báo lỗi khi mở (M08, M09). */
export function OpenDraftPrompt({ openDraft }: { openDraft: ReturnType<typeof useOpenDraft> }) {
  return (
    <>
      {openDraft.orderIdToConfirm !== null && (
        <ConfirmPanel
          label="Mở đơn lưu tạm"
          question="Máy đang có đơn khác chưa xong. Mở đơn này thì đơn trên máy sẽ được thay."
        >
          <div className="confirm-actions">
            <button type="button" className="button" onClick={openDraft.cancel}>
              Ở lại
            </button>
            <button type="button" className="button" onClick={openDraft.confirm}>
              Mở đơn này
            </button>
          </div>
        </ConfirmPanel>
      )}
      {openDraft.error && (
        <p className="form-error" role="alert">
          {errorMessageOf(openDraft.error)}
        </p>
      )}
      {openDraft.isNoLongerDraft && (
        <p className="form-error" role="alert">
          {errorMessageForCode('ORDER_NOT_DRAFT')}
        </p>
      )}
    </>
  )
}
