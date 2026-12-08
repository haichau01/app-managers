import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router'
import { BackLink } from '../../../../shared/BackLink'
import { OfflineSaveNote } from '../../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
import { PageHeading } from '../../../../shared/PageHeading'
import { useFieldErrors } from '../../../../shared/form/useFieldErrors'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import type { NoticeState } from '../../../../shared/useNoticeFromPreviousPage'
import { categoriesApi, type CategorySummary } from './categoriesApi'
import { categoryFormError, emptyNameMessage, type CategoryField } from './categoryFormErrors'
import { CategoryNameField } from './CategoryNameField'
import { parentChoices } from './categoryTree'
import { ParentCategoryField } from './ParentCategoryField'
import { useCategories, useRefreshCategories } from './useCategories'

const fieldOrder: readonly CategoryField[] = ['name', 'parentId']

/** M10: thêm danh mục (F03), chọn danh mục cha nếu là danh mục con (F39). Danh mục mới đứng cuối nhóm. */
export function CategoryCreatePage() {
  const query = useCategories()

  return (
    <>
      <BackLink to=".." label="Danh mục" />
      <PageHeading title="Thêm danh mục" />
      {/* Cần danh sách để chọn danh mục cha */}
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(categories) => <CategoryCreateForm categories={categories} />}
      </ScreenStateView>
    </>
  )
}

function CategoryCreateForm({ categories }: { categories: readonly CategorySummary[] }) {
  const navigate = useNavigate()
  const refreshCategories = useRefreshCategories()
  const [name, setName] = useState('')
  const [parentId, setParentId] = useState<number | null>(null)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)
  const [formError, setFormError] = useState('')

  const isOnline = useOnlineStatus()
  const create = useMutation({
    mutationFn: () => categoriesApi.create(name, parentId),
    onSuccess: async () => {
      await refreshCategories()
      // Về danh sách để thấy danh mục mới nằm đúng chỗ
      await navigate('..', {
        relative: 'path',
        state: { notice: `Đã thêm danh mục ${name.trim()}.` } satisfies NoticeState,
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
    create.mutate()
  }

  return (
    <form className="form category-form" noValidate onSubmit={handleSubmit}>
      <CategoryNameField
        id="new-category-name"
        value={name}
        error={fieldErrors.name}
        inputRef={inputRef('name')}
        onChange={setName}
      />
      <ParentCategoryField
        id="new-category-parent"
        choices={parentChoices(categories)}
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
        disabled={!isOnline || create.isPending}
      >
        {create.isPending ? 'Đang thêm…' : 'Thêm danh mục'}
      </button>
    </form>
  )
}
