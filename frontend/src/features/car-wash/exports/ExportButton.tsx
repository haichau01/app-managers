import { useState } from 'react'
import { DownloadIcon } from '../../../shared/icons/DownloadIcon'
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
