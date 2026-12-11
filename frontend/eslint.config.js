import js from '@eslint/js'
import { defineConfig, globalIgnores } from 'eslint/config'
import prettier from 'eslint-config-prettier/flat'
import reactHooks from 'eslint-plugin-react-hooks'
import reactRefresh from 'eslint-plugin-react-refresh'
import globals from 'globals'
import tseslint from 'typescript-eslint'
import { importBoundaries } from './eslint.boundaries.js'

export default defineConfig([
  globalIgnores(['dist', 'coverage']),
  {
    files: ['**/*.{ts,tsx,js}'],
    extends: [
      js.configs.recommended,
      // Bộ luật chặt có đọc kiểu: cấm any, bắt lỗi Promise bị bỏ quên... (CLAUDE.md, Clean code)
      tseslint.configs.strictTypeChecked,
      tseslint.configs.stylisticTypeChecked,
      reactHooks.configs.flat.recommended,
      reactRefresh.configs.vite,
    ],
    languageOptions: {
      globals: globals.browser,
      parserOptions: {
        projectService: true,
        tsconfigRootDir: import.meta.dirname,
      },
    },
  },
  ...importBoundaries,
  {
    // Hỏi vai trò qua hàm ở userRole.ts (canManageCarWash...), để thêm vai trò mới không sót chỗ
    // (kế hoạch module phòng trọ, L5)
    files: ['src/**/*.{ts,tsx}'],
    ignores: ['src/features/auth/userRole.ts'],
    rules: {
      'no-restricted-syntax': [
        'error',
        {
          selector: "BinaryExpression[operator=/^[!=]==?$/] > Literal[value='OWNER']",
          message: 'Hỏi vai trò qua hàm ở features/auth/userRole.ts, ví dụ canManageCarWash.',
        },
      ],
    },
  },
  // Để Prettier lo định dạng; tắt luật ESLint trùng việc
  prettier,
])
