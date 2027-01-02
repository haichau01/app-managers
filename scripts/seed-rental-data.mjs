// Dữ liệu mẫu nhà trọ trên BỘ THỬ, để thử xoá một nhà trọ (PF25) mà các nhà trọ khác không đổi số.
// Tạo ba nhà trọ THA, THB, THC: phòng, khách, cọc, hoá đơn hai tháng trước, thu tiền, nợ, trả phòng, chi phí, chuyển quỹ cho nhau.
// Chỉ gọi API như app thật. Chạy lại thì chỉ tạo nhà trọ còn thiếu.
//
// Chạy ở thư mục gốc repo:
//   $env:NODE_EXTRA_CA_CERTS = "caddy-root.crt"
//   node scripts/seed-rental-data.mjs          tạo dữ liệu, rồi ghi lại số liệu của mọi nhà trọ
//   node scripts/seed-rental-data.mjs check    so số liệu hiện tại với lần ghi trước, sau khi xoá thử một nhà trọ
// Hỏi tên đăng nhập, mật khẩu cấp cao nhất (hoặc đặt ADMIN_USERNAME, ADMIN_PASSWORD). Địa chỉ khác thì đặt BASE_URL.
import { randomUUID } from 'node:crypto'
import { readFile, writeFile } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { createInterface } from 'node:readline/promises'

const baseUrl = (process.env.BASE_URL ?? 'https://localhost:8443').replace(/\/$/, '')
const snapshotFile = join(tmpdir(), 'app-managers-rental-snapshot.json')
const managerUsername = 'quanly.tha'
const managerPassword = 'quanly2026'

// Số tiền mỗi nhà trọ khác hẳn nhau, lẫn số của nhau là thấy ngay
const properties = [
  { code: 'THA', name: 'Nhà trọ thử A', rent: 1_000_000, transfer: 110_000, tenants: ['Nguyễn An', 'Trần Ánh', 'Lê Anh'] },
  { code: 'THB', name: 'Nhà trọ thử B', rent: 2_000_000, transfer: 220_000, tenants: ['Phạm Bình', 'Hoàng Bích', 'Vũ Bảo'] },
  { code: 'THC', name: 'Nhà trọ thử C', rent: 3_000_000, transfer: 330_000, tenants: ['Đặng Cường', 'Bùi Chi', 'Đỗ Công'] },
]

let cookie = ''

async function call(method, path, body) {
  const response = await fetch(baseUrl + path, {
    method,
    headers: { 'Content-Type': 'application/json', Origin: baseUrl, Cookie: cookie },
    body: body === undefined ? undefined : JSON.stringify(body),
  })
  const setCookies = response.headers.getSetCookie()
  if (setCookies.length > 0) {
    cookie = setCookies.map((value) => value.split(';')[0]).join('; ')
  }
  const text = await response.text()
  if (!response.ok) {
    throw new Error(`${method} ${path} -> ${response.status} ${text}`)
  }
  return text === '' ? null : JSON.parse(text)
}

const get = (path) => call('GET', path)
const post = (path, body) => call('POST', path, body)
const withKey = (body) => ({ idempotencyKey: randomUUID(), ...body })

/** Tháng trước tháng này, theo giờ Việt Nam: "2026-12". */
function monthBefore(count) {
  const date = new Date(Date.now() + 7 * 60 * 60 * 1000)
  date.setUTCDate(1)
  date.setUTCMonth(date.getUTCMonth() - count)
  return date.toISOString().slice(0, 7)
}

const firstMonth = monthBefore(2)
const secondMonth = monthBefore(1)

