import { createContext, type ReactNode } from 'react'

/**
 * Nút trạng thái khung app đặt ở góc phải thanh đầu trang trên điện thoại, ví dụ báo mất mạng (mục 7, sửa ở 1.41).
 * Khung đặt giá trị; đầu trang (PageHeader) chỉ hiện ra, nên shared không phải biết đơn chờ đồng bộ của rửa xe.
 */
export const PageHeaderStatusContext = createContext<ReactNode>(null)
