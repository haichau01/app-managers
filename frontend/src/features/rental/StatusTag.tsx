import type { ReactNode } from 'react'

export type TagTone = 'ok' | 'warn' | 'bad' | 'idle' | 'info'

/** Nhãn trạng thái bo tròn có nền màu; luôn có chữ, màu chỉ để nhận nhanh (8.1). */
export function StatusTag({ tone, children }: { tone: TagTone; children: ReactNode }) {
  return <span className={`rental-tag rental-tag-${tone}`}>{children}</span>
}
