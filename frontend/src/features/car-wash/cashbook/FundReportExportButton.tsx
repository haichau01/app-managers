import { periodLabel, type Period } from '../../../shared/period/period'
import { ExportButton } from '../exports/ExportButton'
import { fundsReport } from '../exports/exportsApi'

/** Nút Xuất của M12, M13: báo cáo quỹ cùng thời gian đang xem (F29, mục 10.2). */
export function FundReportExportButton({ period }: { period: Period }) {
  return (
    <ExportButton
      title="Báo cáo quỹ"
      target={{ report: fundsReport, params: { from: period.from, to: period.to } }}
      filterLines={[periodLabel(period)]}
    />
  )
}
