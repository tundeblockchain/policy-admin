import { expect } from '@playwright/test'
import { signOut } from './journeys.mjs'
import { grantConfiguration } from './products.mjs'

export async function quotations(page, step) {
  step('verify permissions before calculating a quick quote')
  await grantConfiguration(page, 'quotes.calculate', '/quotes', 'quotes.breakdown')
  await page.goto('/quotes')
  await expect(page.getByRole('heading', { name: 'Saved quotes' })).toBeVisible()
  await page.getByRole('link', { name: 'New quote', exact: true }).click()
  await page.getByLabel(/Cover basis/).selectOption('Single')
  await page.getByLabel(/Proposed start date/).fill('2031-01-01')
  await page.getByLabel(/Term \(years\)/).fill('20')
  await page.getByLabel(/Payment frequency/).selectOption('Monthly')
  await page.getByLabel(/First date of birth/).fill('1996-01-01')
  await page.getByLabel(/First smoking status/).selectOption('no')
  await page.getByLabel(/Life cover \(£/).fill('280000')
  await page.getByLabel(/Critical illness/).selectOption('None')
  step('use the approved formula and rates without choosing a version or band manually')
  const priced = page.waitForResponse('**/api/quotes')
  await page.getByRole('button', { name: 'Calculate quote' }).click()
  expect((await priced).status()).toBe(200)
  await expect(page.getByRole('heading', { name: /^QUO-\d+$/ })).toBeVisible()
  await expect(page.getByText('£360.00 annually')).toBeVisible()
  await expect(page.getByText('Final payment · £30.00')).toBeVisible()
  await expect(page.getByRole('heading', { name: 'Premium breakdown' })).toBeVisible()
  const source = await page.getByRole('heading', { name: /^QUO-\d+$/ }).innerText()
  await savedQuotes(page, step, source)
  await signOut(page)
}

async function savedQuotes(page, step, source) {
  const link = (name) => page.getByRole('link', { name, exact: true })
  const button = (name) => page.getByRole('button', { name, exact: true })
  step('reopen a saved quick quote and duplicate without converting it')
  await link('Back to saved quotes').click()
  await link(source).getByText(/life cover/).click()
  await expect(page.getByRole('heading', { name: 'Quote 360°' })).toBeVisible()
  await expect(button('Convert to application')).toHaveCount(0)
  await button('Duplicate').click()
  const duplicated = page.waitForResponse('**/api/quotes/' + source + '/duplicate')
  await button('Confirm duplicate').click()
  const response = await duplicated
  expect(response.ok()).toBe(true)
  const { quote } = await response.json()
  expect(quote.reference).not.toBe(source)
  expect(quote.annualGbp).toBe(360)
  await expect(page.getByRole('heading', { name: quote.reference, exact: true })).toBeVisible()
  step('compare both independent records after reload')
  await link('Back to saved quotes').click()
  await expect(link(source)).toBeVisible()
  await page.reload()
  for (const reference of [source, quote.reference]) {
    await page.getByRole('checkbox', { name: 'Compare ' + reference, exact: true }).check()
  }
  await button('Compare selected').click()
  await expect(page.getByRole('heading', { name: 'Compare quotes' })).toBeVisible()
}
