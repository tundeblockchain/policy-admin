import { expect } from '@playwright/test'
import { signIn, signOut } from './journeys.mjs'

const button = (page, name) => page.getByRole('button', { name, exact: true })
const link = (page, name) => page.getByRole('link', { name })
const tab = (page, name) => page.getByRole('tab', { name, exact: true })
const email = 'rowan@example.test'

async function overview(page) {
  await expect(page.getByRole('tablist', { name: 'Customer 360°' })).toBeVisible()
  await expect(tab(page, 'Overview')).toHaveAttribute('aria-selected', 'true')
  await expect(page.getByText(email, { exact: true })).toBeVisible()
  const relationships = page.waitForResponse('**/api/customers/*/relationships')
  await tab(page, 'Relationships').click()
  const result = await relationships
  expect(result.status()).toBe(200)
  expect(await result.json()).toEqual([])
  for (const name of ['Relationships', 'Linked records', 'Notes', 'Attachments']) {
    if (name !== 'Relationships') await tab(page, name).click()
    await expect(tab(page, name)).toHaveAttribute('aria-selected', 'true')
    await expect(page.getByText('No ' + name.toLowerCase() + ' to show.')).toBeVisible()
  }
  await tab(page, 'Overview').click()
}

async function address(page, line, start) {
  await page.getByLabel(/Address line 1/).fill(line)
  await page.getByLabel(/Town or city/).fill('London')
  await page.getByLabel(/Postcode/).fill('SW1A 1AA')
  await page.getByLabel(/^Country\s*\*?$/).fill('United Kingdom')
  await page.getByLabel(/Effective from/).fill(start)
}

export async function registerCustomer(page, givenName, contactEmail, birth = '1985-03-01') {
  await button(page, 'Register customer').click()
  await page.getByLabel(/Title/).selectOption('Dr')
  await page.getByLabel(/Given names/).fill(givenName)
  await page.getByLabel(/Surname/).fill('Exampleton')
  await page.getByLabel(/Date of birth/).fill(birth)
  await page.getByLabel(/Nationality/).fill('British')
  await page.getByLabel(/Country of birth/).selectOption('United Kingdom')
  await page.getByLabel(/Country of residence/).selectOption('United Kingdom')
  await page.getByLabel(/Employment status/).fill('Employed')
  await page.getByLabel('Email address', { exact: true }).fill(contactEmail)
  await address(page, '1 Example Street', '2025-01-01')
  await button(page, 'Save customer').click()
  await expect(page.getByRole('heading', { name: givenName + ' Exampleton', exact: true })).toBeVisible()
  const url = page.url()
  expect(url).toMatch(/\/customers\/CUS-\d+$/)
  return url
}

export async function customers(page, step) {
  step('register an individual with a manual address')
  await page.goto('/login')
  await signIn(page, 'staff', 200)
  await link(page, 'Customers').click()
  const url = await registerCustomer(page, 'Rowan', email)

  step('show contact details and empty Customer 360 sections')
  await overview(page)

  step('record a move and verify history after reload')
  await button(page, 'Change address').click()
  await address(page, '2 Example Street', '2025-06-01')
  await button(page, 'Save address').click()
  await expect(page.getByText(/2 Example Street/)).toBeVisible()
  await page.reload()
  await expect(page.getByText(email, { exact: true })).toBeVisible()
  await expect(page.getByText(/1 Example Street/)).toBeVisible()
  await expect(page.getByText(/2 Example Street/)).toBeVisible()
  await link(page, 'Back to search').click()
  await page.getByLabel(/Search by name or reference/).fill('Exampleton')
  await button(page, 'Search').click()
  await expect(link(page, /Rowan Exampleton/)).toHaveAttribute('href', new URL(url).pathname)
  await signOut(page)

  step('deny broker access to the unassigned customer')
  await signIn(page, 'broker', 200)
  await link(page, 'Customers').click()
  await expect(button(page, 'Register customer')).toHaveCount(0)
  const response = page.waitForResponse('**/api/customers/CUS-*')
  await page.goto(url)
  expect((await response).status()).toBe(404)
  await expect(page.getByText(/Exampleton/)).toHaveCount(0)
  await expect(page.getByText(email)).toHaveCount(0)
  await expect(page.getByRole('tablist', { name: 'Customer 360°' })).toHaveCount(0)
}
