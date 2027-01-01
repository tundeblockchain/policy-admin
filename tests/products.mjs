import { expect } from '@playwright/test'
import { signIn, signOut } from './journeys.mjs'

const button = (page, name) => page.getByRole('button', { name, exact: true })
const link = (page, name) => page.getByRole('link', { name, exact: true })

export async function grantConfiguration(page, permission, path, ...additional) {
  await page.goto('/login')
  await signIn(page, 'broker', 200)
  await page.goto(path)
  await expect(page.getByRole('heading', { name: 'Access denied' })).toBeVisible()
  await signOut(page)

  await signIn(page, 'admin', 200)
  await link(page, 'Roles').click()
  await button(page, 'Edit Staff').click()
  for (const name of [permission, ...additional])
    await page.getByRole('checkbox', { name, exact: true }).check()
  await button(page, 'Save changes').click()
  await expect(page.getByRole('dialog')).toHaveCount(0)
  await signOut(page)
  await signIn(page, 'staff', 200)
}

export async function saveProduct(page, effectiveFrom) {
  await link(page, 'Product versions').click()
  await button(page, 'New version').click()
  await page.getByLabel(/Effective from/).fill(effectiveFrom)
  for (const field of [/Minimum entry age/, /Maximum entry age/]) await page.getByLabel(field).fill('35')
  for (const field of [/Minimum term/, /Maximum term/]) await page.getByLabel(field).fill('20')
  await page.getByLabel('Accelerated critical illness').uncheck()
  await page.getByLabel('Additional critical illness').uncheck()
  await page.getByLabel(/Cover band codes/).fill('A')
  const created = page.waitForResponse('**/api/product-versions')
  await button(page, 'Save draft').click()
  const response = await created
  expect(response.status()).toBe(201)
  await expect(page.getByText('Draft saved.')).toBeVisible()
  return (await response.json()).productVersionId
}

export async function products(page, step) {
  step('deny broker access and grant product management to staff')
  await grantConfiguration(page, 'products.manage', '/products')
  step('save an open-ended version supporting single and joint lives')
  const id = await saveProduct(page, '2030-07-01')
  step('check the persisted configuration after reload')
  await page.reload()
  await expect(page.getByText(/Product version PRD-/)).toBeVisible()
  await expect(page.getByText(id, { exact: false })).toHaveCount(0)
  await expect(page.getByRole('heading', { name: 'From 1 July 2030' })).toBeVisible()
  await expect(page.getByText('Draft', { exact: true })).toBeVisible()
  await expect(page.getByText(/Single life · Joint first death/)).toBeVisible()
  await expect(page.getByText('Cover bands A · 8 decimal places · Zero rates blocked')).toBeVisible()
  await signOut(page)
}