async function createProperty({ code, name, rent, tenants }) {
  const { id } = await post('/api/rental/admin/properties', {
    code,
    name,
    address: null,
    electricityPrice: 3_500,
    waterPricing: 'PER_CUBIC_METER',
    waterPrice: 20_000,
  })
  const path = `/api/rental/properties/${id}`
  const [cash] = await get(`${path}/funds`)

  const leases = []
  for (const [index, fullName] of tenants.entries()) {
    const room = await post(`${path}/rooms`, { code: `10${index + 1}`, rent, maxOccupants: 3, isUnderRepair: false })
    const tenant = await post(`${path}/tenants`, withKey({ fullName }))
    const lease = await post(
      `${path}/rooms/${room.id}/leases`,
      withKey({
        mainTenantId: tenant.id,
        depositFundId: cash.id,
        startDate: `${firstMonth}-01`,
        rent,
        depositAmount: 2 * rent,
        occupantCount: 1,
        vehicleCount: 0,
        electricityReading: '100',
        waterReading: '10',
      }),
    )
    leases.push(lease.id)
  }

  const readingsOf = (leaseIds, electricity, water) =>
    leaseIds.map((leaseId) => ({ leaseId, electricity: { reading: electricity }, water: { reading: water } }))
  const collect = (leaseId, amount) =>
    post(`${path}/leases/${leaseId}/rent-receipts`, withKey({ amount, fundId: cash.id }))

  // Tháng đầu: tiền phòng + 50 số điện + 5 khối nước. Phòng 101 trả đủ, 102 còn nợ, 103 trả phòng giữa tháng sau
  const firstBill = rent + 50 * 3_500 + 5 * 20_000
  await post(`${path}/bills`, { period: firstMonth, readings: readingsOf(leases, '150', '15') })
  await collect(leases[0], firstBill)
  await collect(leases[1], firstBill - 300_000)
  await collect(leases[2], firstBill)
  await post(`${path}/bills`, { period: secondMonth, readings: readingsOf(leases.slice(0, 2), '200', '20') })

  const moveOut = { moveOutDate: `${secondMonth}-10`, electricity: { reading: '160' }, water: { reading: '16' }, adjustments: [] }
  const { refundAmount } = await post(`${path}/leases/${leases[2]}/move-out/preview`, moveOut)
  await post(`${path}/leases/${leases[2]}/move-out`, withKey({ ...moveOut, refundAmount, remainingDebt: 0, refundFundId: cash.id }))
  await post(`${path}/fund-entries`, withKey({ kind: 'EXPENSE', amount: rent / 10, fundId: cash.id, description: 'Sửa ống nước' }))
  return id
}

async function seed() {
  const existing = new Map((await get('/api/rental/admin/properties')).map((property) => [property.code, property.id]))
  const added = properties.filter(({ code }) => !existing.has(code))
  for (const property of added) {
    existing.set(property.code, await createProperty(property))
    console.log(`Đã tạo ${property.name} (${property.code}).`)
  }

  // Chuyển vòng A → B → C → A: xoá nhà nào thì cũng có phiếu chuyển quỹ nối sang hai nhà còn lại
  for (const property of added) {
    const next = properties[(properties.indexOf(property) + 1) % properties.length]
    const [[from], [to]] = await Promise.all(
      [property, next].map(({ code }) => get(`/api/rental/properties/${existing.get(code)}/funds`)),
    )
    await post(
      `/api/rental/properties/${existing.get(property.code)}/fund-entries`,
      withKey({ kind: 'FUND_TRANSFER', amount: property.transfer, fundId: from.id, toFundId: to.id, description: `Chuyển từ ${property.code} sang ${next.code}` }),
    )
  }

  const managers = await get('/api/rental/admin/managers')
  if (!managers.some(({ username }) => username === managerUsername)) {
    await post('/api/rental/admin/managers', {
      propertyId: existing.get('THA'),
      username: managerUsername,
      lastName: 'Quản lý',
      firstName: 'Nhà A',
      password: managerPassword,
    })
    console.log(`Đã tạo quản lý nhà trọ THA: ${managerUsername} / ${managerPassword}`)
  }

  const snapshot = await readSnapshot()
  await writeFile(snapshotFile, JSON.stringify(snapshot))
  console.log('\nSố liệu từng nhà trọ, đã ghi lại để so sau khi xoá:')
  console.table(snapshot.map(summaryOf))
  console.log('Giờ xoá thử một nhà trọ trong app, rồi chạy: node scripts/seed-rental-data.mjs check')
}

