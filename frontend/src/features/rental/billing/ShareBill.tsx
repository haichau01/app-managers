import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { saveDownloadedFile } from '../../../shared/api/saveDownloadedFile'
import { isTouchScreen } from '../../../shared/isTouchScreen'
import { shareText } from '../../../shared/shareText'
import { usePropertyScope } from '../properties/usePropertyScope'
import type { BillDetail } from '../rentalApi'
import { useFunds } from '../useRental'
import { createBillImage } from './billImage'
import { BillImagePreviewSheet } from './BillImagePreviewSheet'
import { billMessageOf } from './billMessage'

/**
 * Gửi hoá đơn cho khách qua Zalo (PF16): ảnh như hoá đơn giấy, hoặc chữ để khách chép được số tài khoản. Không ghi gì nên
 * khu đang bảo trì vẫn dùng được.
 */
export function ShareBill({ bill }: { bill: BillDetail }) {
  const { property } = usePropertyScope()
  const funds = useFunds(property.id)
  // Chờ có số tài khoản rồi mới cho bấm: điện thoại chỉ mở bảng chia sẻ ngay sau lúc bấm, không chờ tải thêm được
  const isReady = funds.data !== undefined
  const [isPreviewing, setIsPreviewing] = useState(false)
  const share = useMutation({
    mutationFn: async (format: 'IMAGE' | 'TEXT') => {
      const accounts = funds.data ?? []
      if (format === 'TEXT') {
        const outcome = await shareText(billMessageOf(bill, property.name, accounts))
        return outcome === 'COPIED' ? 'Đã chép nội dung hoá đơn. Mở Zalo rồi dán để gửi.' : ''
      }
      const blob = await createBillImage(bill, property.name, accounts)
      await saveDownloadedFile({ blob, fileName: `HoaDon_${bill.code}.png` })
      return isTouchScreen() ? '' : 'Đã tải ảnh hoá đơn về máy. Mở Zalo rồi gửi ảnh đó.'
    },
  })

  return (
    <div className="bill-share">
      <button
        type="button"
        className="button full-width"
        disabled={!isReady}
        onClick={() => {
          setIsPreviewing(true)
        }}
      >
        Xem trước ảnh hoá đơn
      </button>
      {isPreviewing && funds.data && (
        <BillImagePreviewSheet
          bill={bill}
          propertyName={property.name}
          funds={funds.data}
          onClose={() => {
            setIsPreviewing(false)
          }}
        />
      )}
      <div className="bill-actions">
        <button
          type="button"
          className="button"
          disabled={!isReady || share.isPending}
          onClick={() => {
            share.mutate('IMAGE')
          }}
        >
          Chia sẻ ảnh hoá đơn
        </button>
        <button
          type="button"
          className="button"
          disabled={!isReady || share.isPending}
          onClick={() => {
            share.mutate('TEXT')
          }}
        >
          Gửi bằng chữ
        </button>
      </div>
      {funds.isError && !isReady && (
        <p className="form-error" role="alert">
          Chưa tải được số tài khoản nên chưa chia sẻ được.{' '}
          <button
            type="button"
            className="button"
            onClick={() => {
              void funds.refetch()
            }}
          >
            Thử lại
          </button>
        </p>
      )}
      {share.isError && (
        <p className="form-error" role="alert">
          {share.variables === 'IMAGE'
            ? 'Máy không tạo được ảnh. Bấm Gửi bằng chữ.'
            : 'Máy không cho chép nội dung. Thử lại bằng điện thoại.'}
        </p>
      )}
      <p className="form-success" role="status">
        {share.data}
      </p>
    </div>
  )
}
