import { formatDecimal, formatMoney } from '../../../shared/format/money'
import type { OrderRequest } from '../sales/salesApi'
import { useSalesCatalog } from '../sales/ui/salesQueries'

/** Nút **Đơn** ở M25: các dòng của đơn. Tên sản phẩm lấy từ danh mục bán đã tải; đơn chỉ gửi mã sản phẩm. */
export function OfflineOrderLines({ order }: { order: OrderRequest }) {
  const catalog = useSalesCatalog().data
  return (
    <details className="sync-order-lines">
      <summary>Đơn</summary>
      <ul>
        {order.lines.map((line, index) => {
          const product = catalog?.products.find((candidate) => candidate.id === line.productId)
          return (
            // Dòng chưa lưu không có id; thứ tự dòng trong đơn không đổi nên dùng làm khoá được
            <li key={`${String(line.productId)}-${String(index)}`}>
              {product?.name ?? `Sản phẩm #${String(line.productId)}`} ·{' '}
              {formatDecimal(line.quantity)} × {formatMoney(line.unitPrice)}
              {line.note && <span className="note"> · {line.note}</span>}
            </li>
          )
        })}
      </ul>
    </details>
  )
}
