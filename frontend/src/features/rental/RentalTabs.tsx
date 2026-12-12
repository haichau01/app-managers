import { NavLink } from 'react-router'

interface RentalTab {
  readonly path: string
  readonly label: string
}

/** Các mục của một trang quản trị; mỗi mục là một đường dẫn riêng nên bấm lùi về đúng mục cũ. */
export function RentalTabs({ label, tabs }: { label: string; tabs: readonly RentalTab[] }) {
  return (
    <nav aria-label={label}>
      <ul className="rental-tabs">
        {tabs.map((tab) => (
          <li key={tab.path}>
            <NavLink className="rental-tab" to={tab.path} end>
              {tab.label}
            </NavLink>
          </li>
        ))}
      </ul>
    </nav>
  )
}
