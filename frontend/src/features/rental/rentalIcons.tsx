// Biểu tượng các mục quản trị phòng trọ; khung nét chung ở shared/icons
import { StrokeIcon } from '../../shared/icons/StrokeIcon'

/** Khu trọ: dãy nhà. */
export function PropertyIcon() {
  return (
    <StrokeIcon>
      <path d="M3 21h18" />
      <path d="M5 21V5l8-2v18" />
      <path d="M13 9h6v12" />
      <path d="M8.5 8h1M8.5 12h1M8.5 16h1M16 13h.5M16 17h.5" />
    </StrokeIcon>
  )
}

export function ManagersIcon() {
  return (
    <StrokeIcon>
      <circle cx="9" cy="8" r="4" />
      <path d="M2 21c0-4 3-6 7-6 1.5 0 2.8.3 4 .8" />
      <path d="M15 19l2 2 4-4" />
    </StrokeIcon>
  )
}

export function LogsIcon() {
  return (
    <StrokeIcon>
      <path d="M4 4h16v16H4z" />
      <path d="M8 9h8M8 13h8M8 17h5" />
    </StrokeIcon>
  )
}

export function SettingsIcon() {
  return (
    <StrokeIcon>
      <path d="M4 7h9M19 7h1M4 17h1M11 17h9" />
      <circle cx="16" cy="7" r="2.5" />
      <circle cx="8" cy="17" r="2.5" />
    </StrokeIcon>
  )
}

export function FundsIcon() {
  return (
    <StrokeIcon>
      <rect x="2" y="6" width="20" height="13" rx="2" />
      <path d="M16 12h2" />
    </StrokeIcon>
  )
}
