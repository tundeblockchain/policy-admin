// Paths belong to the proposed merge, independent of branch names or PR labels.
export function qualityScope(event, paths) {
  if (event !== 'pull_request' || paths.length === 0) return 'full'

  const layers = new Set()
  for (const path of paths) {
    if (path.startsWith('docs/') || ['README.md', 'AGENTS.md', 'tests/README.md'].includes(path)) continue
    if (path.startsWith('frontend/')) layers.add('frontend')
    else if (/^tests\/[^/]+\.mjs$/.test(path) || path === 'tests/BrowserTests.cs') layers.add('browser')
    else if (path.startsWith('database/') || path === 'tests/DatabaseTests.cs')
      layers.add('database')
    // Database.cs also provisions API logins and grants, exercised by integration tests.
    else if (path.startsWith('backend/') || /^tests\/[^/]+\.cs$/.test(path)) layers.add('backend')
    // Build tooling and unrecognised paths may affect the whole stack.
    else return 'full'
  }

  if (layers.has('browser')) {
    if (layers.has('backend') || layers.has('database')) return 'full'
    return layers.has('frontend') ? 'frontend-browser' : 'browser'
  }
  if (layers.has('frontend')) return layers.size === 1 ? 'frontend' : 'full'
  // Backend integration tests already include the database suite.
  if (layers.has('backend')) return 'backend'
  return layers.has('database') ? 'database' : 'repository'
}

export function suites(scope) {
  return {
    frontend: ['frontend', 'frontend-browser', 'full'].includes(scope),
    browser: ['browser', 'frontend-browser', 'full'].includes(scope),
    dotnet: ['backend', 'database', 'browser', 'frontend-browser', 'full'].includes(scope),
  }
}
