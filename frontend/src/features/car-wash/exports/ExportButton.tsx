import { useState } from 'react'
import './exports.css'
import { ExportSheet } from './ExportSheet'
import type { ExportTarget } from './exportsApi'

interface ExportButtonProps {
  title: string
  target: ExportTarget
  filterLines: readonly string[]
}

/** Nút Xuất của M12, M13, M15–M17, M21, M23: mở M19 với đúng bộ lọc đang xem. */
export function ExportButton({ title, target, filterLines }: ExportButtonProps) {
  const [isOpen, setIsOpen] = useState(false)
  return (
    <>
      <button
        type="button"
        className="button export-button"
        onClick={() => {
          setIsOpen(true)
        }}
      >
        <DownloadIcon />
        Xuất
      </button>
      {isOpen && (
        <ExportSheet
          title={title}
          target={target}
          filterLines={filterLines}
          onClose={() => {
            setIsOpen(false)
          }}
        />
      )}
    </>
  )
}

function DownloadIcon() {
  return (
    <svg
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
      focusable="false"
    >
      <path d="M12 4v11M7 11l5 5 5-5M5 20h14" />
    </svg>
  )
}
