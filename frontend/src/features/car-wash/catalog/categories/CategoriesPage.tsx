import { Link, useSearchParams } from 'react-router'
import { BackLink } from '../../../../shared/BackLink'
import { PageHeading } from '../../../../shared/PageHeading'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import { useNoticeFromPreviousPage } from '../../../../shared/useNoticeFromPreviousPage'
import { newOrderPath, returnToParam } from '../../sales/salesPaths'
import { toCategoryRows, visibilityLabels, visibilityOf, type CategoryRow } from './categoryTree'
import { useCategories } from './useCategories'
import './categories.css'

/** M10: danh mục cấp 1, các con thụt vào ngay dưới; ⋯ mở các việc với danh mục đó. */
export function CategoriesPage() {
  const query = useCategories()
  const [notice] = useNoticeFromPreviousPage()
  const [searchParams] = useSearchParams()
  // M10: mở từ M03 thì có nút quay lại đơn đang nhập
  const opensFromOrder = searchParams.get(returnToParam) === newOrderPath

  return (
    <>
      {opensFromOrder && <BackLink to={newOrderPath} label="Đơn đang nhập" />}
      <PageHeading title="Danh mục" />
      {/* Luôn có trong trang và trống lúc mở, để trình đọc màn hình đọc câu báo mới */}
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(query, (categories) => categories.length === 0)}
        emptyMessage="Chưa có danh mục"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(categories) => (
          <ul className="category-list" aria-label="Danh sách danh mục">
            {toCategoryRows(categories).map((row) => (
              <CategoryListItem key={row.category.id} row={row} />
            ))}
          </ul>
        )}
      </ScreenStateView>
      {/* Nút chính cuối danh sách, cố định dưới màn trên điện thoại (8.3) */}
      <Link className="button-primary full-width sticky-action categories-add" to="new">
        Thêm danh mục
      </Link>
    </>
  )
}

function CategoryListItem({ row }: { row: CategoryRow }) {
  const { category } = row
  const visibility = visibilityOf(row)

  return (
    <li className={row.parent ? 'category-item category-child' : 'category-item'}>
      <div className="category-text">
        {/* M10: bấm dòng mở M11 lọc danh mục đó. M11 là mục cùng cấp với Danh mục trên menu */}
        <Link
          className="category-name"
          to={`../products?category=${String(category.id)}`}
          relative="path"
        >
          {category.name}
        </Link>
        <span className="note">{category.onSaleProductCount} hàng hoá đang bán</span>
        {visibility !== 'VISIBLE' && (
          <span className="category-hidden">{visibilityLabels[visibility]}</span>
        )}
      </div>
      <Link
        className="category-actions-link"
        to={String(category.id)}
        aria-label={`Việc với danh mục ${category.name}`}
      >
        <span aria-hidden="true">⋯</span>
      </Link>
    </li>
  )
}
