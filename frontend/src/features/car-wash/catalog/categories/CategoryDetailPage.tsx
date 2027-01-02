import { useMutation } from '@tanstack/react-query'
import { useEffect, useRef } from 'react'
import { PageHeader } from '../../../../shared/PageHeader'
import { Link, useNavigate } from 'react-router'
import { labelWhileSending } from '../../../../shared/form/labelWhileSending'
import { DeleteWithConfirm } from '../../../../shared/DeleteWithConfirm'
import { OfflineSaveNote } from '../../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
import { errorMessageOf } from '../../../../shared/api/errorMessages'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import {
  useNoticeFromPreviousPage,
  type NoticeState,
} from '../../../../shared/useNoticeFromPreviousPage'
import { categoriesApi } from './categoriesApi'
import { deleteErrorMessage } from './categoryFormErrors'
import { visibilityLabels, visibilityOf, type CategoryRow } from './categoryTree'
import {
  categoryNotFoundMessage,
  useCategoryFromRoute,
  useRefreshCategories,
} from './useCategories'

/** M10, menu ⋯ của một danh mục: Đổi tên, Chuyển danh mục cha, Ẩn/Hiện, Xoá, Lên trên, Xuống dưới (T32). */
export function CategoryDetailPage() {
  const { state, retry } = useCategoryFromRoute()

  return (
    <>
      {state.kind !== 'ready' && <PageHeader back={{ to: '..', label: 'Danh mục' }} />}
      <ScreenStateView state={state} emptyMessage={categoryNotFoundMessage} onRetry={retry}>
        {({ row }) => <CategoryDetail row={row} />}
      </ScreenStateView>
    </>
  )
}

function CategoryDetail({ row }: { row: CategoryRow }) {
  const { category } = row
  const navigate = useNavigate()
  const [notice, setNotice] = useNoticeFromPreviousPage()

  return (
    <div className="category-detail">
      <PageHeader
        title={category.name}
        back={{ to: '..', label: 'Danh mục' }}
        actionRow={
          <>
            <Link className="button-primary" to="rename">
              Đổi tên
            </Link>
            <SortControls row={row} onNotice={setNotice} />
            <VisibilityControl row={row} onNotice={setNotice} />
            <Link className="button" to="move">
              Chuyển danh mục cha
            </Link>
            {/* Nút chính ở đầu hàng, xoá ở cuối hàng và luôn hỏi lại (8.3) */}
            <DeleteWithConfirm
              buttonLabel="Xoá danh mục"
              question={
                <>
                  Xoá danh mục <strong>{category.name}</strong>? Không lấy lại được. Nếu chỉ muốn
                  danh mục không hiện ở màn bán hàng, hãy ẩn danh mục.
                </>
              }
              remove={() => categoriesApi.remove(category.id)}
              errorMessageOf={deleteErrorMessage}
              onAsk={() => {
                setNotice('')
              }}
              onDeleted={async () => {
                await navigate('..', {
                  relative: 'path',
                  state: { notice: `Đã xoá danh mục ${category.name}.` } satisfies NoticeState,
                })
              }}
            />
          </>
        }
      />
      {/* Luôn có trong trang và trống lúc mở, để trình đọc màn hình đọc câu báo mới */}
      <p className="form-success" role="status">
        {notice}
      </p>
      <dl className="category-facts">
        <dt>Danh mục cha</dt>
        <dd>{row.parent?.name ?? 'Không có, là danh mục cấp 1'}</dd>
        <dt>Hàng hoá đang bán</dt>
        <dd>{category.onSaleProductCount}</dd>
        <dt>Trạng thái</dt>
        <dd>{visibilityLabels[visibilityOf(row)]}</dd>
        <dt>Vị trí</dt>
        <dd>
          {row.position} / {row.groupSize}
        </dd>
      </dl>
    </div>
  )
}

type SortDirection = 'UP' | 'DOWN'

