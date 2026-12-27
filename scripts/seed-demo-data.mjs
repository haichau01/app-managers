// Tạo dữ liệu mẫu trên BỘ THỬ để xem mọi màn hình có số liệu: danh mục 2 cấp, hàng hoá, kho, khách nợ, đơn 7 ngày qua,
// đơn lưu tạm, hoá đơn huỷ, đơn chờ xử lý (M25), thu nợ, phiếu quỹ, thu ngân.
// Chỉ gọi API như app thật, nên máy chủ tự tính tiền, kho, nợ và quỹ theo đúng quy tắc.
// Đơn những ngày trước gửi như đơn bán khi mất mạng (mục 4.10), vì đơn trực tuyến luôn lấy giờ máy chủ.
//
// Chạy ở thư mục gốc repo, sau khi lấy chứng chỉ gốc của bộ thử:
//   docker compose cp caddy:/data/caddy/pki/authorities/local/root.crt caddy-root.crt
//   $env:NODE_EXTRA_CA_CERTS = "caddy-root.crt"; node scripts/seed-demo-data.mjs [địa chỉ, mặc định https://localhost:8443]
// Hỏi tên đăng nhập, mật khẩu chủ tiệm (hoặc đặt OWNER_USERNAME, OWNER_PASSWORD). Chạy một lần trên dữ liệu thử.
import { randomUUID } from 'node:crypto'
import { createInterface } from 'node:readline/promises'

const baseUrl = (process.argv[2] ?? 'https://localhost:8443').replace(/\/$/, '')

const cashierUsername = 'thungan.mau'
const cashierPassword = 'thungan2026'
const vietnamOffsetMs = 7 * 60 * 60 * 1000

// ---------- Gọi API ----------

class ApiSession {
  cookie = ''

  async call(method, path, body) {
    const response = await fetch(baseUrl + path, {
      method,
      headers: {
        'Content-Type': 'application/json',
        Origin: baseUrl, // OriginCheck: yêu cầu ghi phải từ chính trang app
        Cookie: this.cookie,
      },
      body: body === undefined ? undefined : JSON.stringify(body),
    })
    const setCookies = response.headers.getSetCookie()
    if (setCookies.length > 0) {
      this.cookie = setCookies.map((cookie) => cookie.split(';')[0]).join('; ')
    }
    const text = await response.text()
    if (!response.ok) {
      throw new Error(`${method} ${path} -> ${response.status} ${text}`)
    }
    return text === '' ? null : JSON.parse(text)
  }

  get = (path) => this.call('GET', path)
  post = (path, body = {}) => this.call('POST', path, body)
  put = (path, body) => this.call('PUT', path, body)
}

async function login(username, password, deviceName) {
  const session = new ApiSession()
  await session.post('/api/auth/login', {
    username,
    password,
    installationId: randomUUID(),
    deviceName,
  })
  session.me = await session.get('/api/auth/me')
  return session
}

// ---------- Ngày giờ theo giờ Việt Nam ----------

function vietnamToday() {
  return new Date(Date.now() + vietnamOffsetMs).toISOString().slice(0, 10)
}

function vietnamDate(daysAgo) {
  const date = new Date(`${vietnamToday()}T00:00:00Z`)
  date.setUTCDate(date.getUTCDate() - daysAgo)
  return date.toISOString().slice(0, 10)
}

function vietnamTime(daysAgo, hour, minute) {
  return new Date(
    Date.parse(`${vietnamDate(daysAgo)}T00:00:00Z`) +
      (hour * 60 + minute) * 60_000 -
      vietnamOffsetMs,
  )
}

// ---------- Đơn hàng ----------

