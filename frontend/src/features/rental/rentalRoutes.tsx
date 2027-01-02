import { PropertyTrashPage } from './properties/PropertyTrashPage'
import { Navigate, type RouteObject } from 'react-router'
import { AssignOwnerPage } from './admin/AssignOwnerPage'
import { ManagerCreatePage } from './admin/ManagerCreatePage'
import { ManagerDetailPage } from './admin/ManagerDetailPage'
import { ManagerEditPage } from './admin/ManagerEditPage'
import { ManagerResetPasswordPage } from './admin/ManagerResetPasswordPage'
import { ManagersPage } from './admin/ManagersPage'
import { PropertiesPage } from './admin/PropertiesPage'
import { PropertyCreatePage } from './admin/PropertyCreatePage'
import { RentalAdminLayout, RentalAdminScope } from './admin/RentalAdminLayout'
import { RentalLogsPage } from './admin/RentalLogsPage'
import { TrashPage } from './admin/TrashPage'
import { BillPage } from './billing/BillPage'
import { BillsPage } from './billing/BillsPage'
import { MeterSheetPage } from './billing/MeterSheetPage'
import { CashbookPage } from './cashbook/CashbookPage'
import { FundEntryDetailPage } from './cashbook/FundEntryDetailPage'
import { FundsPage } from './cashbook/FundsPage'
import { NewFundEntryPage } from './cashbook/NewFundEntryPage'
import { CoOccupantCreatePage } from './leasing/CoOccupantCreatePage'
import { LeaseCreatePage } from './leasing/LeaseCreatePage'
import { LeaseEditPage } from './leasing/LeaseEditPage'
import { MoveOutPage } from './leasing/MoveOutPage'
import { RoomPage } from './leasing/RoomPage'
import { TenantPage } from './leasing/TenantPage'
import { FormerTenantsPage } from './properties/FormerTenantsPage'
import { PropertyLogsPage } from './properties/PropertyLogsPage'
import { PropertyScope } from './properties/PropertyScope'
import { PropertySettingsLayout } from './properties/PropertySettingsLayout'
import { PropertySettingsPage } from './properties/PropertySettingsPage'
import { RoomCreatePage } from './properties/RoomCreatePage'
import { RoomEditPage } from './properties/RoomEditPage'
import { RoomsPage } from './properties/RoomsPage'
import { AllPropertiesReportPage } from './reports/AllPropertiesReportPage'
import { OverviewPage } from './reports/OverviewPage'
import { PropertyReportPage } from './reports/PropertyReportPage'
import { RentalStartPage } from './RentalStartPage'
import './rental.css'

/** Các trang phòng trọ (mục 17.7); app gắn dưới `/rental` trong khung phòng trọ. */
export const rentalRoutes: RouteObject[] = [
  { index: true, element: <RentalStartPage /> },
  {
    path: 'properties/:propertyId',
    element: <PropertyScope />,
    children: [
      { index: true, element: <Navigate to="overview" replace /> },
      { path: 'overview', element: <OverviewPage /> },
      { path: 'report', element: <PropertyReportPage /> },
      { path: 'rooms', element: <RoomsPage /> },
      { path: 'rooms/new', element: <RoomCreatePage /> },
      { path: 'rooms/:roomId', element: <RoomPage /> },
      { path: 'rooms/:roomId/edit', element: <RoomEditPage /> },
      { path: 'rooms/:roomId/lease/new', element: <LeaseCreatePage /> },
      { path: 'rooms/:roomId/lease/edit', element: <LeaseEditPage /> },
      { path: 'rooms/:roomId/move-out', element: <MoveOutPage /> },
      { path: 'rooms/:roomId/tenants/new', element: <CoOccupantCreatePage /> },
      { path: 'rooms/:roomId/tenants/:tenantId', element: <TenantPage /> },
      { path: 'meter-readings/:period?', element: <MeterSheetPage /> },
      { path: 'bills', element: <BillsPage /> },
      { path: 'bills/:billId', element: <BillPage /> },
      { path: 'cashbook', element: <CashbookPage /> },
      { path: 'cashbook/new', element: <NewFundEntryPage /> },
      { path: 'cashbook/:fundEntryId', element: <FundEntryDetailPage /> },
      {
        path: 'settings',
        element: <PropertySettingsLayout />,
        children: [
          { index: true, element: <PropertySettingsPage /> },
          { path: 'funds', element: <FundsPage /> },
          { path: 'trash', element: <PropertyTrashPage /> },
          { path: 'former-tenants', element: <FormerTenantsPage /> },
          { path: 'audit-logs', element: <PropertyLogsPage /> },
        ],
      },
    ],
  },
  {
    path: 'admin',
    element: <RentalAdminScope />,
    children: [
      {
        element: <RentalAdminLayout />,
        children: [
          { index: true, element: <PropertiesPage /> },
          { path: 'managers', element: <ManagersPage /> },
          { path: 'audit-logs', element: <RentalLogsPage /> },
          { path: 'trash', element: <TrashPage /> },
        ],
      },
      { path: 'report', element: <AllPropertiesReportPage /> },
      { path: 'properties/new', element: <PropertyCreatePage /> },
      { path: 'managers/new', element: <ManagerCreatePage /> },
      { path: 'managers/assign-owner', element: <AssignOwnerPage /> },
      { path: 'managers/:userId', element: <ManagerDetailPage /> },
      { path: 'managers/:userId/edit', element: <ManagerEditPage /> },
      { path: 'managers/:userId/reset-password', element: <ManagerResetPasswordPage /> },
    ],
  },
]
