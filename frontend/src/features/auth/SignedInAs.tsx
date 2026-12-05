import { useSession } from './session'

/** "Đang đăng nhập" kèm họ tên đầy đủ (mục 3.2): ở khung nút tài khoản và đầu trang "Thêm", "Tài khoản tôi". */
export function SignedInAs({ className }: { className: string }) {
  const { user } = useSession()

  return (
    <p className={className}>
      Đang đăng nhập
      <strong>{user.fullName}</strong>
    </p>
  )
}
