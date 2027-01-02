import { expect } from '@playwright/test'
import { registerCustomer } from './customers.mjs'
import { verifyUnderwriting } from './underwriting.mjs'
import { signIn, signOut } from './journeys.mjs'

const button = (page, name) => page.getByRole('button', { name, exact: true })
const link = (page, name) => page.getByRole('link', { name, exact: true })

async function open(page) {
  await button(page, 'Open application').click()
  await button(page, 'Review disclosures').click()
}

async function convert(page, basis) {
  await page.goto('/quotes')
  await link(page, 'New quote').click()
  await button(page, 'Full quote').click()
  await page.getByLabel(/Cover basis/).selectOption(basis)
  await page.getByLabel(/Proposed start date/).fill('2031-01-01')
  await page.getByLabel(/Term \(years\)/).fill('20')
  await page.getByLabel(/Payment frequency/).selectOption('Monthly')
  for (const [life, name] of [['First', 'Linden'], ['Second', 'Sorrel']]) {
    if (life === 'Second' && basis === 'Single') break
    await button(page, 'Select ' + life.toLowerCase() + ' customer').click()
    await page.getByLabel(/Find a customer/).fill(name)
    await button(page, 'Search').click()
    await page.getByRole('button', { name: new RegExp('Select ' + name) }).click()
    await page.getByLabel(new RegExp(life + ' smoking status')).selectOption('no')
  }
  await page.getByLabel(/Life cover \(£/).fill('280000')
  await page.getByLabel(/Critical illness/).selectOption('None')
  await button(page, 'Calculate quote').click()
  await link(page, 'Open Quote 360°').click()
  for (const action of ['Accept quote', 'Confirm acceptance', 'Convert to application', 'Confirm conversion'])
    await button(page, action).click()
  await open(page)
}

async function answer(page, label, value) {
  const preview = page.waitForResponse('**/disclosures/preview')
  await page.getByRole('combobox', { name: label }).selectOption(value)
  expect((await preview).status()).toBe(200)
  await expect(button(page, 'Update preview')).toBeEnabled()
}

async function confirm(page) {
  await page.getByLabel(/has declared/).check()
  await page.getByLabel(/has consented/).check()
  await button(page, 'Save disclosures').click()
}

export async function applications(page, step) {
  step('grant synthetic staff application and medical access')
  await page.goto('/login')
  await signIn(page, 'admin', 200)
  await link(page, 'Roles').click()
  await button(page, 'Edit Staff').click()
  for (const name of ['applications.manage', 'medical.fetch', 'underwriting.manage', 'offers.accept',
    'approvals.fetch', 'approvals.submit'])
    await page.getByRole('checkbox', { name, exact: true }).check()
  await button(page, 'Save changes').click()
  await expect(page.getByRole('dialog')).toHaveCount(0)
  await signOut(page)
  await signIn(page, 'staff', 200)
  for (const name of ['Linden', 'Sorrel']) {
    step('register synthetic applicant ' + name)
    await link(page, 'Customers').click()
    await registerCustomer(page, name, name.toLowerCase() + '@example.test', '1996-01-01')
  }
  for (const basis of ['Single', 'Joint']) {
    step(basis + ' full quote conversion')
    await convert(page, basis)
    step(basis + ' conditional questions and consent')
    const submit = button(page, 'Submit application')
    await expect(submit).toBeDisabled()
    await button(page, 'Enter life 1 disclosures').click()
    await answer(page, /Travel planned/, 'Yes')
    await expect(page.getByLabel(/has declared/)).toBeDisabled()
    await expect(page.getByLabel(/has consented/)).toBeDisabled()
    await answer(page, /Extended stay/, 'Yes')
    await confirm(page)
    if (basis === 'Joint') {
      await button(page, 'Enter life 2 disclosures').click()
      await expect(page.getByRole('combobox', { name: /Travel planned/ })).toHaveValue('')
      await answer(page, /Travel planned/, 'No')
      await expect(page.getByRole('combobox', { name: /Extended stay/ })).toHaveCount(0)
      await confirm(page)
    }
    step(basis + ' submit and reopen')
    await submit.click()
    await expect(page.getByText(/Manual review required .*Declined/)).toBeVisible()
    await page.reload()
    await open(page)
    await button(page, 'Amend life 1 disclosures').click()
    await page.getByLabel(/has declared/).check()
    await page.getByLabel(/has consented/).check()
    await answer(page, /Travel planned/, 'No')
    await expect(page.getByLabel(/has consented/)).not.toBeChecked()
    await expect(page.getByLabel(/has declared/)).not.toBeChecked()
    await confirm(page)
    step(basis + ' resubmit without reconfirming the unchanged life')
    await button(page, 'Submit amendment').click()
    await expect(page.getByText(/Life 1 · Standard/)).toBeVisible()
    await expect(page.getByText(/Manual review required .*Declined/)).toBeVisible()
    if (basis === 'Joint') await expect(page.getByText(/Life 2 · Standard/)).toHaveCount(2)
    await verifyUnderwriting(page, step, basis)
    await button(page, 'Close').click()
  }
  step('find both accepted applications through the completed work queue')
  await page.goto('/underwriting')
  await page.getByLabel(/Filter cases/).selectOption({ label: 'Completed' })
  await expect(page.getByRole('link', { name: /APP-.*Offer accepted/ })).toHaveCount(2)
  await signOut(page)
}
