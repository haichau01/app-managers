import { formatDate, vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import type { BillDetail, Fund } from '../rentalApi'
import { roomName } from '../rentalLabels'
import { amountToPayOf, transferAccountsOf } from './billMessage'
import { formatPeriod } from './billingPeriod'
import { billRowsOf } from './billLines'

const width = 720
const margin = 48
const contentWidth = width - 2 * margin
// Chỗ dành cho số tiền ở cột phải, tên khoản dài thì xuống dòng trước cột này
const amountColumnWidth = 200
// Gấp đôi điểm ảnh để chữ vẫn nét khi khách phóng to hoặc in ra
const scale = 2
const fontFamily = "'Be Vietnam Pro', system-ui, sans-serif"
const textColor = '#1a1f26'
const mutedColor = '#56606b'
const lineColor = '#1a1f26'
const thinLineColor = '#d9dee4'

interface TextStyle {
  readonly size: number
  readonly isBold?: boolean
  readonly color?: string
  readonly align?: 'left' | 'center' | 'right'
  readonly maxWidth?: number
}

/**
 * Ảnh hoá đơn gửi khách (PF16), trình bày như hoá đơn giấy: nền trắng, chữ đen. Cùng nội dung với tin nhắn ở billMessage,
 * cũng chỉ ghi phòng, không ghi tên khách.
 */
export async function createBillImage(
  bill: BillDetail,
  propertyName: string,
  funds: readonly Fund[],
): Promise<Blob> {
  const canvas = await drawBillCanvas(bill, propertyName, funds)
  return new Promise((resolve, reject) => {
    canvas.toBlob((blob) => {
      if (blob === null) {
        reject(new Error('Máy không tạo được ảnh hoá đơn.'))
      } else {
        resolve(blob)
      }
    }, 'image/png')
  })
}

/** Hoá đơn đã vẽ, để xem trước ngay trong trang. */
export async function drawBillCanvas(
  bill: BillDetail,
  propertyName: string,
  funds: readonly Fund[],
): Promise<HTMLCanvasElement> {
  // Canvas không tự tải phông: chưa có phông thì chữ ra phông khác, sai độ rộng
  const sample = `${propertyName} Hoá đơn tiền phòng`
  await Promise.all(
    ['400', '700'].map((weight) => document.fonts.load(`${weight} 20px ${fontFamily}`, sample)),
  )

  const canvas = document.createElement('canvas')
  const context = canvas.getContext('2d')
  if (context === null) {
    throw new Error('Máy không vẽ được ảnh hoá đơn.')
  }

  // Vẽ lần đầu chỉ để biết chiều cao: đổi cỡ canvas thì hình đã vẽ bị xoá
  const height = drawBill(context, bill, propertyName, funds)
  canvas.width = width * scale
  canvas.height = height * scale
  context.scale(scale, scale)
  context.fillStyle = '#ffffff'
  context.fillRect(0, 0, width, height)
  drawBill(context, bill, propertyName, funds)

  return canvas
}

/** @returns Chiều cao của hoá đơn. */
function drawBill(
  context: CanvasRenderingContext2D,
  bill: BillDetail,
  propertyName: string,
  funds: readonly Fund[],
): number {
  let y = margin
  const center = { align: 'center', maxWidth: contentWidth } as const
  const write = (text: string, style: TextStyle) => {
    y += drawText(context, text, y, style)
  }
  const rule = (color: string) => {
    y += 12
    context.fillStyle = color
    context.fillRect(margin, y, contentWidth, color === lineColor ? 2 : 1)
    y += 14
  }
  const writeAmountRow = (label: string, amount: number, style: TextStyle, note = '') => {
    const top = y
    const labelWidth = contentWidth - amountColumnWidth
    drawText(context, formatMoney(amount), top, { ...style, align: 'right' })
    write(label, { ...style, maxWidth: labelWidth })
    if (note !== '') {
      write(note, { size: 18, color: mutedColor, maxWidth: labelWidth })
    }
  }

  write(propertyName, { ...center, size: 24, isBold: true })
  y += 8
  write('HOÁ ĐƠN TIỀN PHÒNG', { ...center, size: 34, isBold: true })
  write(`Tháng ${formatPeriod(bill.period)}`, { ...center, size: 24 })
  y += 16
  write(roomName(bill.roomCode), { size: 26, isBold: true })
  write(`Số ${bill.code} · Ngày lập ${formatDate(vietnamDateOf(new Date(bill.createdAt)))}`, {
    size: 18,
    color: mutedColor,
  })
  rule(lineColor)

  for (const [index, row] of billRowsOf(bill).entries()) {
    if (index > 0) {
      rule(thinLineColor)
    }
    writeAmountRow(row.label, row.amount, { size: 22 }, row.note)
  }
  rule(lineColor)

  writeAmountRow('Tổng cộng', bill.totalAmount, { size: 24, isBold: true })
  if (bill.paidAmount > 0) {
    writeAmountRow('Đã trả', bill.paidAmount, { size: 22 })
  }
  if (bill.previousDebt > 0) {
    writeAmountRow('Nợ các tháng trước', bill.previousDebt, { size: 22 })
  }
  rule(lineColor)

  const amountToPay = amountToPayOf(bill)
  if (amountToPay === 0) {
    write('ĐÃ TRẢ ĐỦ. CẢM ƠN BẠN!', { ...center, size: 26, isBold: true })
    return y + margin
  }
  writeAmountRow('CẦN TRẢ', amountToPay, { size: 30, isBold: true })
  const accounts = transferAccountsOf(funds)
  if (accounts.length > 0) {
    y += 20
    write('Chuyển khoản', { size: 18, color: mutedColor })
    for (const account of accounts) {
      write(`${account.bankName ?? account.name} · ${account.accountNumber ?? ''}`, {
        size: 24,
        isBold: true,
        maxWidth: contentWidth,
      })
    }
  }
  return y + margin
}

/** @returns Chiều cao phần chữ vừa viết, gồm cả các dòng xuống hàng. */
function drawText(
  context: CanvasRenderingContext2D,
  text: string,
  top: number,
  { size, isBold = false, color = textColor, align = 'left', maxWidth = contentWidth }: TextStyle,
): number {
  const lineHeight = Math.round(size * 1.45)
  context.font = `${isBold ? '700' : '400'} ${String(size)}px ${fontFamily}`
  context.fillStyle = color
  context.textAlign = align
  context.textBaseline = 'middle'
  const x = { left: margin, center: width / 2, right: width - margin }[align]
  const lines = wrapText(text, (line) => context.measureText(line).width <= maxWidth)
  for (const [index, line] of lines.entries()) {
    // Một chữ dài hơn cả dòng thì bóp lại cho vừa, không đè lên cột số tiền
    context.fillText(line, x, top + lineHeight * (index + 0.5), maxWidth)
  }
  return lineHeight * lines.length
}

/** Xuống dòng giữa hai chữ. */
export function wrapText(text: string, fits: (line: string) => boolean): readonly string[] {
  const lines: string[] = []
  let current = ''
  for (const word of text.split(' ')) {
    const longer = current === '' ? word : `${current} ${word}`
    if (current !== '' && !fits(longer)) {
      lines.push(current)
      current = word
    } else {
      current = longer
    }
  }
  return [...lines, current]
}
