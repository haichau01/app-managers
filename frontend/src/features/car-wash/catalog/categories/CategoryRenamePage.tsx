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
import { categoriesApi, type CategorySummary } from './categoriesApi'
import { categoryFormError, emptyNameMessage, type CategoryField } from './categoryFormErrors'
import { CategoryNameField } from './CategoryNameField'
import {
  categoryNotFoundMessage,
  useCategoryFromRoute,
  useRefreshCategories,
} from './useCategories'

const fieldOrder: readonly CategoryField[] = ['name']

/** M10: đổi tên danh mục (F04). Báo cáo kỳ trước giữ tên lúc bán (NT10). */
export function CategoryRenamePage() {
  const { state, retry } = useCategoryFromRoute()

  return (
    <>
      <BackLink to=".." label="Danh mục" />
      <PageHeading title="Đổi tên danh mục" />
      <ScreenStateView state={state} emptyMessage={categoryNotFoundMessage} onRetry={retry}>
        {({ row }) => <RenameForm category={row.category} />}
      </ScreenStateView>
    </>
  )
}

function RenameForm({ category }: { category: CategorySummary }) {
  const navigate = useNavigate()
  const refreshCategories = useRefreshCategories()
  const [name, setName] = useState(category.name)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)
  const [formError, setFormError] = useState('')

  const isOnline = useOnlineStatus()
  const rename = useMutation({
    mutationFn: () => categoriesApi.rename(category.id, name),
    onSuccess: async () => {
      await refreshCategories()
      await navigate('..', {
        relative: 'path',
        state: { notice: 'Đã đổi tên danh mục.' } satisfies NoticeState,
      })
    },
    onError: (error) => {
      const { field, message } = categoryFormError(error)
      if (field) {
        showFieldErrors({ [field]: message })
        return
      }
      setFormError(message)
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError('')
    const errors = name.trim() === '' ? { name: emptyNameMessage } : {}
    showFieldErrors(errors)
    if (Object.keys(errors).length > 0) {
      return
    }
    rename.mutate()
  }

  return (
    <form className="form category-form" noValidate onSubmit={handleSubmit}>
      <CategoryNameField
        id="rename-category-name"
        value={name}
        error={fieldErrors.name}
        inputRef={inputRef('name')}
        onChange={setName}
      />
      <p className="note">Báo cáo các kỳ trước vẫn giữ tên cũ lúc bán.</p>
      <p className="form-error" role="alert">
        {formError}
      </p>
      <OfflineSaveNote isOnline={isOnline} />
      <button
        type="submit"
        className="button-primary full-width"
        disabled={!isOnline || rename.isPending}
      >
        {rename.isPending ? 'Đang lưu…' : 'Lưu tên mới'}
      </button>
    </form>
  )
}
