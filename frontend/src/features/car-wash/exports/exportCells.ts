import { formatDateTime } from '../../../shared/format/dateTime'
import { formatDecimal } from '../../../shared/format/money'
import type { ExportCell, ExportColumnType } from './exportsApi'

/** Chữ của một ô ở bản in: 1.500.000 và 5,5; ngày 02/12/2026 13:46 (mục 10.1). */
export function formatExportCell(cell: ExportCell, type: ExportColumnType): string {
  if (cell === null) {
    return ''
  }
  switch (type) {
    case 'MONEY':
    case 'NUMBER':
      return formatDecimal(String(cell))
    case 'DATE_TIME':
      return formatDateTime(String(cell))
    case 'TEXT':
      return String(cell)
  }
}

/** Cột số căn phải để dễ so (mục 8.5). */
export function isNumericColumn(type: ExportColumnType): boolean {
  return type === 'MONEY' || type === 'NUMBER'
}
