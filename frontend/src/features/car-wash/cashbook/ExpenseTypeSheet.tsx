import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { RequiredField } from '../../../shared/form/RequiredField'
import { showFieldErrorsInForm } from '../../../shared/form/showFieldErrorsInForm'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { Sheet } from '../../../shared/sheet/Sheet'
import { cashbookApi, expenseTypesQueryKey, type ExpenseTypeSummary } from './cashbookApi'

// ExpenseType.MaxNameLength ở máy chủ
const maxNameLength = 50

interface ExpenseTypeSheetProps {
  /** Trống là thêm mới. */
  type: ExpenseTypeSummary | null
  onSaved?: (expenseTypeId: number) => void
  onClose: () => void
}

/** Thêm, đổi tên loại chi (M14, M20; F52). */
export function ExpenseTypeSheet({ type, onSaved, onClose }: ExpenseTypeSheetProps) {
  const [name, setName] = useState(type?.name ?? '')
  const [nameError, setNameError] = useState<string>()
  const queryClient = useQueryClient()
  // Ghi cần máy chủ (bảng 4.10)
  const isOnline = useOnlineStatus()
  const save = useMutation({
    mutationFn: (trimmedName: string) =>
      type === null
        ? cashbookApi.createExpenseType(trimmedName)
        : cashbookApi.renameExpenseType(type.id, trimmedName),
    // Có thể máy chủ đã ghi loại này mà app không nhận được trả lời
    onError: () => queryClient.invalidateQueries({ queryKey: expenseTypesQueryKey }),
    onSuccess: async ({ id }) => {
      // Tải lại xong mới báo, để ô chọn ở M14 đã có loại vừa thêm
      await queryClient.invalidateQueries({ queryKey: expenseTypesQueryKey })
      onSaved?.(id)
      onClose()
    },
  })

  return (
    <Sheet title={type === null ? 'Thêm loại chi' : 'Sửa loại chi'} onClose={onClose}>
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          // Bảng này mở từ trong form M14: sự kiện của React đi lên form đó và lưu luôn phiếu chi
          event.stopPropagation()
          const trimmed = name.trim()
          if (trimmed === '') {
            showFieldErrorsInForm(event.currentTarget, () => {
              setNameError('Nhập tên loại chi')
            })
            return
          }
          setNameError(undefined)
          save.mutate(trimmed)
        }}
      >
        <RequiredField id="expense-type-name" label="Tên loại chi" error={nameError}>
          {(describedBy) => (
            <input
              id="expense-type-name"
              className="text-input"
              type="text"
              maxLength={maxNameLength}
              value={name}
              aria-required
              aria-invalid={nameError !== undefined}
              aria-describedby={describedBy}
              onChange={(event) => {
                setName(event.target.value)
              }}
            />
          )}
        </RequiredField>
        {save.error && (
          <p className="form-error" role="alert">
            {errorMessageOf(save.error)}
          </p>
        )}
        <OfflineSaveNote isOnline={isOnline} />
        <button
          type="submit"
          className="button-primary full-width"
          disabled={!isOnline || save.isPending}
        >
          {save.isPending ? 'Đang lưu...' : 'Lưu'}
        </button>
      </form>
    </Sheet>
  )
}
