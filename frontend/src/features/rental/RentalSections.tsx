import type { ReactNode } from 'react'
import { NavLink } from 'react-router'

export interface RentalSection {
  readonly path: string
  readonly label: string
  /** Phần tên chỉ đủ chỗ ở máy tính, ví dụ "Cài đặt" + " khu". */
  readonly wideLabel?: string
  readonly icon: ReactNode
}

interface RentalSectionsProps {
  label: string
  header: ReactNode
  sections: readonly RentalSection[]
  /** Câu dặn dưới menu bên trái, chỉ có ở máy tính. */
  note: ReactNode
  children: ReactNode
}

/** Khung trang quản trị PM14, PM16: điện thoại là hàng mục dưới tiêu đề, máy tính là menu bên trái. */
export function RentalSections({ label, header, sections, note, children }: RentalSectionsProps) {
  return (
    <div className="rental-sections">
      <div className="rental-sections-side">
        {header}
        <nav aria-label={label}>
          <ul className="rental-section-links">
            {sections.map((section) => (
              <li key={section.path}>
                {/* Mỗi mục một đường dẫn riêng nên bấm lùi về đúng mục cũ */}
                <NavLink className="rental-section-link" to={section.path} end>
                  <span className="wide-only">{section.icon}</span>
                  <span>
                    {section.label}
                    {section.wideLabel && <span className="wide-only">{section.wideLabel}</span>}
                  </span>
                </NavLink>
              </li>
            ))}
          </ul>
        </nav>
        {note && <p className="note wide-only">{note}</p>}
      </div>
      <div className="rental-section">{children}</div>
    </div>
  )
}

/** Tên và tóm tắt của mục đang mở; điện thoại đã có hàng mục ở trên nên không lặp lại. */
export function SectionHeading({
  title,
  note,
  action,
}: {
  title: string
  note?: ReactNode
  /** Nút bên phải tên mục; điện thoại thì trang tự đặt nút ở cuối. */
  action?: ReactNode
}) {
  return (
    <div className="rental-section-heading wide-only">
      <div>
        <h2>{title}</h2>
        {note && <p className="note">{note}</p>}
      </div>
      {action}
    </div>
  )
}
