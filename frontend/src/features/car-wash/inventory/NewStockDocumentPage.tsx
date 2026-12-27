import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { PageHeader } from '../../../shared/PageHeader'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { quantityDifference } from '../../../calculations/quantity'
import { ApiError } from '../../../shared/api/ApiError'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { showFieldErrorsInForm } from '../../../shared/form/showFieldErrorsInForm'
import { ResultUnknownError, sendUntilKnown } from '../../../shared/api/sendUntilKnown'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { OptionalField } from '../../../shared/form/OptionalField'
import { RequiredField } from '../../../shared/form/RequiredField'
import { selectAllOnFocus } from '../../../shared/form/selectAllOnFocus'
import { combineScreenStates } from '../../../shared/screen-state/combineScreenStates'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type { FundBalanceSummary } from '../cashbook/cashbookApi'
import { useBalances } from '../cashbook/useCashbook'
import type { ProductSummary } from '../catalog/products/productsApi'
import { useProducts } from '../catalog/products/useProducts'
import { formatStockQuantity } from '../common/stockQuantity'
import {
  stockDocumentsApi,
  type StockDocumentKind,
  type StockDocumentRequest,
} from './inventoryApi'
import { inventoryPath, stockDocumentPath } from './inventoryPaths'
import {
  hasErrors,
  hasUnitPrice,
  isCountedQuantity,
  lineAmountOf,
  parseLineQuantity,
  toStockDocumentRequest,
  totalAmountOf,
  validateStockDocument,
  type StockDocumentErrors,
  type StockDocumentValues,
  type StockLineErrors,
  type StockLineValues,
} from './stockDocumentForm'
import { useRefreshInventory } from './useInventory'
import './inventory.css'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { UnsavedChangesPrompt } from '../../../shared/form/UnsavedChangesPrompt'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'

const kinds: readonly { kind: StockDocumentKind; label: string }[] = [
  { kind: 'PURCHASE', label: 'Nhập hàng' },
  { kind: 'STOCKTAKE', label: 'Kiểm kho' },
  { kind: 'OPENING', label: 'Tồn ban đầu' },
]

// StockDocument.MaxSupplierNameLength, MaxNoteLength ở máy chủ
const maxSupplierNameLength = 100
const maxNoteLength = 200

// IdempotencyCheck.DocumentIdDetail; InventoryErrors.ProductIdDetail, StockQuantityDetail ở máy chủ
const keyReusedCode = 'IDEMPOTENCY_KEY_REUSED'
const recordedDocumentIdField = 'documentId'
const stockChangedCode = 'STOCK_CHANGED'

/** M24: phiếu nhập hàng, kiểm kho, tồn ban đầu (F45, F46), chỉ chủ tiệm. `?kind=&productId=` chọn sẵn loại và hàng. */
export function NewStockDocumentPage() {
  const [searchParams] = useSearchParams()
  const productsQuery = useProducts()
  const today = vietnamDateOf(new Date())
  const balancesQuery = useBalances(today, today)
  const state = combineScreenStates(
    queryScreenState(productsQuery),
    queryScreenState(balancesQuery),
    (products, balances) => ({ products, funds: balances.funds }),
  )

  return (
    <div className="inventory-page">
      <PageHeader title="Phiếu kho" back={{ to: inventoryPath, label: 'Tồn kho' }} />
      <ScreenStateView
        state={state}
        emptyMessage=""
        onRetry={() => {
          void productsQuery.refetch()
          void balancesQuery.refetch()
        }}
      >
        {({ products, funds }) => (
          <StockDocumentForm
            initialValues={initialValuesOf(searchParams, products)}
            products={products.filter((product) => product.isStockTracked)}
            funds={funds.filter((item) => item.fund.isActive)}
          />
        )}
      </ScreenStateView>
    </div>
  )
}

