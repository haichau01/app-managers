import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router'
import { BackLink } from '../../../../shared/BackLink'
import { OfflineSaveNote } from '../../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
import { PageHeading } from '../../../../shared/PageHeading'
import { useFieldErrors } from '../../../../shared/form/useFieldErrors'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import type { NoticeState } from '../../../../shared/useNoticeFromPreviousPage'
import { categoriesApi } from './categoriesApi'
import { categoryFormError, type CategoryField } from './categoryFormErrors'
import { parentChoices } from './categoryTree'
import { ParentCategoryField } from './ParentCategoryField'
import {
  categoryNotFoundMessage,
  useCategoryFromRoute,
  useRefreshCategories,
  type CategoryOnRoute,
} from './useCategories'

const fieldOrder: readonly CategoryField[] = ['parentId']

/** M10: chuyển thư mục cha (F39). Thư mục chuyển tới đứng cuối nhóm mới; báo cáo kỳ trước không đổi (NT15). */
export function CategoryMovePage() {
  const { state, retry } = useCategoryFromRoute()

  return (
    <>
      <BackLink to=".." label="Thư mục" />
      <PageHeading title="Chuyển thư mục cha" />
      <ScreenStateView state={state} emptyMessage={categoryNotFoundMessage} onRetry={retry}>
        {(categoryOnRoute) =>
          // M10: thư mục đang có con không đặt làm con của thư mục khác, nếu không con của nó thành cấp 3
          categoryOnRoute.row.childCount > 0 ? (
            <p className="note">
              Thư mục {categoryOnRoute.row.category.name} đang có thư mục con nên phải là thư mục
              cấp 1. Hãy chuyển các thư mục con đi trước.
            </p>
          ) : (
            <MoveForm categoryOnRoute={categoryOnRoute} />
          )
        }
      </ScreenStateView>
    </>
  )
}

function MoveForm({ categoryOnRoute }: { categoryOnRoute: CategoryOnRoute }) {
  const { row, categories } = categoryOnRoute
  const navigate = useNavigate()
  const refreshCategories = useRefreshCategories()
  const [parentId, setParentId] = useState(row.category.parentId)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)
  const [formError, setFormError] = useState('')

  const isOnline = useOnlineStatus()
  const move = useMutation({
    mutationFn: () => categoriesApi.move(row.category.id, parentId),
    onSuccess: async () => {
      await refreshCategories()
      await navigate('..', {
        relative: 'path',
        state: { notice: 'Đã chuyển thư mục.' } satisfies NoticeState,
      })
    },
    onError: (error) => {
      const { field, message } = categoryFormError(error)
      // Trùng tên ở nhóm mới cũng báo dưới ô thư mục cha: đó là ô vừa đổi
      if (field) {
        showFieldErrors({ parentId: message })
        return
      }
      setFormError(message)
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError('')
    showFieldErrors({})
    move.mutate()
  }

  return (
    <form className="form category-form" noValidate onSubmit={handleSubmit}>
      <p>
        Thư mục: <strong>{row.category.name}</strong>
      </p>
      <ParentCategoryField
        id="move-category-parent"
        choices={parentChoices(categories, row.category.id)}
        value={parentId}
        error={fieldErrors.parentId}
        inputRef={inputRef('parentId')}
        onChange={setParentId}
      />
      <p className="form-error" role="alert">
        {formError}
      </p>
      <OfflineSaveNote isOnline={isOnline} />
      <button
        type="submit"
        className="button-primary full-width"
        disabled={!isOnline || move.isPending}
      >
        {move.isPending ? 'Đang chuyển…' : 'Chuyển thư mục'}
      </button>
    </form>
  )
}
