// Biểu tượng các mục Cài đặt; khung nét chung ở shared/icons
import { StrokeIcon } from '../../shared/icons/StrokeIcon'

export function ShopIcon() {
  return (
    <StrokeIcon>
      <path d="M4 10v10h16V10" />
      <path d="M3 10l2-6h14l2 6" />
      <path d="M10 20v-5h4v5" />
    </StrokeIcon>
  )
}

export function UsersIcon() {
  return (
    <StrokeIcon>
      <circle cx="9" cy="8" r="3.5" />
      <path d="M2.5 20c0-3.6 2.9-6 6.5-6s6.5 2.4 6.5 6" />
      <path d="M16 4.6a3.5 3.5 0 0 1 0 6.8" />
      <path d="M18 14.3c2.1.7 3.5 2.8 3.5 5.7" />
    </StrokeIcon>
  )
}

export function PaymentMethodsIcon() {
  return (
    <StrokeIcon>
      <rect x="2.5" y="5" width="19" height="14" rx="2" />
      <path d="M2.5 10h19" />
      <path d="M6.5 15h4" />
    </StrokeIcon>
  )
}

export function FundsIcon() {
  return (
    <StrokeIcon>
      <path d="M4 7h14a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H5a1 1 0 0 1-1-1V7z" />
      <path d="M4 7l11-3v3" />
      <path d="M16 13.5h.01" />
    </StrokeIcon>
  )
}

export function ExpenseTypesIcon() {
  return (
    <StrokeIcon>
      <path d="M4 5h9l7 7-8 8-8-8V5z" />
      <path d="M8.5 9.5h.01" />
    </StrokeIcon>
  )
}

export function AuditLogsIcon() {
  return (
    <StrokeIcon>
      <circle cx="12" cy="12" r="9" />
      <path d="M12 7v5l3 2" />
    </StrokeIcon>
  )
}