function initialValuesOf(
  searchParams: URLSearchParams,
  products: readonly ProductSummary[],
): StockDocumentValues {
  const kind = kinds.find((candidate) => candidate.kind === searchParams.get('kind'))?.kind
  const product = products.find(
    (candidate) =>
      candidate.isStockTracked && String(candidate.id) === searchParams.get('productId'),
  )
  return {
    kind: kind ?? 'PURCHASE',
    supplierName: '',
    note: '',
    fundId: null,
    lines: product ? [newLine(product)] : [],
  }
}

function newLine(product: ProductSummary): StockLineValues {
  return { product, quantity: '', unitPriceDigits: '', bookQuantity: product.stockQuantity }
}

interface StockDocumentFormProps {
  initialValues: StockDocumentValues
  /** Chỉ hàng đang theo dõi kho. */
  products: readonly ProductSummary[]
  /** Chỉ quỹ đang dùng (T43). */
  funds: readonly FundBalanceSummary[]
}

function StockDocumentForm({ initialValues, products, funds }: StockDocumentFormProps) {
  // Mỗi lần mở form một mã: bấm hay gửi lại nhiều lần chỉ ghi một phiếu (NT19)
  const [idempotencyKey] = useState(() => crypto.randomUUID())
  const isOnline = useOnlineStatus()
  const [startValues] = useState(initialValues)
  const [values, setValues] = useState(startValues)
  const [errors, setErrors] = useState<StockDocumentErrors>({ byProductId: {} })
  const [changedProductIds, setChangedProductIds] = useState<readonly number[]>([])
  const [isChecking, setIsChecking] = useState(false)
  const navigate = useNavigate()
  const refresh = useRefreshInventory()
  const save = useMutation({
    mutationFn: (request: StockDocumentRequest) =>
      sendUntilKnown(
        () => stockDocumentsApi.create(request),
        () => {
          setIsChecking(true)
        },
      ),
    onSettled: () => {
      setIsChecking(false)
    },
    onSuccess: async (created) => {
      await refresh()
      await navigate(inventoryPath, { state: { notice: `Đã lưu phiếu ${created.code}` } })
    },
    onError: (error) => {
      const changed = stockChangeOf(error)
      if (changed !== null) {
        updateBookQuantity(changed.productId, changed.stockQuantity)
      }
    },
  })

  function change(next: Partial<StockDocumentValues>) {
    setValues((current) => ({ ...current, ...next }))
  }

  function changeLine(productId: number, next: Partial<StockLineValues>) {
    setValues((current) => ({
      ...current,
      lines: current.lines.map((line) =>
        line.product.id === productId ? { ...line, ...next } : line,
      ),
    }))
  }

  // M24: tồn đổi trong lúc kiểm thì hiện tồn mới và yêu cầu xác nhận lại
  function updateBookQuantity(productId: number, stockQuantity: string) {
    changeLine(productId, { bookQuantity: stockQuantity })
    setChangedProductIds((current) => [...current, productId])
  }

  const addableProducts = products.filter(
    (product) => !values.lines.some((line) => line.product.id === product.id),
  )
  const isPurchase = values.kind === 'PURCHASE'

  return (
    <form
      className="form"
      noValidate
      onSubmit={(event) => {
        event.preventDefault()
        const nextErrors = validateStockDocument(values)
        showFieldErrorsInForm(event.currentTarget, () => {
          setErrors(nextErrors)
        })
        if (hasErrors(nextErrors)) {
          return
        }
        setChangedProductIds([])
        save.mutate(toStockDocumentRequest(values, idempotencyKey))
      }}
    >
      <UnsavedChangesPrompt hasChanges={values !== startValues} />
      <div className="filter-buttons filter-segments" role="group" aria-label="Loại phiếu">
        {kinds.map((candidate) => (
          <button
            key={candidate.kind}
            type="button"
            className="filter-button"
            aria-pressed={candidate.kind === values.kind}
            onClick={() => {
              change({ kind: candidate.kind })
            }}
          >
            {candidate.label}
          </button>
        ))}
      </div>
      {values.kind === 'OPENING' && (
        <p className="note">
          Nhập số đếm thực tế, kể cả khi đã lỡ bán. Mỗi lần bật theo dõi chỉ nhập một lần; sau đó
          dùng Kiểm kho.
        </p>
      )}
      {isPurchase && (
        <OptionalField id="stock-supplier" label="Nhà cung cấp">
          {(describedBy) => (
            <input
              id="stock-supplier"
              className="text-input"
              type="text"
              maxLength={maxSupplierNameLength}
              value={values.supplierName}
              aria-describedby={describedBy}
              onChange={(event) => {
                change({ supplierName: event.target.value })
              }}
            />
          )}
        </OptionalField>
      )}
      <ProductAdder
        products={addableProducts}
        hasAnyTrackedProduct={products.length > 0}
        error={errors.lines}
        onAdd={(product) => {
          change({ lines: [...values.lines, newLine(product)] })
        }}
      />
      {values.lines.length > 0 && (
        <ul className="inventory-rows card-rows" aria-label="Các dòng hàng">
          {values.lines.map((line) => (
            <li key={line.product.id} className="inventory-line">
              <StockLineEditor
                kind={values.kind}
                line={line}
                errors={errors.byProductId[line.product.id] ?? {}}
                isBookQuantityChanged={changedProductIds.includes(line.product.id)}
                onChange={(next) => {
                  changeLine(line.product.id, next)
                }}
                onRemove={() => {
                  change({
                    lines: values.lines.filter(
                      (candidate) => candidate.product.id !== line.product.id,
                    ),
                  })
                }}
              />
            </li>
          ))}
        </ul>
      )}
      <OptionalField id="stock-note" label="Ghi chú">
        {(describedBy) => (
          <input
            id="stock-note"
            className="text-input"
            type="text"
            maxLength={maxNoteLength}
            value={values.note}
            aria-describedby={describedBy}
            onChange={(event) => {
              change({ note: event.target.value })
            }}
          />
        )}
      </OptionalField>
      {hasUnitPrice(values.kind) && (
        <dl className="total-card">
          <div>
            <dt>Tổng</dt>
            <dd className="amount">{formatMoney(totalAmountOf(values))}</dd>
          </div>
        </dl>
      )}
      {isPurchase && (
        <PaymentFundField
          funds={funds}
          fundId={values.fundId}
          totalAmount={totalAmountOf(values)}
          onChange={(fundId) => {
            change({ fundId })
          }}
        />
      )}
      <SaveError error={save.error} />
      <OfflineSaveNote isOnline={isOnline} />
      <button
        type="submit"
        className="button-primary full-width sticky-action"
        disabled={!isOnline || save.isPending}
      >
        {savingLabel(save.isPending, isChecking)}
      </button>
    </form>
  )
}

