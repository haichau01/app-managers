import type { ReactNode } from 'react'

/** Các ô số lớn ở đầu trang tổng quan, báo cáo. */
export function Figures({ label, children }: { label: string; children: ReactNode }) {
  return (
    <dl className="figures" aria-label={label}>
      {children}
    </dl>
  )
}

interface FigureProps {
  label: string
  value: string
  note?: string
  tone?: 'good' | 'bad'
}

export function Figure({ label, value, note, tone }: FigureProps) {
  return (
    <div className="rental-panel figure">
      <dt className="note">{label}</dt>
      <dd className={`figure-value ${tone === undefined ? '' : `figure-${tone}`}`}>{value}</dd>
      {note !== undefined && <dd className="note">{note}</dd>}
    </div>
  )
}
