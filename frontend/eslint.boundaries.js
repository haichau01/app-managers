/**
 * Chiều import giữa các phần của React (mục 8 thiết kế source base):
 * - shared không dùng app hay features
 * - features không dùng app (app lắp features, không có chiều ngược)
 * - phần chung (auth, settings) không dùng car-wash
 * Luật so theo tên thư mục trong đường dẫn import, nên bắt được cả đường tương đối. Test ở eslint.boundaries.test.ts.
 */

const appFolder = {
  regex: '(^|/)app(/|$)',
  message: 'Chỉ app lắp các phần lại; phần khác không import app.',
}
const featuresFolder = {
  regex: '(^|/)features(/|$)',
  message: 'shared dùng chung cho mọi feature nên không import feature nào.',
}
const carWashFolder = {
  regex: '(^|/)car-wash(/|$)',
  message:
    'Phần chung (auth, settings) không import car-wash; app nối hai bên qua kiểu khai ở phần chung.',
}

/**
 * @param {...{ regex: string, message: string }} patterns
 * @returns {import('eslint').Linter.RulesRecord}
 */
function restrictImports(...patterns) {
  return { 'no-restricted-imports': ['error', { patterns }] }
}

// Khối sau ghi đè khối trước với cùng file, nên khối hẹp hơn liệt kê lại đủ luật của nó
/** @type {import('eslint').Linter.Config[]} */
export const importBoundaries = [
  { files: ['src/shared/**'], rules: restrictImports(appFolder, featuresFolder) },
  { files: ['src/features/**'], rules: restrictImports(appFolder) },
  {
    files: ['src/features/auth/**', 'src/features/settings/**'],
    rules: restrictImports(appFolder, carWashFolder),
  },
]