interface ProductAdderProps {
  products: readonly ProductSummary[]
  hasAnyTrackedProduct: boolean
  error: string | undefined
  onAdd: (product: ProductSummary) => void
}

/** Chọn hàng đang theo dõi kho, chưa có trong phiếu (mỗi hàng một dòng). */
function ProductAdder({ products, hasAnyTrackedProduct, error, onAdd }: ProductAdderProps) {
  if (!hasAnyTrackedProduct) {
    return (
      <p className="form-error" role="alert">
        Chưa có hàng nào theo dõi tồn kho. Bật theo dõi ở <Link to="/products">hàng hoá</Link>{' '}
        trước.
      </p>
    )
  }
  return (
    <RequiredField
      id="stock-add-product"
      label="Thêm hàng"
      hint="Không thấy hàng? Vào Hàng hoá, mở hàng đó, bật Theo dõi tồn kho."
      error={error}
    >
      {(describedBy) => (
        <select
          id="stock-add-product"
          className="text-input"
          value=""
          aria-describedby={describedBy}
          aria-invalid={error !== undefined}
          disabled={products.length === 0}
          onChange={(event) => {
            const product = products.find(
              (candidate) => String(candidate.id) === event.target.value,
            )
            if (product) {
              onAdd(product)
            }
          }}
        >
          <option value="">{products.length === 0 ? 'Đã thêm hết hàng' : 'Chọn hàng'}</option>
          {products.map((product) => (
            <option key={product.id} value={product.id}>
              {product.code} {product.name}
            </option>
          ))}
        </select>
      )}
    </RequiredField>
  )
}

