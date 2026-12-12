import type { ReactNode } from 'react'
import { useParams } from 'react-router'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import type { ScreenState } from '../../../shared/screen-state/ScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type { PropertyManager } from '../rentalApi'
import { RentalPageHeader } from '../RentalPageHeader'
import { rentalPaths } from '../rentalPaths'
import { useManagers } from '../useRental'

interface ManagerScreenProps {
  /** Tên trang con, ví dụ "Sửa"; bỏ trống ở trang chi tiết thì tiêu đề là họ tên. */
  title?: string
  children: (manager: PropertyManager) => ReactNode
}

/** Khung của mọi trang về một người được giao khu: lấy người theo đường dẫn từ danh sách, kèm tiêu đề. */
export function ManagerScreen({ title, children }: ManagerScreenProps) {
  const { userId } = useParams()
  const query = useManagers()
  const state = managerState(queryScreenState(query), userId)
  const fullName = state.kind === 'ready' ? state.data.fullName : undefined

  return (
    <>
      {title === undefined ? (
        <RentalPageHeader
          title={fullName}
          back={{ to: rentalPaths.managers, label: 'Quản lý nhà trọ' }}
        />
      ) : (
        <RentalPageHeader title={title} back={{ to: '..', label: fullName ?? 'Quản lý nhà trọ' }} />
      )}
      <ScreenStateView
        state={state}
        emptyMessage="Không tìm thấy người này"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {children}
      </ScreenStateView>
    </>
  )
}

function managerState(
  state: ScreenState<readonly PropertyManager[]>,
  userId: string | undefined,
): ScreenState<PropertyManager> {
  if (state.kind !== 'ready') {
    return state
  }
  const manager = state.data.find((candidate) => String(candidate.userId) === userId)
  return manager ? { ...state, data: manager } : { kind: 'empty' }
}
