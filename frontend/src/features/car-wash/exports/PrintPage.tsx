import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef } from 'react'
import { useNavigate, useSearchParams } from 'react-router'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { formatExportCell, isNumericColumn } from './exportCells'
import { readPrintTarget } from './exportPaths'
import { exportsApi, type ExportDocument, type ExportTable, type ExportTarget } from './exportsApi'
import './exports.css'

/**
 * Bản in của báo cáo (M19, mục 10.1; thiết kế 1.26): khổ A4, quỹ chi tiết A4 ngang. Mở xong tự mở hộp thoại in; trong đó
 * chọn máy in, hoặc "Lưu thành PDF". Tên tab là tên file nên PDF lưu ra có tên gợi ý giống file Excel.
 */
export function PrintPage() {
  const [searchParams] = useSearchParams()
  const target = readPrintTarget(searchParams)
  if (target === null) {
    return (
      <section className="screen-state">
        <p>Không tìm thấy báo cáo cần in</p>
      </section>
    )
  }
  return <PrintView target={target} />
}

function PrintView({ target }: { target: ExportTarget }) {
  const navigate = useNavigate()
  const query = useQuery({
    queryKey: ['exports', target],
    queryFn: ({ signal }) => exportsApi.document(target, signal),
    staleTime: 0,
  })

  return (
    <div className="print-page">
      <div className="print-toolbar">
        <button
          type="button"
          className="button"
          onClick={() => {
            void navigate(-1)
          }}
        >
          Quay lại
        </button>
        <button
          type="button"
          className="button-primary"
          disabled={query.data === undefined}
          onClick={() => {
            window.print()
          }}
        >
          In hoặc lưu PDF
        </button>
      </div>
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(document) => <PrintedDocument document={document} />}
      </ScreenStateView>
    </div>
  )
}

function PrintedDocument({ document: report }: { document: ExportDocument }) {
  usePrintOnce(report.fileName)

  return (
    <article className="print-document">
      {/* Khổ giấy theo báo cáo: quỹ chi tiết A4 ngang, còn lại A4 dọc (mục 10.1) */}
      <style>{`@page { size: A4 ${report.isLandscape ? 'landscape' : 'portrait'}; margin: 12mm; }`}</style>
      <header>
        {report.shopName && <p>{report.shopName}</p>}
        <h1>{report.title}</h1>
        {report.headerLines.map((line) => (
          <p key={line}>{line}</p>
        ))}
      </header>
      {report.sections.map((section) => (
        <section key={section.name} className="print-section">
          {report.sections.length > 1 && <h2>{section.name}</h2>}
          {section.tables.map((table, index) => (
            // Bảng không có khoá riêng; thứ tự bảng trong một phần không đổi nên dùng vị trí
            <PrintedTable key={index} table={table} />
          ))}
        </section>
      ))}
    </article>
  )
}

function PrintedTable({ table }: { table: ExportTable }) {
  const hasHeader = table.columns.some((column) => column.header !== '')
  return (
    <>
      <table className="print-table">
        <thead>
          {hasHeader && (
            <tr>
              {table.columns.map((column, index) => (
                <th key={index} scope="col" className={cellClass(table, index)}>
                  {column.header}
                </th>
              ))}
            </tr>
          )}
          {/* Dòng tổng ngay dưới tiêu đề cột (mục 10.1) */}
          {table.totalRow && (
            <PrintedRow table={table} cells={table.totalRow} className="print-total" />
          )}
        </thead>
        <tbody>
          {table.rows.map((cells, index) => (
            <PrintedRow key={index} table={table} cells={cells} />
          ))}
        </tbody>
      </table>
      {table.notes.map((note) => (
        <p key={note} className="print-note">
          {note}
        </p>
      ))}
    </>
  )
}

interface PrintedRowProps {
  table: ExportTable
  cells: ExportTable['rows'][number]
  className?: string
}

function PrintedRow({ table, cells, className }: PrintedRowProps) {
  return (
    <tr className={className}>
      {table.columns.map((column, index) => (
        <td key={index} className={cellClass(table, index)}>
          {formatExportCell(cells[index] ?? null, column.type)}
        </td>
      ))}
    </tr>
  )
}

function cellClass(table: ExportTable, columnIndex: number): string | undefined {
  const column = table.columns[columnIndex]
  return column && isNumericColumn(column.type) ? 'print-number' : undefined
}

/** Đặt tên tab theo tên file rồi mở hộp thoại in một lần; rời trang thì trả lại tên cũ. */
function usePrintOnce(fileName: string) {
  const hasPrinted = useRef(false)

  useEffect(() => {
    const previousTitle = document.title
    document.title = fileName
    if (!hasPrinted.current) {
      hasPrinted.current = true
      window.print()
    }
    return () => {
      document.title = previousTitle
    }
  }, [fileName])
}
