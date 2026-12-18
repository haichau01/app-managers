import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router'
import { useSession } from '../../auth/session'
import { canManageCarWash } from '../../auth/userRole'
import { settingsApi } from '../../settings/settingsApi'
import { formatDate, formatTime, vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { PendingOrdersNotice } from '../offline-sync/PendingOrdersNotice'
import { PageHeader } from '../../../shared/PageHeader'
import { appName, PageHeading } from '../../../shared/PageHeading'
import { presetPeriod, type Period, type PeriodPreset } from '../../../shared/period/period'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { categoryReportPath } from '../reports/reportsPaths'
import type { OrderListItem } from '../sales/salesApi'
import { draftsListPath, orderDetailPath, ordersPath } from '../sales/salesPaths'
import { roleLabels } from '../../settings/users/userLabels'
import { overviewApi, overviewQueryKey, waitingTimeLabel, type Overview } from './overviewApi'
import './overview.css'

// Thu ngân chỉ thấy Hôm nay (M02, bảng 2.2)
const ownerPresets: readonly { preset: PeriodPreset; label: string }[] = [
  { preset: 'TODAY', label: 'Hôm nay' },
  { preset: 'THIS_WEEK', label: 'Tuần này' },
  { preset: 'THIS_MONTH', label: 'Tháng này' },
]

/**
 * M02: xem nhanh doanh thu và vào việc (F35), cả hai vai trò. Số hôm nay khớp M08 vì máy chủ dùng cùng truy vấn.
 * Không có nút Tạo đơn hàng lớn: nút cam ở menu dưới, menu ngang luôn có, kể cả khi mất mạng (sửa ở 1.42).
 */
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
  const updatedAt =
    query.dataUpdatedAt > 0 ? formatTime(new Date(query.dataUpdatedAt).toISOString()) : undefined

  return (
    <div className="overview-page">
      <div className="overview-top">
        {/* Trình đọc màn hình đọc tên trang; mắt thấy tên tiệm ở đầu (M02) */}
        <PageHeading title="Tổng quan" className="visually-hidden" />
        <PageHeader
          note={
            <>
              <span className="overview-shop">{shopName ?? appName}</span>
              <span className="narrow-only">
                {user.firstName} · {roleLabels[user.role]}
              </span>
              <span className="wide-only">
                Hôm nay {formatDate(today)}
                {updatedAt && ` · cập nhật ${updatedAt}`}
              </span>
            </>
          }
        />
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
      </div>
      {isOwner && <PendingOrdersNotice />}
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(overview) => (
          <OverviewView
            overview={overview}
            period={period}
            isOwner={isOwner}
            updatedAt={updatedAt}
          />
        )}
      </ScreenStateView>
    </div>
  )
}

interface OverviewViewProps {
  overview: Overview
  period: Period
  isOwner: boolean
  updatedAt: string | undefined
}

function OverviewView({ overview, period, isOwner, updatedAt }: OverviewViewProps) {
  // Thẻ doanh thu: chủ tiệm sang báo cáo, thu ngân sang danh sách đơn (M02)
  const revenueTarget = isOwner
    ? categoryReportPath({ period, showsProfit: false, categoryId: null, parentCategoryId: null })
    : ordersPath
  return (
    <div className="overview-layout">
      <section className="overview-figures" aria-label="Doanh thu">
        <Link className="overview-revenue" to={revenueTarget}>
          <span className="overview-revenue-label">
            <span>
              Doanh thu thuần <span className="narrow-only">· {periodLabel(period)}</span>
            </span>
            {updatedAt && <span className="narrow-only">Cập nhật {updatedAt}</span>}
          </span>
          <strong className="overview-revenue-amount">{formatMoney(overview.netRevenue)}</strong>
          <span className="overview-revenue-more">
            {isOwner ? 'Xem báo cáo' : 'Xem đơn hàng'} <span aria-hidden="true">›</span>
          </span>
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
              <dt>Trung bình một đơn</dt>
              <dd>{formatMoney(overview.averageOrderValue)}</dd>
            </div>
            <div className="overview-tile wide-only">
              <dt>Đơn đang chờ</dt>
              <dd>{overview.draftCount}</dd>
            </div>
          </dl>
        )}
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

const minutesBeforeLongWait = 60

/** Đơn đang chờ lâu nhất trước; bấm mở đơn (M02). Chờ từ một giờ thì nhãn màu cảnh báo cho dễ thấy. */
function DraftsView({ overview }: { overview: Overview }) {
  const now = new Date()
  return (
    <section className="overview-drafts" aria-labelledby="overview-drafts-title">
      <div className="overview-drafts-heading">
        <h2 id="overview-drafts-title" className="overview-drafts-title">
          Đơn đang chờ ({overview.draftCount})
        </h2>
        {overview.draftCount > 0 && (
          <Link className="overview-drafts-all" to={draftsListPath}>
            Xem tất cả
          </Link>
        )}
      </div>
      {overview.oldestDrafts.length === 0 ? (
        <p className="note overview-drafts-empty">Không có đơn đang chờ</p>
      ) : (
        <ul className="overview-draft-list">
          {overview.oldestDrafts.map((draft) => (
            <li key={draft.id}>
              <Link className="overview-draft" to={orderDetailPath(draft.id)}>
                <span className="overview-draft-who">
                  <span className="overview-draft-name">
                    {draft.licensePlate ?? draft.customerName ?? draft.orderCode}
                  </span>
                  <span className="note">{draftDetail(draft)}</span>
                </span>
                <span className="overview-draft-money">
                  <span className="amount">{formatMoney(draft.amountDue)}</span>
                  <span
                    className={
                      waitingMinutes(draft.createdAt, now) >= minutesBeforeLongWait
                        ? 'overview-wait overview-wait-long'
                        : 'overview-wait'
                    }
                  >
                    {waitingTimeLabel(draft.createdAt, now)}
                  </span>
                </span>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

/** Dòng nhỏ dưới tên: mã đơn và khách, hoặc báo chưa có biển số khi tên ở trên là tên khách. */
function draftDetail(draft: OrderListItem): string {
  if (draft.licensePlate === null) {
    return draft.customerName === null ? draft.orderCode : `${draft.orderCode} · chưa có biển số`
  }
  return `${draft.orderCode} · ${draft.customerName ?? 'Khách lẻ'}`
}

function waitingMinutes(createdAt: string, now: Date): number {
  return (now.getTime() - new Date(createdAt).getTime()) / 60_000
}
