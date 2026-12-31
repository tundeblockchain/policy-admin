import { expect } from '@playwright/test'
import { registerCustomer } from './customers.mjs'
import { signIn, signOut } from './journeys.mjs'

const button = (scope, name) => scope.getByRole('button', { name, exact: true })
const tab = (page) => page.getByRole('tab', { name: 'Relationships', exact: true })
const link = (page, name) => page.getByRole('link', { name })
const phoneViewport = { width: 360, height: 800 }
const dialog = (page) => page.getByRole('dialog')

async function save(page, method) {
  const response = page.waitForResponse(
    (res) => res.request().method() === method && res.url().includes('/personal-relationships'),
  )
  await button(dialog(page), 'Save relationship').click()
  expect((await response).status()).toBe(204)
  await expect(dialog(page)).toHaveCount(0)
}

export async function personalLinks(page, step) {
  step('register two fictional customers')
  await page.goto('/login')
  await signIn(page, 'staff', 200)
  await link(page, 'Customers').click()
  const parent = await registerCustomer(page, 'Alex', 'alex.link@example.test')
  await link(page, 'Back to search').click()
  const child = await registerCustomer(page, 'Pat', 'pat.link@example.test')
  const parentReference = new URL(parent).pathname.split('/').pop()

  step('search for a parent and add a dated link')
  await tab(page).click()
  const desktop = page.viewportSize()
  await page.setViewportSize(phoneViewport)
  await button(page, 'Add relationship').click()
  await dialog(page).getByLabel(/Find a customer/).fill(parentReference)
  await button(dialog(page), 'Search').click()
  await button(dialog(page), 'Select Alex Exampleton · ' + parentReference).click()
  await dialog(page).getByLabel(/Relationship type/).selectOption('Parent')
  await dialog(page).getByLabel(/Effective from/).fill('2025-01-01')
  await expect(dialog(page)).toBeInViewport()
  const fits = await dialog(page).evaluate((element) => element.scrollWidth <= element.clientWidth)
  expect(fits).toBe(true)
  await save(page, 'POST')
  await page.setViewportSize(desktop)
  await expect(page.getByText('Parent', { exact: true })).toBeVisible()
  await link(page, /Alex Exampleton/).click()
  await expect(page).toHaveURL(parent)

  step('amend the reciprocal child link from the other customer')
  await tab(page).click()
  await expect(page.getByText('Child', { exact: true })).toBeVisible()
  await button(page, 'Amend relationship with Pat Exampleton').click()
  await dialog(page).getByLabel(/Effective from/).fill('2025-02-01')
  await save(page, 'PUT')
  await expect(page.getByText(/From 1 February 2025/)).toBeVisible()
  await button(page, 'End relationship with Pat Exampleton').click()
  await dialog(page).getByLabel(/End date/).fill('2026-01-01')
  await save(page, 'PUT')

  step('verify the ended period after reload and deny broker access')
  await page.goto(child)
  await tab(page).click()
  await expect(page.getByText('Parent', { exact: true })).toBeVisible()
  await expect(page.getByText(/From 1 February 2025 · Ends 1 January 2026/)).toBeVisible()
  await signOut(page)
  await signIn(page, 'broker', 200)
  await link(page, 'Customers').click()
  const denied = page.waitForResponse('**/api' + new URL(child).pathname)
  await page.goto(child)
  expect((await denied).status()).toBe(404)
  await expect(tab(page)).toHaveCount(0)
  await expect(page.getByText(/Alex Exampleton|Pat Exampleton/)).toHaveCount(0)
}