async function readSnapshot() {
  const snapshot = []
  for (const { id, code, name } of await get('/api/rental/admin/properties')) {
    const path = `/api/rental/properties/${id}`
    const rooms = await get(`${path}/rooms`)
    snapshot.push({
      id,
      code,
      name,
      parts: {
        'cài đặt': await get(path),
        'phí dịch vụ': await get(`${path}/service-fees`),
        phòng: rooms,
        'hợp đồng, cọc, nợ': await Promise.all(rooms.map((room) => get(`${path}/rooms/${room.id}`))),
        'khách thuê': await get(`${path}/tenants`),
        'số dư quỹ': await get(`${path}/funds`),
        'sổ quỹ': await get(`${path}/fund-entries`),
        [`hoá đơn ${firstMonth}`]: await get(`${path}/bills?period=${firstMonth}`),
        [`hoá đơn ${secondMonth}`]: await get(`${path}/bills?period=${secondMonth}`),
        [`báo cáo ${firstMonth}`]: await get(`${path}/report?period=${firstMonth}`),
        [`báo cáo ${secondMonth}`]: await get(`${path}/report?period=${secondMonth}`),
        'báo cáo tháng này': await get(`${path}/report?period=${monthBefore(0)}`),
      },
    })
  }
  return snapshot
}

function summaryOf({ code, name, parts }) {
  const reports = [parts[`báo cáo ${firstMonth}`], parts[`báo cáo ${secondMonth}`]]
  const format = (amount) => amount.toLocaleString('vi-VN')
  return {
    Mã: code,
    Tên: name,
    Phòng: parts['phòng'].length,
    [`Doanh thu ${firstMonth}`]: format(reports[0].revenue.total),
    [`Doanh thu ${secondMonth}`]: format(reports[1].revenue.total),
    'Còn nợ': format(reports[0].debtAmount + reports[1].debtAmount),
    'Cọc giữ': format(reports[1].depositHeld),
    'Số dư quỹ': format(parts['số dư quỹ'].reduce((total, fund) => total + fund.balance, 0)),
  }
}

async function check() {
  const before = JSON.parse(await readFile(snapshotFile, 'utf8').catch(() => {
    throw new Error('Chưa có số liệu để so. Chạy script không có chữ check trước.')
  }))
  const after = new Map((await readSnapshot()).map((property) => [property.id, property]))
  console.table([...after.values()].map(summaryOf))

  for (const { id, code, name, parts } of before) {
    const now = after.get(id)
    if (now === undefined) {
      console.log(`ĐÃ XOÁ     ${code} ${name}`)
      continue
    }
    const changed = Object.keys(parts).filter((part) => JSON.stringify(parts[part]) !== JSON.stringify(now.parts[part]))
    console.log(changed.length === 0 ? `KHÔNG ĐỔI  ${code} ${name}` : `CÓ ĐỔI     ${code} ${name}: ${changed.join(', ')}`)
    if (changed.length > 0) {
      process.exitCode = 1
    }
  }
}

async function ask(question) {
  const prompt = createInterface({ input: process.stdin, output: process.stdout })
  const answer = await prompt.question(question)
  prompt.close()
  return answer.trim()
}

const username = process.env.ADMIN_USERNAME ?? (await ask('Tên đăng nhập cấp cao nhất: '))
const password = process.env.ADMIN_PASSWORD ?? (await ask('Mật khẩu (hiện trên màn hình): '))
await post('/api/auth/login', { username, password, installationId: randomUUID(), deviceName: 'Script dữ liệu mẫu nhà trọ' })
await (process.argv[2] === 'check' ? check() : seed())
