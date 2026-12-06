import type { RouteObject } from 'react-router'
import { CashbookPage } from './CashbookPage'
import { FundBalancesPage } from './FundBalancesPage'
import { FundEntryDetailPage } from './FundEntryDetailPage'
import { NewFundEntryPage } from './NewFundEntryPage'

/** Trang con của Sổ quỹ (M12, M13, M14, chi tiết phiếu); app gắn dưới đường dẫn của mục Sổ quỹ. */
export const cashbookRoutes: RouteObject[] = [
  { index: true, element: <CashbookPage /> },
  { path: 'funds', element: <FundBalancesPage /> },
  { path: 'new', element: <NewFundEntryPage /> },
  { path: 'entries/:fundEntryId', element: <FundEntryDetailPage /> },
]
