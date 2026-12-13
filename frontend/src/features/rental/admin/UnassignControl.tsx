import { useMutation } from '@tanstack/react-query'
import { useRef, useState } from 'react'
import { useNavigate } from 'react-router'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { ConfirmPanel } from '../../../shared/ConfirmPanel'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { rentalApi, type PropertyManager } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { useRefreshRental } from '../useRental'

/** Bỏ giao khu cho chủ tiệm (PF13), hỏi lại trước; phần rửa xe của người đó không đổi. */
export function UnassignControl({ owner }: { owner: PropertyManager }) {
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const isOnline = useOnlineStatus()
  const [isConfirming, setIsConfirming] = useState(false)
  const returnFocus = useRef(false)
  const unassign = useMutation({
    mutationFn: () => rentalApi.unassignOwner(owner.userId),
    onSuccess: async () => {
      // Về danh sách trước rồi mới tải lại: tải lại trước thì trang này nháy câu "Không tìm thấy người này"
      await navigate(rentalPaths.managers, {
        state: { notice: `Đã bỏ giao nhà trọ cho ${owner.fullName}.` } satisfies NoticeState,
      })
      await refresh()
    },
  })

  if (!isConfirming) {
    return (
      <button
        ref={(button) => {
          // Không bỏ nữa thì khung hỏi biến mất: focus về nút này, không rơi về đầu trang
          if (returnFocus.current) {
            returnFocus.current = false
            button?.focus()
          }
        }}
        type="button"
        className="button button-danger full-width"
        onClick={() => {
          setIsConfirming(true)
        }}
      >
        Bỏ giao nhà trọ
      </button>
    )
  }

  return (
    <ConfirmPanel
      label="Xác nhận bỏ giao nhà trọ"
      question={
        <>
          Bỏ giao {owner.propertyName} cho <strong>{owner.fullName}</strong>? Người này không vào
          được phòng trọ nữa; phần rửa xe không đổi.
        </>
      }
    >
      <div className="confirm-actions">
        <button
          type="button"
          className="button"
          disabled={unassign.isPending}
          onClick={() => {
            returnFocus.current = true
            setIsConfirming(false)
          }}
        >
          Giữ nguyên
        </button>
        <button
          type="button"
          className="button button-danger"
          disabled={unassign.isPending || !isOnline}
          onClick={() => {
            unassign.mutate()
          }}
        >
          {unassign.isPending ? 'Đang lưu...' : 'Xác nhận bỏ giao'}
        </button>
      </div>
      <p className="form-error" role="alert">
        {unassign.error && errorMessageOf(unassign.error)}
      </p>
    </ConfirmPanel>
  )
}
