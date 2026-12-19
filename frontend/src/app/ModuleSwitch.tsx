import { MenuDropdown } from './MenuDropdown'
import type { MenuItem } from './menus'

/** Nút chuyển giữa Rửa xe và Phòng trọ ở góc trái menu ngang (17.7): biểu tượng và tên phần đang mở, bấm ▾ để sang phần kia. */
export function ModuleSwitch({
  current,
  other,
}: {
  current: Pick<MenuItem, 'label' | 'icon'>
  other: MenuItem
}) {
  return (
    <MenuDropdown
      className="module-switch"
      label={
        <>
          <span className="module-switch-icon" aria-hidden="true">
            {current.icon}
          </span>
          <span className="module-switch-label">{current.label}</span>
        </>
      }
      accessibleName={`Đang ở phần ${current.label}. Đổi sang ${other.label}`}
      items={[other]}
    />
  )
}
