import { settlePayment, type PaymentSettlement } from '../../../../calculations/paymentSettlement'
import type { PaymentMethodKind, PaymentOption, PaymentOptions, PaymentRequest } from '../salesApi'

/** Một khoản khách trả ở M06. Tiền giữ dạng chữ số như ô tiền; khoản tiền mặt là tiền khách đưa (quy tắc 15). */
export interface PaymentFormPart {
  readonly key: string
  readonly methodId: number
  readonly methodName: string
  readonly kind: PaymentMethodKind
  /** Tài khoản nhận tiền của khoản chuyển khoản; tiền mặt luôn vào quỹ tiền mặt nên để trống (9.3). */
  readonly fundId: number | null
  readonly amountDigits: string
}

export interface PaymentForm {
  readonly parts: readonly PaymentFormPart[]
  /** Khoản có viền xanh: nút hình thức đổi khoản này khi có từ 2 khoản (M06). */
  readonly selectedKey: string
}

export type PaymentFormCheck =
  | { readonly ok: true; readonly settlement: PaymentSettlement }
  | { readonly ok: false; readonly reason: string }

/** Mở M06: một khoản tiền mặt bằng số phải trả; tiệm không dùng tiền mặt thì hình thức đầu tiên. */
export function startPaymentForm(
  amountDue: bigint,
  options: PaymentOptions,
  key: string,
): PaymentForm | null {
  const method = cashMethodOf(options) ?? options.paymentMethods[0]
  if (method === undefined) {
    return null
  }
  return { parts: [newPart(key, method, options, amountDue)], selectedKey: key }
}

/** Mỗi đơn chỉ một khoản tiền mặt: nút Tiền mặt mờ khi khoản khác đã là tiền mặt (M06). */
export function canChooseMethod(form: PaymentForm, method: PaymentOption): boolean {
  if (method.kind !== 'CASH') {
    return true
  }
  return !form.parts.some((part) => part.kind === 'CASH' && part.key !== form.selectedKey)
}

/**
 * Bấm nút hình thức (M06): có 1 khoản thì thay hình thức và điền lại bằng số phải trả, để khách chuyển khoản toàn bộ chỉ
 * cần một chạm; có từ 2 khoản thì đổi hình thức của khoản đang chọn, giữ số tiền.
 */
export function chooseMethod(
  form: PaymentForm,
  method: PaymentOption,
  amountDue: bigint,
  options: PaymentOptions,
): PaymentForm {
  if (!canChooseMethod(form, method)) {
    return form
  }
  const [onlyPart] = form.parts
  if (form.parts.length === 1 && onlyPart !== undefined) {
    return { ...form, parts: [newPart(onlyPart.key, method, options, amountDue)] }
  }
  return updatePart(form, form.selectedKey, (part) => ({
    ...newPart(part.key, method, options, 0n),
    amountDigits: part.amountDigits,
  }))
}

export function selectPart(form: PaymentForm, key: string): PaymentForm {
  return { ...form, selectedKey: key }
}

export function setAmount(form: PaymentForm, key: string, amountDigits: string): PaymentForm {
  return updatePart(form, key, (part) => ({ ...part, amountDigits }))
}

export function setFund(form: PaymentForm, key: string, fundId: number): PaymentForm {
  return updatePart(form, key, (part) => ({ ...part, fundId }))
}

/** Nút "Đúng số": phần còn lại sau các khoản khác (M06). */
export function exactAmountFor(form: PaymentForm, key: string, amountDue: bigint): bigint {
  const others = form.parts
    .filter((part) => part.key !== key)
    .reduce((total, part) => total + amountOf(part), 0n)
  return others >= amountDue ? 0n : amountDue - others
}

/** Số còn thiếu theo các ô đang nhập, để điền khoản mới và làm mờ nút + Thêm khoản. */
export function remainingAmount(form: PaymentForm, amountDue: bigint): bigint {
  const entered = form.parts.reduce((total, part) => total + amountOf(part), 0n)
  return entered >= amountDue ? 0n : amountDue - entered
}

/** + Thêm khoản mờ khi không còn thiếu hoặc tiệm không có hình thức phù hợp (M06). */
export function canAddPart(form: PaymentForm, amountDue: bigint, options: PaymentOptions): boolean {
  return remainingAmount(form, amountDue) > 0n && nextMethodFor(form, options) !== undefined
}

/** + Thêm khoản (M06): điền sẵn số còn thiếu; chuyển khoản nếu đã có tiền mặt, ngược lại là tiền mặt. */
export function addPart(
  form: PaymentForm,
  amountDue: bigint,
  options: PaymentOptions,
  key: string,
): PaymentForm {
  const method = nextMethodFor(form, options)
  if (!canAddPart(form, amountDue, options) || method === undefined) {
    return form
  }
  return {
    parts: [...form.parts, newPart(key, method, options, remainingAmount(form, amountDue))],
    selectedKey: key,
  }
}

