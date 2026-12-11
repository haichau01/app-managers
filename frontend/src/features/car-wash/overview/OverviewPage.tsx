import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router'
import { useSession } from '../../auth/session'
import { canManageCarWash } from '../../auth/userRole'
import { settingsApi } from '../../settings/settingsApi'
import { formatDate, vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { PendingOrdersNotice } from '../offline-sync/PendingOrdersNotice'
import { appName, PageHeading } from '../../../shared/PageHeading'
import { presetPeriod, type Period, type PeriodPreset } from '../../../shared/period/period'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { categoryReportPath } from '../reports/reportsPaths'
import { draftsListPath, newOrderPath, orderDetailPath, ordersPath } from '../sales/salesPaths'
import { overviewApi, overviewQueryKey, waitingTimeLabel, type Overview } from './overviewApi'
import './overview.css'

// Thu ngân chỉ thấy Hôm nay (M02, bảng 2.2)
const ownerPresets: readonly { preset: PeriodPreset; label: string }[] = [
  { preset: 'TODAY', label: 'Hôm nay' },
  { preset: 'THIS_WEEK', label: 'Tuần này' },
  { preset: 'THIS_MONTH', label: 'Tháng này' },
]

/** M02: xem nhanh doanh thu và vào việc (F35), cả hai vai trò. Số hôm nay khớp M08 vì máy chủ dùng cùng truy vấn. */
export function OverviewPage() {
  const { user } = useSession()
  const isOwner = canManageCarWash(user.role)
  const today = vietnamDateOf(new Date())
  const [preset, setPreset] = useState<PeriodPreset>('TODAY')
  const period = presetPeriod(preset, today)
  const shopName = useQuery({
    queryKey: ['settings', 'shop-name'],
    queryFn: ({ signal }) => settingsApi.getShopName(signal),
  }).data
  const query = useQuery({
    queryKey: [...overviewQueryKey, period.from, period.to],
    queryFn: ({ signal }) => overviewApi.get(period.from, period.to, signal),
    // Đơn bán ở máy khác làm số đổi: đọc lại mỗi khi mở màn
    staleTime: 0,
  })

  return (
    <div className="overview-page">
      {/* Trình đọc màn hình đọc tên trang; mắt thấy tên tiệm ở đầu (M02) */}
      <PageHeading title="Tổng quan" className="visually-hidden" />
      <header className="overview-header">
        <p className="overview-shop">{shopName ?? appName}</p>
        <p className="note">Hôm nay {formatDate(today)}</p>
      </header>
      {isOwner && <PendingOrdersNotice />}
      {isOwner && (
        <div className="filter-buttons filter-segments" role="group" aria-label="Kỳ xem">
          {ownerPresets.map((candidate) => (
            <button
              key={candidate.preset}
              type="button"
              className="filter-button"
              aria-pressed={candidate.preset === preset}
              onClick={() => {
                setPreset(candidate.preset)
              }}
            >
              {candidate.label}
            </button>
          ))}
        </div>
      )}
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(overview) => <OverviewView overview={overview} period={period} isOwner={isOwner} />}
      </ScreenStateView>
      {/* Không tải được tổng quan (mất mạng) vẫn bán được: giữ nút chính (mục 4.10) */}
      {query.isError && query.data === undefined && (
        <Link
          className="button-primary button-create-order overview-create-order full-width"
          to={newOrderPath}
        >
          Tạo đơn hàng
        </Link>
      )}
    </div>
  )
}

interface OverviewViewProps {
  overview: Overview
  period: Period
  isOwner: boolean
}

function OverviewView({ overview, period, isOwner }: OverviewViewProps) {
  // Thẻ doanh thu: chủ tiệm sang báo cáo, thu ngân sang danh sách đơn (M02)
  const revenueTarget = isOwner
    ? categoryReportPath({ period, showsProfit: false, categoryId: null, parentCategoryId: null })
    : ordersPath
  return (
    <div className="overview-layout">
      <section className="overview-figures" aria-label="Doanh thu">
        <Link className="overview-revenue" to={revenueTarget}>
          <span className="overview-revenue-label">
            Doanh thu thuần <span aria-hidden="true">›</span>
          </span>
          <strong className="overview-revenue-amount">{formatMoney(overview.netRevenue)}</strong>
          <span className="overview-revenue-period">{periodLabel(period)}</span>
        </Link>
        {overview.invoiceCount === 0 && period.preset === 'TODAY' ? (
          <p className="overview-tile overview-no-invoice">Hôm nay chưa có hoá đơn</p>
        ) : (
          <dl className="overview-stats">
            <div className="overview-tile">
              <dt>Số hoá đơn</dt>
              <dd>{overview.invoiceCount}</dd>
            </div>
            <div className="overview-tile">
              <dt>Giá trị đơn trung bình</dt>
              <dd>{formatMoney(overview.averageOrderValue)}</dd>
            </div>
          </dl>
        )}
        <Link
          className="button-primary button-create-order overview-create-order full-width"
          to={newOrderPath}
        >
          Tạo đơn hàng
        </Link>
      </section>
      <DraftsView overview={overview} />
    </div>
  )
}

/** Dòng dưới số doanh thu: kỳ đang xem, để biết số của những ngày nào. */
function periodLabel(period: Period): string {
  if (period.from === period.to) {
    return formatDate(period.from)
  }
  return `${formatDate(period.from)} – ${formatDate(period.to)}`
}

/** Đơn đang chờ lâu nhất trước; bấm mở đơn (M02). */
function DraftsView({ overview }: { overview: Overview }) {
  const now = new Date()
  return (
    <section className="overview-drafts" aria-labelledby="overview-drafts-title">
      <h2 id="overview-drafts-title" className="overview-drafts-title">
        Đơn đang chờ <span className="overview-count">{overview.draftCount}</span>
      </h2>
      {overview.oldestDrafts.length === 0 ? (
        <p className="note overview-drafts-empty">Không có đơn đang chờ</p>
      ) : (
        <ul className="overview-draft-list">
          {overview.oldestDrafts.map((draft) => (
            <li key={draft.id}>
              <Link className="overview-draft" to={orderDetailPath(draft.id)}>
                <span className="overview-draft-name">
                  {draft.licensePlate ?? draft.customerName ?? draft.orderCode}
                </span>
                <span className="note">{waitingTimeLabel(draft.createdAt, now)}</span>
                <span className="amount">{formatMoney(draft.amountDue)}</span>
              </Link>
            </li>
          ))}
        </ul>
      )}
      {overview.draftCount > 0 && (
        <Link className="overview-drafts-all" to={draftsListPath}>
          Xem tất cả <span aria-hidden="true">›</span>
        </Link>
      )}
    </section>
  )
}
