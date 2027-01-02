// Biểu tượng của phòng trọ; khung nét chung ở shared/icons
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

export function TrashIcon() {
  return (
    <StrokeIcon>
      <path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13M10 11v5M14 11v5" />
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

export function ElectricityIcon() {
  return (
    <StrokeIcon>
      <path d="M13 2 4 14h7l-1 8 9-12h-7z" />
    </StrokeIcon>
  )
}

export function WaterIcon() {
  return (
    <StrokeIcon>
      <path d="M12 3s7 7.5 7 12a7 7 0 0 1-14 0c0-4.5 7-12 7-12z" />
    </StrokeIcon>
  )
}

/** Hoá đơn phòng: tờ giấy mép răng cưa. */
export function BillIcon() {
  return (
    <StrokeIcon>
      <path d="M6 2h12v20l-3-2-3 2-3-2-3 2z" />
      <path d="M9 7h6M9 11h6" />
    </StrokeIcon>
  )
}

export function LockIcon() {
  return (
    <StrokeIcon>
      <rect x="5" y="11" width="14" height="10" rx="2" />
      <path d="M8 11V7a4 4 0 0 1 8 0v4" />
    </StrokeIcon>
  )
}

export function CameraIcon() {
  return (
    <StrokeIcon>
      <path d="M4 7h3l2-3h6l2 3h3v13H4z" />
      <circle cx="12" cy="13" r="4" />
    </StrokeIcon>
  )
}
