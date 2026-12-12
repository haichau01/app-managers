import { useSession } from '../features/auth/session'
import { canManageCarWash } from '../features/auth/userRole'
import { rentalPath } from '../features/rental/rentalPaths'
import { useRentalAccess } from '../features/rental/useRental'
import type { MenuItem } from './menus'
import { RentalIcon } from './navIcons'

/**
 * Mục sang phòng trọ: cấp cao nhất và chủ tiệm được giao khu (mục 17.7). Thu ngân không vào phòng trọ nên không hỏi máy
 * chủ; hỏi lỗi hay mất mạng thì không hiện, vì phòng trọ chỉ dùng khi có mạng.
 */
export function useRentalMenuItem(): MenuItem | null {
  const { user } = useSession()
  const { data: access } = useRentalAccess(canManageCarWash(user.role))
  const canOpenRental =
    access !== undefined && (access.isSuperAdmin || access.properties.length > 0)
  return canOpenRental ? { path: rentalPath, label: 'Phòng trọ', icon: <RentalIcon /> } : null
}
