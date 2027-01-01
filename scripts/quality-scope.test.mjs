import assert from 'node:assert/strict'
import test from 'node:test'
import { qualityScope, suites } from './quality-scope.mjs'

const cases = [
  ['frontend', ['frontend/src/screens/Quotes.tsx', 'docs/engineering/checks.md']],
  ['frontend', ['frontend/package-lock.json']],
  ['backend', ['backend/PolicyAdmin.Api/Program.cs', 'tests/FormulaTests.cs']],
  ['backend', ['backend/PolicyAdmin.Repository/Models/Model.cs', 'database/baseline.xml']],
  ['database', ['database/baseline.xml', 'tests/DatabaseTests.cs']],
  ['backend', ['database/baseline.xml', 'tests/Database.cs', 'tests/DatabaseTests.cs']],
  ['repository', ['README.md', 'docs/engineering/team.md']],
  ['full', ['frontend/a.ts', 'backend/b.cs']],
  ['browser', ['tests/BrowserTests.cs']],
  ['frontend-browser', ['tests/applications.mjs', 'frontend/a.ts']],
  ['full', ['tests/applications.mjs', 'backend/b.cs']],
  ['full', ['.github/workflows/quality.yml']],
  ['full', ['scripts/quality-scope.mjs']],
  ['full', ['unrecognised']],
  ['full', []],
]

for (const [expected, paths] of cases) {
  test(expected + ' for ' + paths.join(', '), () => {
    assert.equal(qualityScope('pull_request', paths), expected)
    assert.equal(qualityScope('push', paths), 'full')
  })
}

test('unrelated tooling is excluded and browser fixtures get both runtimes', () => {
  assert.deepEqual(suites('frontend'), { frontend: true, browser: false, dotnet: false })
  for (const scope of ['backend', 'database'])
    assert.deepEqual(suites(scope), { frontend: false, browser: false, dotnet: true })
  assert.deepEqual(suites('repository'), { frontend: false, browser: false, dotnet: false })
  assert.deepEqual(suites('browser'), { frontend: false, browser: true, dotnet: true })
  for (const scope of ['frontend-browser', 'full'])
    assert.deepEqual(suites(scope), { frontend: true, browser: true, dotnet: true })
})
