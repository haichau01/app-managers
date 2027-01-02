import { useState } from 'react'
import { useNavigate } from 'react-router'
import { errorMessageOf } from '../../../../shared/api/errorMessages'
import { ConfirmCodeField } from '../../../../shared/ConfirmCodeField'
import { DeleteWithConfirm } from '../../../../shared/DeleteWithConfirm'
import type { NoticeState } from '../../../../shared/useNoticeFromPreviousPage'
import { salesApi, type OrderDetail } from '../salesApi'
import { ordersPath } from '../salesPaths'
import { useRefreshSales } from './salesQueries'

interface DeleteInvoiceControlProps {
  order: OrderDetail
  invoiceCode: string
}

/** M09: chuyển hoá đơn vào Thùng rác (F54), chỉ cấp cao nhất và quản trị. */
export function DeleteInvoiceControl({ order, invoiceCode }: DeleteInvoiceControlProps) {
  const navigate = useNavigate()
  const refreshSales = useRefreshSales()
  const [confirmedCode, setConfirmedCode] = useState('')

  return (
    <DeleteWithConfirm
      buttonLabel="Xoá hoá đơn"
      question={
        <>
          Xoá <strong>{invoiceCode}</strong>? Doanh thu, mọi phiếu quỹ và công nợ của hoá đơn bị trừ
          ở đúng ngày đã ghi, hàng trở lại kho, không có phiếu hoàn tiền.{' '}
          {order.status === 'COMPLETED' && 'Trả lại tiền cho khách thì dùng Huỷ đơn. '}
          Khôi phục được trong 30 ngày ở Đơn hàng → Đã huỷ → Thùng rác.
        </>
      }
      confirmField={
        <ConfirmCodeField code={invoiceCode} value={confirmedCode} onChange={setConfirmedCode} />
      }
      remove={() => salesApi.deleteInvoice(order.id, confirmedCode)}
      errorMessageOf={errorMessageOf}
      onAsk={() => {
        setConfirmedCode('')
      }}
      onDeleted={async () => {
        // Chuyển trang trước: làm mới trước thì trang này hỏi lại hoá đơn vừa xoá
        await navigate(ordersPath, {
          state: { notice: `Đã chuyển ${invoiceCode} vào Thùng rác.` } satisfies NoticeState,
        })
        await refreshSales()
      }}
    />
  )
}
