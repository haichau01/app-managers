// @vitest-environment node
import { ESLint } from 'eslint'
import tseslint from 'typescript-eslint'
import { describe, expect, it } from 'vitest'
import { importBoundaries } from './eslint.boundaries.js'

// Chỉ chạy luật ranh giới, không cần thông tin kiểu nên file thử không phải có thật
const eslint = new ESLint({
  cwd: import.meta.dirname,
  overrideConfigFile: true,
  overrideConfig: [
    { files: ['**/*.ts'], languageOptions: { parser: tseslint.parser } },
    ...importBoundaries,
  ],
})

async function restrictedImportCount(filePath: string, importPath: string): Promise<number> {
  const [result] = await eslint.lintText(
    `import { value } from '${importPath}'\nexport { value }\n`,
    {
      filePath,
    },
  )
  return (
    result?.messages.filter((message) => message.ruleId === 'no-restricted-imports').length ?? 0
  )
}

describe('ranh giới import (mục 8 thiết kế source base)', () => {
  it.each([
    ['src/shared/api/example.ts', '../../app/routes', 'shared import app'],
    ['src/shared/api/example.ts', '../../features/auth/userRole', 'shared import features'],
    ['src/features/car-wash/catalog/example.ts', '../../../app/pages', 'feature import app'],
    ['src/features/auth/example.ts', '../car-wash/sales/index', 'auth import car-wash'],
    ['src/features/settings/example.ts', '../car-wash/catalog/api', 'settings import car-wash'],
    ['src/features/auth/example.ts', '../rental/RentalHomePage', 'auth import rental'],
    [
      'src/features/car-wash/sales/example.ts',
      '../../rental/RentalHomePage',
      'car-wash import rental',
    ],
    ['src/features/rental/example.ts', '../car-wash/sales/index', 'rental import car-wash'],
    ['src/features/rental/example.ts', '../../app/pages', 'rental import app'],
  ])('chặn %s → %s (%s)', async (filePath, importPath) => {
    expect(await restrictedImportCount(filePath, importPath)).toBe(1)
  })

  it.each([
    ['src/app/routes.tsx', '../features/auth/userRole'],
    ['src/app/routes.tsx', '../shared/homePath'],
    ['src/features/car-wash/catalog/example.ts', '../../../shared/api/httpClient'],
    ['src/features/car-wash/catalog/example.ts', '../../auth/userRole'],
    ['src/features/rental/example.ts', '../auth/LogoutButton'],
    ['src/app/routes.tsx', '../features/rental/RentalHomePage'],
    ['src/shared/api/example.ts', 'react-router'],
  ])('cho phép %s → %s', async (filePath, importPath) => {
    expect(await restrictedImportCount(filePath, importPath)).toBe(0)
  })
})