// line: [hàng hoá, số lượng, giảm mỗi đơn vị (VNĐ)]. Chỉ dùng số tròn để tự tính được số phải trả như máy chủ (6.1).
function orderBody(lines, customer = {}) {
  return {
    clientOrderId: randomUUID(),
    version: null,
    licensePlate: customer.plate ?? null,
    customerName: customer.name ?? null,
    customerPhone: customer.phone ?? null,
    orderDiscountType: customer.orderDiscount ? 'AMOUNT' : null,
    orderDiscountAmount: customer.orderDiscount ?? null,
    orderDiscountPercent: null,
    lines: lines.map(([product, quantity, discount]) => ({
      productId: product.id,
      quantity: String(quantity),
      unitPrice: product.salePrice,
      discountType: discount ? 'AMOUNT' : null,
      discountAmount: discount ?? null,
    })),
  }
}

function amountDueOf(order) {
  const lineTotal = order.lines.reduce(
    (total, line) => total + (line.unitPrice - (line.discountAmount ?? 0)) * Number(line.quantity),
    0,
  )
  return lineTotal - (order.orderDiscountAmount ?? 0)
}

function checkoutBody(order, payments, debtCustomerId = null) {
  return {
    order,
    paymentAttemptId: randomUUID(),
    expectedAmountDue: amountDueOf(order),
    payments,
    debtCustomerId,
  }
}

let temporaryCodeNumber = 0

// Đơn bán khi mất mạng ở ngày trước: máy chủ ghi giờ bán là soldAt (mục 4.10); cũ hơn 7 ngày thì vào Chờ xử lý
async function sellOffline(session, soldAt, order, payments) {
  temporaryCodeNumber += 1
  const { deviceCode } = await session.get('/api/car-wash/sales/sync-info')
  return session.post('/api/car-wash/orders/offline-checkout', {
    checkout: checkoutBody(order, payments),
    sellerId: session.me.userId,
    temporaryCode: `T-${deviceCode}-${String(temporaryCodeNumber).padStart(4, '0')}`,
    soldAt: soldAt.toISOString(),
    lastConnectedAt: new Date(soldAt.getTime() - 10 * 60_000).toISOString(),
  })
}

async function sellOnline(session, order, payments, debtCustomerId) {
  return session.post(
    '/api/car-wash/orders/checkout',
    checkoutBody(order, payments, debtCustomerId),
  )
}

// ---------- Chạy ----------

async function ask(question) {
  const prompt = createInterface({ input: process.stdin, output: process.stdout })
  const answer = await prompt.question(question)
  prompt.close()
  return answer.trim()
}

