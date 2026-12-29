import js from '@eslint/js'
import { defineConfig } from 'eslint/config'
import ts from 'typescript-eslint'
import hooks from 'eslint-plugin-react-hooks'
import react from 'eslint-plugin-react'
import accessibility from 'eslint-plugin-jsx-a11y'
import testing from 'eslint-plugin-testing-library'

const effects = ['useEffect', 'useLayoutEffect']
const restricted = (selector, message) => ({ selector, message })
export default defineConfig(
  { ignores: ['dist/**', 'coverage/**'] },
  {
    files: ['**/*.{js,mjs,cjs,jsx,ts,tsx,mts,cts}'],
    extends: [js.configs.recommended],
    linterOptions: { noInlineConfig: true },
    rules: { 'max-lines': ['error', 150], 'no-console': 'error' },
  },
  {
    files: ['**/*.{ts,tsx}'],
    extends: [ts.configs.recommendedTypeChecked],
    languageOptions: { parserOptions: { projectService: true, tsconfigRootDir: import.meta.dirname } },
    rules: {
      '@typescript-eslint/no-non-null-assertion': 'error',
      '@typescript-eslint/no-unsafe-type-assertion': 'error',
      '@typescript-eslint/switch-exhaustiveness-check': 'error',
    },
  },
  {
    files: ['src/**/*.{js,jsx,ts,tsx}'],
    extends: [accessibility.flatConfigs.recommended],
    plugins: { 'react-hooks': hooks, react },
    rules: {
      'react-hooks/rules-of-hooks': 'error',
      'react-hooks/exhaustive-deps': 'error',
      'react/no-danger': 'error',
      'react/jsx-key': 'error',
      'no-restricted-imports': [
        'error',
        {
          paths: [
            {
              name: 'react',
              importNames: effects,
              message: 'Use derived values, event handlers, callback refs or useSyncExternalStore.',
            },
          ],
        },
      ],
      'no-restricted-properties': [
        'error',
        ...effects.map((property) => ({ property, message: 'Avoid effect hooks.' })),
      ],
      'no-restricted-syntax': [
        'error',
        restricted('ExportDefaultDeclaration', 'Use named exports.'),
        restricted('JSXAttribute[name.name="style"]', 'Use the theme or sx.'),
        restricted('CallExpression[callee.name=/^use(Layout)?Effect$/]', 'Avoid effect hooks.'),
      ],
    },
  },
  { files: ['src/**/*.{jsx,tsx}'], rules: { 'no-restricted-globals': ['error', 'fetch'] } },
  { files: ['src/**/*.{test,spec}.{js,jsx,ts,tsx}'], extends: [testing.configs['flat/react']] },
)
