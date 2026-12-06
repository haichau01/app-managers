import { useMutation } from '@tanstack/react-query'
import { Link, useNavigate } from 'react-router'
import { errorMessageOf } from '../../../../shared/api/errorMessages'
import { OfflineSaveNote } from '../../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
import { isOutOfStock } from '../../common/stockQuantity'
import { newStockDocumentPath, stockMovementsPath } from '../../inventory/inventoryPaths'
import { productsApi, type ProductSummary } from './productsApi'
import { useRefreshProducts } from './useProducts'

/**
 * Theo dõi tồn kho (M11, F44): bật thì mở M24 nhập tồn ban đầu; chỉ tắt được khi tồn bằng 0.
 * Tắt rồi thì giá vốn lại do chủ tiệm tự nhập.
 */
export function StockTrackingControl({
  product,
  onNotice,
}: {
  product: ProductSummary
  onNotice: (notice: string) => void
}) {
  const navigate = useNavigate()
  const refreshProducts = useRefreshProducts()

  const isOnline = useOnlineStatus()
  const start = useMutation({
    mutationFn: () => productsApi.startStockTracking(product.id),
    onSuccess: async () => {
      await refreshProducts()
      await navigate(newStockDocumentPath('OPENING', product.id))
    },
  })
  const stop = useMutation({
    mutationFn: () => productsApi.stopStockTracking(product.id),
    onSuccess: async () => {
      await refreshProducts()
      onNotice('Đã tắt theo dõi tồn kho.')
    },
  })
  const error = start.error ?? stop.error

  if (!product.isStockTracked) {
    return (
      <div className="product-status-control">
        <button
          type="button"
          className="button full-width"
          disabled={!isOnline || start.isPending}
          onClick={() => {
            onNotice('')
            start.mutate()
          }}
        >
          {start.isPending ? 'Đang bật...' : 'Bật theo dõi tồn kho'}
        </button>
        <p className="note">Bật xong thì nhập số đếm thực tế làm tồn ban đầu.</p>
        <OfflineSaveNote isOnline={isOnline} />
        <p className="form-error" role="alert">
          {error ? errorMessageOf(error) : ''}
        </p>
      </div>
    )
  }

  // Tồn khác 0 (kể cả âm) thì chưa tắt được: kiểm kho về 0 trước
  const canStop = isOutOfStock(product.stockQuantity) && !product.stockQuantity.startsWith('-')
  return (
    <div className="product-status-control">
      <Link className="button full-width" to={stockMovementsPath(product.id)}>
        Lịch sử nhập xuất
      </Link>
      <button
        type="button"
        className="button full-width"
        disabled={!isOnline || !canStop || stop.isPending}
        onClick={() => {
          onNotice('')
          stop.mutate()
        }}
      >
        {stop.isPending ? 'Đang tắt...' : 'Tắt theo dõi tồn kho'}
      </button>
      {!canStop && <p className="note">Chỉ tắt được khi tồn bằng 0. Hãy kiểm kho về 0 trước.</p>}
      <OfflineSaveNote isOnline={isOnline} />
      <p className="form-error" role="alert">
        {error ? errorMessageOf(error) : ''}
      </p>
    </div>
  )
}
