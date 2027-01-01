import { expect } from '@playwright/test'
import { signOut } from './journeys.mjs'
import { grantConfiguration } from './products.mjs'

export async function quotations(page, step) {
  step('verify permissions before calculating a quick quote')
  await grantConfiguration(page, 'quotes.calculate', '/quotes', 'quotes.breakdown')
  await page.goto('/quotes')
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
  await signOut(page)
}