interface StockLineEditorProps {
  kind: StockDocumentKind
  line: StockLineValues
  errors: StockLineErrors
  isBookQuantityChanged: boolean
  onChange: (next: Partial<StockLineValues>) => void
  onRemove: () => void
}

/** Nhập: số lượng, giá, thành tiền. Kiểm kho: tồn sổ, số đếm, chênh lệch. Tồn ban đầu: số đếm, giá vốn; có tồn sổ thì thêm chênh lệch. */
function StockLineEditor({
  kind,
  line,
  errors,
  isBookQuantityChanged,
  onChange,
  onRemove,
}: StockLineEditorProps) {
  const { product } = line
  const idPrefix = `stock-line-${String(product.id)}`
  const lineAmount = lineAmountOf(kind, line)
  const showsBookQuantity =
    kind === 'STOCKTAKE' || (kind === 'OPENING' && line.bookQuantity !== '0')

  return (
    <>
      <span className="inventory-row-name">
        {product.code} {product.name}
      </span>
      {showsBookQuantity && (
        <span>Tồn sổ {formatStockQuantity(line.bookQuantity, product.unit)}</span>
      )}
      {isBookQuantityChanged && (
        <p className="inventory-warning" role="alert">
          Tồn vừa đổi thành {formatStockQuantity(line.bookQuantity, product.unit)}. Kiểm tra lại số
          đếm rồi lưu phiếu.
        </p>
      )}
      <RequiredField
        id={`${idPrefix}-quantity`}
        label={isCountedQuantity(kind) ? 'Số đếm thực tế' : 'Số lượng nhập'}
        hint={product.unit ?? undefined}
        error={errors.quantity}
      >
        {(describedBy) => (
          <input
            id={`${idPrefix}-quantity`}
            className="text-input number-input"
            type="text"
            inputMode="decimal"
            autoComplete="off"
            onFocus={selectAllOnFocus}
            value={line.quantity}
            aria-describedby={describedBy}
            aria-required
            aria-invalid={errors.quantity !== undefined}
            onChange={(event) => {
              onChange({ quantity: event.target.value })
            }}
          />
        )}
      </RequiredField>
      {showsBookQuantity && <QuantityDifference kind={kind} line={line} />}
      {hasUnitPrice(kind) && (
        <RequiredField
          id={`${idPrefix}-price`}
          label={kind === 'OPENING' ? 'Giá vốn một đơn vị' : 'Giá một đơn vị'}
          error={errors.unitPrice}
        >
          {(describedBy) => (
            <MoneyInput
              id={`${idPrefix}-price`}
              value={line.unitPriceDigits}
              describedBy={describedBy}
              isRequired
              isInvalid={errors.unitPrice !== undefined}
              onChange={(unitPriceDigits) => {
                onChange({ unitPriceDigits })
              }}
            />
          )}
        </RequiredField>
      )}
      {hasUnitPrice(kind) && lineAmount !== null && (
        <span>Thành tiền {formatMoney(lineAmount)}</span>
      )}
      <button
        type="button"
        className="button"
        aria-label={`Bỏ dòng ${product.name}`}
        onClick={onRemove}
      >
        Bỏ dòng
      </button>
    </>
  )
}

function QuantityDifference({ kind, line }: { kind: StockDocumentKind; line: StockLineValues }) {
  const counted = parseLineQuantity(kind, line)
  if (!counted.ok) {
    return null
  }
  const difference = quantityDifference(counted.quantity, line.bookQuantity)
  const sign = difference.startsWith('-') || difference === '0' ? '' : '+'
  return (
    <span>
      Chênh lệch {sign}
      {formatStockQuantity(difference, line.product.unit)}
    </span>
  )
}