/** ✕ ở một khoản; khoản cuối cùng không xoá được (M06). */
export function removePart(form: PaymentForm, key: string): PaymentForm {
  const parts = form.parts.filter((part) => part.key !== key)
  const [first] = parts
  if (first === undefined) {
    return form
  }
  const selectedKey = parts.some((part) => part.key === form.selectedKey)
    ? form.selectedKey
    : first.key
  return { parts, selectedKey }
}

/** Kiểm tra theo M06 và quy tắc 13–15 khi thu đủ: còn thiếu thì Hoàn tất mờ. */
export function checkPaymentForm(form: PaymentForm, amountDue: bigint): PaymentFormCheck {
  const result = settleParts(form.parts, amountDue)
  if (!result.ok) {
    return result
  }
  if (result.settlement.shortfall > 0n) {
    return { ok: false, reason: 'Khách trả chưa đủ.' }
  }
  return result
}

/**
 * Kiểm tra khi bật Ghi nợ phần còn thiếu (M06, F41). Khoản 0đ không được lưu nên bỏ qua: nợ toàn bộ là xoá số tiền về 0
 * rồi bật Ghi nợ. Đã trả đủ thì máy chủ từ chối ghi nợ, nên báo trước.
 */
export function checkPaymentFormWithDebt(form: PaymentForm, amountDue: bigint): PaymentFormCheck {
  const result = settleParts(paidParts(form), amountDue)
  if (!result.ok) {
    return result
  }
  if (result.settlement.shortfall === 0n) {
    return { ok: false, reason: 'Khách đã trả đủ, hãy tắt Ghi nợ.' }
  }
  return result
}

/** Khoản gửi máy chủ; khoản 0đ (chỉ có khi ghi nợ) không lưu. */
export function toPaymentRequests(form: PaymentForm): PaymentRequest[] {
  return paidParts(form).map((part) => ({
    paymentMethodId: part.methodId,
    fundId: part.fundId,
    amount: Number(amountOf(part)),
  }))
}

function paidParts(form: PaymentForm): PaymentFormPart[] {
  return form.parts.filter((part) => amountOf(part) > 0n)
}

function settleParts(parts: readonly PaymentFormPart[], amountDue: bigint): PaymentFormCheck {
  if (parts.some((part) => part.kind === 'BANK_TRANSFER' && part.fundId === null)) {
    return { ok: false, reason: 'Chưa có tài khoản nhận tiền.' }
  }
  const cashPart = parts.find((part) => part.kind === 'CASH')
  const nonCashAmounts = parts.filter((part) => part.kind !== 'CASH').map(amountOf)
  const result = settlePayment(
    amountDue,
    cashPart === undefined ? null : amountOf(cashPart),
    nonCashAmounts,
  )
  if (!result.ok) {
    return { ok: false, reason: result.reason }
  }
  return { ok: true, settlement: result.settlement }
}

export function amountOf(part: PaymentFormPart): bigint {
  return part.amountDigits === '' ? 0n : BigInt(part.amountDigits)
}

function newPart(
  key: string,
  method: PaymentOption,
  options: PaymentOptions,
  amount: bigint,
): PaymentFormPart {
  return {
    key,
    methodId: method.id,
    methodName: method.name,
    kind: method.kind,
    fundId: receivingFundFor(method, options),
    amountDigits: amount === 0n ? '' : amount.toString(),
  }
}

/** 9.3: chuyển khoản vào tài khoản riêng của hình thức, không có thì tài khoản mặc định (M06, M22). */
export function receivingFundFor(method: PaymentOption, options: PaymentOptions): number | null {
  if (method.kind === 'CASH') {
    return null
  }
  return method.defaultFundId ?? options.accounts.find((account) => account.isDefault)?.id ?? null
}

function cashMethodOf(options: PaymentOptions): PaymentOption | undefined {
  return options.paymentMethods.find((method) => method.kind === 'CASH')
}

function nextMethodFor(form: PaymentForm, options: PaymentOptions): PaymentOption | undefined {
  const hasCash = form.parts.some((part) => part.kind === 'CASH')
  const transfer = options.paymentMethods.find((method) => method.kind === 'BANK_TRANSFER')
  if (hasCash) {
    return transfer
  }
  return cashMethodOf(options) ?? transfer
}

function updatePart(
  form: PaymentForm,
  key: string,
  change: (part: PaymentFormPart) => PaymentFormPart,
): PaymentForm {
  return {
    ...form,
    parts: form.parts.map((part) => (part.key === key ? change(part) : part)),
  }
}