async function main() {
  const username = process.env.OWNER_USERNAME ?? (await ask('Tên đăng nhập chủ tiệm: '))
  const password = process.env.OWNER_PASSWORD ?? (await ask('Mật khẩu: '))
  const owner = await login(username, password, 'Script dữ liệu mẫu')
  if (owner.me.role !== 'OWNER') {
    throw new Error('Cần tài khoản chủ tiệm.')
  }

  const shopName = (await owner.get('/api/settings/shop-name')).name
  console.log(`Tiệm: ${shopName} tại ${baseUrl}`)
  const catalogBefore = await owner.get('/api/car-wash/sales/catalog')
  if (catalogBefore.products.some((product) => product.name === 'Nước hoa treo xe')) {
    throw new Error('Đã có dữ liệu mẫu (hàng hoá "Nước hoa treo xe"). Không chạy lại.')
  }
  if (
    process.env.SEED_CONFIRM !== 'yes' &&
    (await ask('Đây là dữ liệu THỬ, không phải tiệm đang bán? Gõ "co": ')) !== 'co'
  ) {
    throw new Error('Đã dừng.')
  }

  const api = '/api/car-wash'
  const ten = (n) => n * 10_000

  // --- Quỹ: số dư ban đầu từ 10 ngày trước, để đơn 7 ngày qua ghi được vào quỹ ---
  const findBankFund = async () =>
    (await owner.get(`${api}/funds`)).find((fund) => fund.kind === 'BANK_ACCOUNT')
  if (!(await findBankFund())) {
    await owner.post(`${api}/funds`, {
      name: 'Vietcombank',
      bankName: 'Vietcombank',
      accountNumber: '0123456789',
      isDefault: true,
    })
  }
  const cashFund = (await owner.get(`${api}/funds`)).find((fund) => fund.kind === 'CASH')
  const bankFund = await findBankFund()
  await owner.put(`${api}/funds/${cashFund.id}/opening`, {
    openingBalance: 3_000_000,
    startDate: vietnamDate(10),
  })
  await owner.put(`${api}/funds/${bankFund.id}/opening`, {
    openingBalance: 25_000_000,
    startDate: vietnamDate(10),
  })
  const methods = await owner.get(`${api}/payment-methods`)
  const cashMethod = methods.find((method) => method.kind === 'CASH')
  const transferMethod = methods.find((method) => method.kind === 'BANK_TRANSFER')
  const cash = (amount) => [{ paymentMethodId: cashMethod.id, fundId: null, amount }]
  const transfer = (amount) => [{ paymentMethodId: transferMethod.id, fundId: bankFund.id, amount }]
  console.log('✓ Số dư ban đầu của quỹ')

  // --- Danh mục cấp 2 (M10) ---
  const categories = await owner.get(`${api}/categories`)
  const categoryId = (name) => categories.find((category) => category.name === name).id
  const airFilters = await owner.post(`${api}/categories`, {
    name: 'Lọc gió',
    parentId: categoryId('Phụ tùng'),
  })
  await owner.post(`${api}/categories`, { name: 'Gạt mưa', parentId: categoryId('Phụ tùng') })
  console.log('✓ Danh mục con')

  // --- Hàng hoá (M11): [danh mục, tên, giá bán, đơn vị, giá vốn, giảm giá, theo dõi kho] ---
  const newProducts = [
    [categoryId('Nước hoa'), 'Nước hoa treo xe', 150_000, 'chai', null, null, true],
    [
      categoryId('Nước hoa'),
      'Sáp thơm taplo',
      90_000,
      'hộp',
      null,
      { discountType: 'AMOUNT', discountAmount: 10_000 },
      true,
    ],
    [categoryId('Nhớt'), 'Nhớt Shell HX7 4 lít', 680_000, 'can', null, null, true],
    [categoryId('Nước mát'), 'Nước làm mát 1 lít', 60_000, 'chai', null, null, true],
    [airFilters.id, 'Lọc gió điều hoà', 250_000, 'cái', null, null, true],
    [categoryId('Vá vỏ'), 'Vá vỏ không ruột', 50_000, 'lần', '10000', null, false],
    [
      categoryId('Dịch vụ khác'),
      'Phủ ceramic',
      1_500_000,
      'lần',
      '400000',
      { discountType: 'PERCENT', discountPercent: '10' },
      false,
    ],
    [categoryId('Dịch vụ khác'), 'Đánh bóng đèn pha', 200_000, 'lần', '30000', null, false],
  ]
  for (const [
    category,
    name,
    salePrice,
    unit,
    costPrice,
    discount,
    isStockTracked,
  ] of newProducts) {
    const product = await owner.post(`${api}/products`, {
      categoryId: category,
      name,
      salePrice,
      unit,
      costPrice,
      allowsFractionalQuantity: false,
      requiresPriceAtSale: false,
      status: 'ON_SALE',
      ...discount,
    })
    if (isStockTracked) {
      await owner.post(`${api}/products/${product.id}/start-stock-tracking`)
    }
  }
  const stopped = await owner.post(`${api}/products`, {
    categoryId: categoryId('Phụ tùng'),
    name: 'Bóng đèn H4 (ngừng bán)',
    salePrice: 120_000,
    unit: 'cái',
    allowsFractionalQuantity: false,
    requiresPriceAtSale: false,
    status: 'ON_SALE',
  })
  await owner.post(`${api}/products/${stopped.id}/discontinue`)
  console.log('✓ Hàng hoá, một hàng hoá ngừng bán')

  const catalog = await owner.get(`${api}/sales/catalog`)
  const product = (name) => {
    const found = catalog.products.find((item) => item.name === name)
    if (!found) throw new Error(`Không thấy hàng hoá "${name}" trong danh mục bán.`)
    return found
  }

  // --- Kho (M24): tồn ban đầu, rồi nhập hàng trả từ quỹ tiền mặt ---
  const stockLine = (name, quantity, unitPrice) => ({
    productId: product(name).id,
    quantity: String(quantity),
    unitPrice,
    bookQuantity: '0',
  })
  await owner.post(`${api}/stock-documents`, {
    idempotencyKey: randomUUID(),
    kind: 'OPENING',
    note: 'Đếm hàng lúc bắt đầu dùng app',
    lines: [
      stockLine('Nước hoa treo xe', 12, 95_000),
      stockLine('Sáp thơm taplo', 20, 50_000),
      stockLine('Nhớt Shell HX7 4 lít', 6, 540_000),
      stockLine('Nước làm mát 1 lít', 24, 35_000),
      stockLine('Lọc gió điều hoà', 3, 160_000),
    ],
  })
  const purchase = await owner.post(`${api}/stock-documents`, {
    idempotencyKey: randomUUID(),
    kind: 'PURCHASE',
    supplierName: 'Đại lý phụ tùng Minh Phát',
    note: 'Nhập hàng đầu tháng',
    fundId: cashFund.id,
    lines: [
      { productId: product('Nhớt Shell HX7 4 lít').id, quantity: '4', unitPrice: 560_000 },
      { productId: product('Lọc gió điều hoà').id, quantity: '5', unitPrice: 170_000 },
    ],
  })
  console.log(`✓ Tồn ban đầu, phiếu nhập ${purchase.code}`)

  // --- Khách (M21): hai khách được ghi nợ ---
  const createCustomer = (name, phone, licensePlate) =>
    owner.post(`${api}/customers`, { name, phone, licensePlate })
  const taxiCompany = await createCustomer('Taxi Hoàng Long', '0903111222', '51F-123.45')
  const garage = await createCustomer('Gara Anh Tuấn', '0918333444', '51A-678.90')
  await createCustomer('Chị Lan', '0987555666', '59X1-234.56')
  await owner.post(`${api}/customers/${taxiCompany.id}/allow-debt`)
  await owner.post(`${api}/customers/${garage.id}/allow-debt`)
  console.log('✓ Khách hàng')

  // --- Thu ngân (M20) ---
  await owner.post('/api/users', {
    username: cashierUsername,
    lastName: 'Nguyễn Thị',
    firstName: 'Mai',
    password: cashierPassword,
    role: 'CASHIER',
  })
  const cashier = await login(cashierUsername, cashierPassword, 'Điện thoại thu ngân (mẫu)')
  console.log(`✓ Thu ngân ${cashierUsername} / ${cashierPassword}`)

  // --- Đơn 6 ngày trước tới hôm qua (M08, M15–M17, M02) ---
  const washes = [
    'Trọn gói 4',
    'Trọn gói 5 chỗ',
    'Trọn gói 7',
    'Trọn gói 4 Taxi',
    'Xe máy',
    'Trọn gói 16',
    'Xịt gầm',
  ]
  const plates = [
    '51G-246.80',
    '51H-135.79',
    '30A-555.12',
    '59C-777.88',
    '51K-102.03',
    '61A-909.11',
    '72B-303.30',
  ]
  let pastInvoices = 0
  for (let daysAgo = 6; daysAgo >= 1; daysAgo -= 1) {
    const ordersToday = 4 + (daysAgo % 3) * 2
    for (let index = 0; index < ordersToday; index += 1) {
      const wash = product(washes[(index + daysAgo) % washes.length])
      const lines = [[wash, 1]]
      if (index % 4 === 1) lines.push([product('Vá vỏ không ruột'), 1])
      if (index % 5 === 2) lines.push([product('Đánh bóng đèn pha'), 1])
      const order = orderBody(lines, { plate: plates[(index * 3 + daysAgo) % plates.length] })
      const amountDue = amountDueOf(order)
      const payments = index % 3 === 0 ? transfer(amountDue) : cash(amountDue)
      const seller = daysAgo === 2 && index % 2 === 0 ? cashier : owner
      const result = await sellOffline(
        seller,
        vietnamTime(daysAgo, 7 + index, 15 + index * 3),
        order,
        payments,
      )
      if (result.outcome !== 'INVOICE')
        throw new Error(`Đơn ngày -${daysAgo} vào chờ xử lý: ${result.blockReason}`)
      pastInvoices += 1
    }
  }
  console.log(`✓ ${pastInvoices} hoá đơn 6 ngày qua`)

  // --- Đơn chờ xử lý (M25): bán 9 ngày trước, quá 7 ngày nên máy chủ không tự ghi ---
  const tooOld = await sellOffline(
    owner,
    vietnamTime(9, 16, 40),
    orderBody([[product('Trọn gói 7'), 1]]),
    cash(100_000),
  )
  console.log(`✓ Đơn chờ xử lý (${tooOld.blockReason})`)

  // --- Đơn hôm nay ---
  const pay = async (session, lines, customer, payments) => {
    const order = orderBody(lines, customer)
    return sellOnline(session, order, payments(amountDueOf(order)))
  }
  // Khách đưa tiền chẵn, thối lại
  await pay(
    owner,
    [
      [product('Trọn gói 5 chỗ'), 1],
      [product('Nước hoa treo xe'), 1],
    ],
    { plate: '51G-246.80' },
    () => cash(500_000),
  )
  // Bán hàng có giảm sẵn và giảm tay theo dòng
  await pay(
    owner,
    [
      [product('Sáp thơm taplo'), 2],
      [product('Nước làm mát 1 lít'), 2, ten(1)],
    ],
    {},
    (due) => transfer(due),
  )
  // Chia hai khoản: tiền mặt và chuyển khoản; giảm cả đơn
  await pay(
    owner,
    [
      [product('Phủ ceramic'), 1],
      [product('Trọn gói 7'), 1],
    ],
    { plate: '30A-555.12', name: 'Anh Hùng', phone: '0909888777', orderDiscount: 50_000 },
    (due) => [...cash(500_000), ...transfer(due - 500_000)],
  )
  // Thu ngân bán
  await pay(cashier, [[product('Trọn gói 4'), 1]], { plate: '51H-135.79' }, (due) => cash(due))
  await pay(
    cashier,
    [
      [product('Nhớt Shell HX7 4 lít'), 1],
      [product('Lọc gió điều hoà'), 1],
    ],
    {},
    (due) => cash(due),
  )

  // Ghi nợ: trả một phần hoặc chưa trả
  const debtOrder = (lines, customer) =>
    orderBody(lines, { name: customer.name, phone: customer.phone, plate: customer.plate })
  const taxi = { name: 'Taxi Hoàng Long', phone: '0903111222', plate: '51F-123.45' }
  await sellOnline(owner, debtOrder([[product('Trọn gói 4 Taxi'), 3]], taxi), [], taxiCompany.id)
  await sellOnline(
    owner,
    debtOrder([[product('Trọn gói 7 Taxi'), 2]], taxi),
    cash(40_000),
    taxiCompany.id,
  )
  const garageInfo = { name: 'Gara Anh Tuấn', phone: '0918333444', plate: '51A-678.90' }
  await sellOnline(
    owner,
    debtOrder(
      [
        [product('Nhớt Shell HX7 4 lít'), 2],
        [product('Lọc gió điều hoà'), 2],
      ],
      garageInfo,
    ),
    transfer(500_000),
    garage.id,
  )
  // Đơn sẽ bị huỷ (M09)
  const wrongOrder = await pay(
    owner,
    [[product('Trọn gói 16'), 1]],
    { plate: '61A-909.11' },
    (due) => cash(due),
  )
  await owner.post(`${api}/orders/${wrongOrder.id}/cancel-invoice`, { reason: 'Chọn nhầm loại xe' })
  console.log(
    '✓ Hoá đơn hôm nay: tiền thối, giảm giá, chia khoản, thu ngân bán, ghi nợ, một hoá đơn huỷ',
  )

  // Lưu tạm (M04): hai đơn đang rửa, một đơn lưu tạm rồi huỷ
  await owner.post(
    `${api}/orders/drafts`,
    orderBody(
      [
        [product('Trọn gói 7'), 1],
        [product('Xịt gầm'), 1],
      ],
      { plate: '59C-777.88' },
    ),
  )
  await cashier.post(
    `${api}/orders/drafts`,
    orderBody([[product('Xe máy'), 2]], { plate: '59X1-234.56' }),
  )
  const dropped = await owner.post(
    `${api}/orders/drafts`,
    orderBody([[product('Trọn gói 4'), 1]], { plate: '51K-102.03' }),
  )
  await owner.post(`${api}/orders/${dropped.id}/cancel-draft`, { reason: 'Khách đổi ý không rửa' })
  console.log('✓ Đơn lưu tạm')

  // --- Thu nợ (M22): taxi trả một phần, trừ hoá đơn cũ trước ---
  await owner.post(`${api}/debt-receipts`, {
    idempotencyKey: randomUUID(),
    customerId: taxiCompany.id,
    paymentMethodId: cashMethod.id,
    fundId: null,
    received: 200_000,
    allocationMode: 'OLDEST_FIRST',
  })
  console.log('✓ Phiếu thu nợ')

  // --- Phiếu quỹ (M12–M14) ---
  const fundEntry = (kind, amount, description, daysAgo, extra = {}) =>
    owner.post(`${api}/fund-entries`, {
      idempotencyKey: randomUUID(),
      kind,
      amount,
      fundId: cashFund.id,
      description,
      // Chạy trước 18 giờ thì phiếu hôm nay lấy giờ hiện tại: máy chủ từ chối giờ tương lai
      occurredAt: new Date(Math.min(vietnamTime(daysAgo, 18, 0), Date.now())).toISOString(),
      ...extra,
    })
  const expenseTypes = await owner.get(`${api}/expense-types`)
  const expense = (typeName) => ({
    expenseTypeId: expenseTypes.find((type) => type.name === typeName).id,
  })
  await fundEntry('OTHER_OUT', 450_000, 'Tháng 11', 5, expense('Tiền điện'))
  await fundEntry('OTHER_OUT', 180_000, 'Tháng 11', 5, expense('Tiền nước'))
  await fundEntry(
    'OTHER_OUT',
    120_000,
    'Nước rửa xe, khăn lau',
    3,
    expense('Nguyên liệu rửa xe'),
  )
  await fundEntry('OTHER_IN', 300_000, 'Bán ve chai, thùng nhớt cũ', 2)
  await fundEntry('FUND_TRANSFER', 1_000_000, 'Nộp tiền mặt vào tài khoản', 1, {
    toFundId: bankFund.id,
  })
  const mistake = await fundEntry('OTHER_OUT', 99_000, 'Ghi nhầm số tiền', 0, expense('Chi khác'))
  await owner.post(`${api}/fund-entries/${mistake.id}/cancel`, { reason: 'Ghi nhầm, đã ghi lại' })
  console.log('✓ Phiếu thu, chi, chuyển quỹ, một phiếu huỷ')

  // --- Kiểm kho (M24): đếm thiếu 1 chai nước hoa ---
  const stock = await owner.get(`${api}/stock?search=${encodeURIComponent('Nước hoa treo xe')}`)
  const bookQuantity = stock.items.find(
    (row) => row.productId === product('Nước hoa treo xe').id,
  ).stockQuantity
  await owner.post(`${api}/stock-documents`, {
    idempotencyKey: randomUUID(),
    kind: 'STOCKTAKE',
    note: 'Kiểm kho cuối ngày',
    lines: [
      {
        productId: product('Nước hoa treo xe').id,
        quantity: String(Number(bookQuantity) - 1),
        unitPrice: null,
        bookQuantity: String(bookQuantity),
      },
    ],
  })
  console.log('✓ Phiếu kiểm kho')

  console.log(
    '\nXong. Mở app để xem. Thu ngân mẫu đăng nhập bằng',
    cashierUsername,
    '/',
    cashierPassword,
  )
}

main().catch((error) => {
  console.error('\nLỗi:', error.message)
  process.exitCode = 1
})