interface PaymentFundFieldProps {
  funds: readonly FundBalanceSummary[]
  fundId: number | null
  totalAmount: bigint
  onChange: (fundId: number | null) => void
}

/** "Trả tiền từ quỹ": có chọn và tổng lớn hơn 0 thì máy chủ tạo phiếu chi. Quỹ âm: cảnh báo, vẫn cho lưu (M24). */
function PaymentFundField({ funds, fundId, totalAmount, onChange }: PaymentFundFieldProps) {
  const fund = funds.find((item) => item.fund.id === fundId)
  const makesFundNegative =
    fund !== undefined && BigInt(fund.balance.closing) - totalAmount < 0n && totalAmount > 0n
  return (
    <>
      <OptionalField
        id="stock-fund"
        label="Trả tiền từ quỹ"
        hint="Đã trả tiền thì chọn quỹ, app tự tạo phiếu chi. Không chọn thì tiền không trừ quỹ và không có trong báo cáo Khoản chi."
      >
        {(describedBy) => (
          <select
            id="stock-fund"
            className="text-input"
            value={fundId ?? ''}
            aria-describedby={describedBy}
            onChange={(event) => {
              onChange(event.target.value === '' ? null : Number(event.target.value))
            }}
          >
            <option value="">Không trả từ quỹ</option>
            {funds.map((item) => (
              <option key={item.fund.id} value={item.fund.id}>
                {item.fund.name}
              </option>
            ))}
          </select>
        )}
      </OptionalField>
      {makesFundNegative && (
        <p className="inventory-warning">
          {fund.fund.name} đang còn {formatMoney(fund.balance.closing)}. Sau phiếu này quỹ sẽ âm.
          Vẫn lưu được.
        </p>
      )}
    </>
  )
}

/** Chưa rõ kết quả: bấm lại an toàn vì cùng mã chống trùng. Mã đã ghi phiếu với nội dung khác: mở phiếu đã ghi (N31). */
function SaveError({ error }: { error: Error | null }) {
  if (error === null || stockChangeOf(error) !== null) {
    return null
  }
  if (error instanceof ResultUnknownError) {
    return (
      <p className="form-error" role="alert">
        Chưa rõ phiếu đã lưu chưa. Kiểm tra mạng rồi bấm Lưu phiếu lần nữa, phiếu chỉ ghi một lần.
      </p>
    )
  }
  const recordedId = recordedDocumentIdOf(error)
  if (recordedId !== null) {
    return (
      <p className="form-error" role="alert">
        Phiếu đã được lưu trước đó với nội dung khác.{' '}
        <Link to={stockDocumentPath(recordedId)}>Xem phiếu đã lưu</Link>
      </p>
    )
  }
  return (
    <p className="form-error" role="alert">
      {errorMessageOf(error)}
    </p>
  )
}

function recordedDocumentIdOf(error: Error): number | null {
  if (!(error instanceof ApiError) || error.code !== keyReusedCode) {
    return null
  }
  const documentId = error.problem[recordedDocumentIdField]
  return typeof documentId === 'number' ? documentId : null
}

function stockChangeOf(error: Error): { productId: number; stockQuantity: string } | null {
  if (!(error instanceof ApiError) || error.code !== stockChangedCode) {
    return null
  }
  const { productId, stockQuantity } = error.problem
  if (typeof productId !== 'number') {
    return null
  }
  // Số lẻ là chuỗi
  return typeof stockQuantity === 'string' ? { productId, stockQuantity } : null
}

function savingLabel(isPending: boolean, isChecking: boolean): string {
  if (!isPending) {
    return 'Lưu phiếu'
  }
  return isChecking ? 'Đang kiểm tra kết quả...' : 'Đang lưu...'
}