/** T32: Lên trên, Xuống dưới trong nhóm cùng cha. Ở đầu, cuối nhóm thì nút tương ứng mờ. */
function SortControls({ row, onNotice }: { row: CategoryRow; onNotice: (notice: string) => void }) {
  const refreshCategories = useRefreshCategories()
  const upButtonRef = useRef<HTMLButtonElement>(null)
  const downButtonRef = useRef<HTMLButtonElement>(null)
  const isFirst = row.position === 1
  const isLast = row.position === row.groupSize

  const move = useMutation({
    mutationFn: (direction: SortDirection) =>
      direction === 'UP'
        ? categoriesApi.moveUp(row.category.id)
        : categoriesApi.moveDown(row.category.id),
    onSuccess: async (_, direction) => {
      await refreshCategories()
      onNotice(direction === 'UP' ? 'Đã đưa lên trên.' : 'Đã đưa xuống dưới.')
    },
  })

  // Lên tới đầu (hay xuống tới cuối) thì nút vừa bấm mờ đi và mất focus; đưa focus sang nút còn lại
  useEffect(() => {
    if (isFirst && document.activeElement === document.body && move.variables === 'UP') {
      downButtonRef.current?.focus()
    }
    if (isLast && document.activeElement === document.body && move.variables === 'DOWN') {
      upButtonRef.current?.focus()
    }
  }, [isFirst, isLast, move.variables])

  const isOnline = useOnlineStatus()

  function moveTo(direction: SortDirection) {
    onNotice('')
    move.mutate(direction)
  }

  return (
    <div className="category-sort">
      <div className="category-sort-buttons">
        <button
          ref={upButtonRef}
          type="button"
          className="button"
          disabled={!isOnline || isFirst || move.isPending}
          onClick={() => {
            moveTo('UP')
          }}
        >
          {labelWhileSending(move.isPending && move.variables === 'UP', 'Lên trên')}
        </button>
        <button
          ref={downButtonRef}
          type="button"
          className="button"
          disabled={!isOnline || isLast || move.isPending}
          onClick={() => {
            moveTo('DOWN')
          }}
        >
          {labelWhileSending(move.isPending && move.variables === 'DOWN', 'Xuống dưới')}
        </button>
      </div>
      <OfflineSaveNote isOnline={isOnline} />
      <p className="form-error" role="alert">
        {move.isError ? errorMessageOf(move.error) : ''}
      </p>
    </div>
  )
}

/** Ẩn: không hiện ở màn bán hàng nhưng vẫn có trong báo cáo (F04). Ẩn cha thì con không hiện (T33). */
function VisibilityControl({
  row,
  onNotice,
}: {
  row: CategoryRow
  onNotice: (notice: string) => void
}) {
  const refreshCategories = useRefreshCategories()
  const { category } = row
  const isOnline = useOnlineStatus()

  const change = useMutation({
    mutationFn: () =>
      category.isHidden ? categoriesApi.show(category.id) : categoriesApi.hide(category.id),
    onSuccess: async () => {
      await refreshCategories()
      onNotice(category.isHidden ? 'Đã hiện danh mục.' : 'Đã ẩn danh mục.')
    },
  })

  return (
    <div className="category-visibility">
      <button
        type="button"
        className="button full-width"
        disabled={!isOnline || change.isPending}
        onClick={() => {
          onNotice('')
          change.mutate()
        }}
      >
        {labelWhileSending(change.isPending, category.isHidden ? 'Hiện danh mục' : 'Ẩn danh mục')}
      </button>
      <OfflineSaveNote isOnline={isOnline} />
      <p className="note">
        {row.parent === null
          ? 'Danh mục ẩn và các danh mục con không hiện ở màn bán hàng, vẫn có trong báo cáo.'
          : 'Danh mục ẩn không hiện ở màn bán hàng, vẫn có trong báo cáo.'}
      </p>
      <p className="form-error" role="alert">
        {change.isError ? errorMessageOf(change.error) : ''}
      </p>
    </div>
  )
}
