import { expect } from '@playwright/test'
import { signIn, signOut } from './journeys.mjs'

const button = (page, name) => page.getByRole('button', { name, exact: true })
const link = (page, name) => page.getByRole('link', { name, exact: true })

async function register(page, email, previous) {
  await button(page, 'Register customer').click()
  await page.getByLabel(/Title/).selectOption('Dr')
  await page.getByLabel(/Given names/).fill('Riley')
  await page.getByLabel(/Surname/).fill('Duplicate')
  await page.getByLabel(/Date of birth/).fill('1991-01-01')
  await page.getByLabel(/Nationality/).fill('British')
  await page.getByLabel(/Country of birth/).selectOption('United Kingdom')
  await page.getByLabel(/Country of residence/).selectOption('United Kingdom')
  await page.getByLabel(/Employment status/).fill('Employed')
  await page.getByLabel('Email address', { exact: true }).fill(email)
  await page.getByLabel(/Address line 1/).fill('1 Example Street')
  await page.getByLabel(/Town or city/).fill('London')
  await page.getByLabel(/Postcode/).fill('ZZ1 1ZZ')
  await page.getByLabel(/^Country\s*\*?$/).fill('United Kingdom')
  await page.getByLabel(/Effective from/).fill('2025-01-01')
  await button(page, 'Save customer').click()
  if (previous) {
    await expect(button(page, 'Open Riley Duplicate · ' + previous)).toBeVisible()
    await button(page, 'Create separate customer').click()
  }
  await expect(page.getByRole('heading', { name: 'Riley Duplicate' })).toBeVisible()
  const reference = new URL(page.url()).pathname.split('/').pop()
  expect(reference).toMatch(/^CUS-\d+$/)
  await link(page, 'Back to search').click()
  return reference
}

export async function merges(page, step) {
  step('grant approval in the isolated fixture')
  await page.goto('/login')
  await signIn(page, 'admin', 200)
  await link(page, 'Roles').click()
  await button(page, 'Edit Staff').click()
  const permission = page.getByRole('checkbox', { name: 'customers.approve', exact: true })
  if (await permission.isChecked()) {
    await button(page, 'Cancel').click()
  } else {
    await permission.check()
    await button(page, 'Save changes').click()
  }
  await expect(page.getByRole('dialog')).toHaveCount(0)

  step('offer a matching customer before creating a second record')
  await link(page, 'Customers').click()
  const survivor = await register(page, 'first@example.test')
  const duplicate = await register(page, 'second@example.test', survivor)
  expect(duplicate).not.toBe(survivor)

  step('choose the replacement email and preview before submitting')
  await button(page, 'Propose merge').click()
  await page.getByLabel('Surviving reference').fill(survivor)
  await page.getByLabel('Duplicate reference').fill(duplicate)
  await button(page, 'Compare customers').click()
  await expect(button(page, 'Preview merge')).toBeDisabled()
  await page.getByRole('radio', { name: /Use duplicate.*second@example\.test/ }).check()
  await button(page, 'Preview merge').click()
  await expect(page.getByText('Selected from ' + duplicate + ' · second@example.test')).toBeVisible()
  await button(page, 'Submit for approval').click()
  await expect(page.getByText(/Approvals → Customer merges/)).toBeVisible()
  await expect(page.getByText('Merge submitted for independent approval.')).toBeVisible()
  await signOut(page)

  step('independent reviewer approves and verifies the survivor')
  await signIn(page, 'staff', 200)
  await link(page, 'Approvals').click()
  await page.getByRole('tab', { name: 'Customer merges' }).click()
  await expect(page).toHaveURL(/approvals\?queue=merges$/)
  await page.reload()
  await expect(page.getByText('Selected from ' + duplicate + ' · second@example.test')).toBeVisible()
  await button(page, 'Approve merge').click()
  await expect(page.getByText('Merge approved.')).toBeVisible()
  await expect(page.getByText('No merge requests to review.')).toBeVisible()
  await page.goto('/customers/' + survivor)
  await expect(page.getByText('second@example.test', { exact: true })).toBeVisible()
  await signOut(page)
}
