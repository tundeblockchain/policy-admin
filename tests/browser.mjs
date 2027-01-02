import { createRequire } from 'node:module'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { chromium } from '@playwright/test'
import { accountSwitch, denied, recovery } from './journeys.mjs'
import { administration } from './administration.mjs'
import { formulas } from './formulas.mjs'
import { quotations } from './quotations.mjs'
import { applications } from './applications.mjs'
import { questionnaires } from './questionnaires.mjs'
import { rates } from './rates.mjs'
import { products } from './products.mjs'
import { merges } from './merges.mjs'
import { authority } from './authority.mjs'
import { personalLinks } from './personalLinks.mjs'
import { customers } from './customers.mjs'
import { decisions } from './decisions.mjs'
import { approvals } from './approvals.mjs'

const api = process.env.PAS_TEST_API
const emulator = process.env.PAS_TEST_AUTH
if (!/^http:\/\/127\.0\.0\.1:\d+$/.test(api) || !/^\d+$/.test(emulator) || !process.env.PAS_TEST_PASSWORD) {
  throw new Error('Run dotnet test tests/Acceptance.slnx to provision a local stack')
}

const frontend = new URL('../frontend/', import.meta.url)
const resolve = createRequire(new URL('package.json', frontend)).resolve
const { createServer } = await import(pathToFileURL(resolve('vite')).href)
const server = await createServer({
  root: fileURLToPath(frontend),
  envFile: false,
  logLevel: 'silent',
  server: { host: '127.0.0.1', port: 0, hmr: false, proxy: { '/api/': api } },
})
let browser
let stage = 'Start Vite and Playwright'
try {
  await server.listen()
  const baseURL = 'http://127.0.0.1:' + server.httpServer.address().port
  browser = await chromium.launch(process.env.PAS_TEST_EDGE === '1' ? { channel: 'msedge' } : {})
  let ratedProduct
  for (const journey of [denied, accountSwitch, recovery, approvals, decisions, customers, personalLinks, authority, administration, merges, products, rates, questionnaires, formulas, quotations, applications]) {
    stage = journey.name
    const context = await browser.newContext({ baseURL, serviceWorkers: 'block' })
    try {
      await context.route('**/*', (route) => {
        const url = new URL(route.request().url())
        if (url.origin === baseURL) return route.continue()
        if (url.origin !== 'http://127.0.0.1:9099') return route.abort()
        url.port = emulator
        return route.continue({ url: url.href })
      })
      const page = await context.newPage()
      page.setDefaultTimeout(20000)
      const result = await journey(page, (step) => {
        stage = journey.name + ' / ' + step
      }, journey === questionnaires ? ratedProduct : undefined)
      if (journey === rates) ratedProduct = result
      console.log('Passed', journey.name)
    } finally {
      await context.close()
    }
  }
} catch (error) {
  // Playwright call logs can contain form input, headers or page content.
  const location = error.stack?.match(/(?:underwriting|applications|quotations|formulas|questionnaireReview|questionnaires|publications|rates|products|personalLinks|merges|authority|administration|journeys|browser|decisions|approvals|customers)\.mjs:\d+:\d+/)?.[0]
  console.error('Journey failed at', stage, error.name, location ?? 'unknown step')
  process.exitCode = 1
} finally {
  await browser?.close()
  await server.close()
}
