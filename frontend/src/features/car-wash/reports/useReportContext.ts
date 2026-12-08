import { useSearchParams } from 'react-router'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import { periodFromParams } from '../../../shared/period/period'
import { readReportOptions, type ReportContext } from './reportsPaths'

/** Kỳ, công tắc lợi nhuận, danh mục đọc từ địa chỉ trang, và cách đổi chúng mà giữ tham số khác. */
export function useReportContext() {
  const [searchParams, setSearchParams] = useSearchParams()
  const today = vietnamDateOf(new Date())
  const context: ReportContext = {
    period: periodFromParams(searchParams, today),
    ...readReportOptions(searchParams),
  }

  function changeParams(change: (params: URLSearchParams) => void) {
    setSearchParams(
      (current) => {
        const next = new URLSearchParams(current)
        change(next)
        return next
      },
      { replace: true },
    )
  }

  return { context, today, searchParams, changeParams }
}
