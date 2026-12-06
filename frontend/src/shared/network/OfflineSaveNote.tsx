/**
 * Câu ngắn dưới nút ghi khi mất mạng: thu nợ, quỹ, kho chỉ làm khi có mạng (bảng 4.10), nên nút mờ và báo lý do (7.0).
 * Không cho gửi khi đã biết mất mạng, để không hiện nhầm "Chưa rõ đã lưu chưa" cho yêu cầu chưa từng tới máy chủ.
 */
export function OfflineSaveNote({ isOnline }: { isOnline: boolean }) {
  if (isOnline) {
    return null
  }
  return <p className="note">Mất mạng: chưa lưu được. Có mạng lại thì bấm lại.</p>
}
