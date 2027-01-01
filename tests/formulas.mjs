import { expect } from '@playwright/test'
import { signIn, signOut } from './journeys.mjs'

const button = (page, name) => page.getByRole('button', { name, exact: true })

// The rates journey published this one-band grid for age 35 and term 20.
async function selectPublished(page, label) {
  const field = page.getByLabel(label)
  const option = field.getByRole('option', { name: /1 January 2031/ }).filter({ hasText: 'Published' })
  const version = await option.getAttribute('value')
  expect(version).toBeTruthy()
  await field.selectOption(version)
}

async function saveFormula(page, fee) {
  await button(page, 'New formula').click()
  await page.getByLabel(/Policy fee/).fill(fee)
  const saved = page.waitForResponse('**/api/formulas')
  await button(page, 'Save formula').click()
  const response = await saved
  expect(response.status()).toBe(201)
  const { formulaVersionId } = await response.json()
  await expect(page.getByRole('article', { name: /^FRM-/ }).first()).toBeVisible()
  await expect(page.getByText(formulaVersionId, { exact: true })).toHaveCount(0)
  return formulaVersionId
}

async function fillScenario(group, joint) {
  await group.getByLabel(/Proposed start date/).fill('2031-01-01')
  await group.getByLabel(/Term \(years\)/).fill('20')
  await group.getByLabel(/Payment frequency/).selectOption('Monthly')
  await group.getByLabel(/Cover basis/).selectOption(joint ? 'Joint' : 'Single')
  await group.getByLabel(/First age/).fill('35')
  await group.getByLabel(/First smoking/).selectOption('no')
  if (joint) {
    await group.getByLabel(/Second age/).fill('36')
    await group.getByLabel(/Second smoking/).selectOption('yes')
  }
  await group.getByLabel(/Life cover \(£/).fill('280000')
  await group.getByLabel(/Life cover band/).selectOption('A')
}

async function verifyComparison(page, batchId) {
  await expect(page.getByRole('heading', { name: 'Saved comparison' })).toBeVisible()
  await expect(page.getByText(/CMP-/).first()).toBeVisible()
  await expect(page.getByText(batchId, { exact: false })).toHaveCount(0)
  await expect(page.getByText('£350.00 annually')).toBeVisible()
  await expect(page.getByText('Regular monthly payment · £29.17')).toBeVisible()
  await expect(page.getByText('Final payment · £29.13')).toBeVisible()
  await expect(page.getByText('£360.00 annually')).toBeVisible()
  await expect(page.getByText('Final payment · £30.00')).toBeVisible()
  await expect(page.getByText('Missing joint-life rate. No premium calculated.')).toHaveCount(2)
}

export async function formulas(page, step) {
  step('deny broker access to the simulator')
  await page.goto('/login')
  await signIn(page, 'broker', 200)
  await page.goto('/formulas')
  await expect(page.getByRole('heading', { name: 'Access denied' })).toBeVisible()
  await signOut(page)

  step('save two versions using the staff rate permission')
  await signIn(page, 'staff', 200)
  await page.getByRole('link', { name: 'Premium formulas', exact: true }).click()
  await selectPublished(page, /Product version/)
  const current = await saveFormula(page, '0')
  const proposed = await saveFormula(page, '10')
  expect(current).not.toBe(proposed)
  await expect(page.getByText(/Save a successful premium comparison/)).toHaveCount(2)

  step('compare the same rate with two fees, including an absent joint key')
  await button(page, 'Compare premiums').click()
  await page.getByLabel(/Current formula/).selectOption(current)
  await page.getByLabel(/Proposed formula/).selectOption(proposed)
  await selectPublished(page, /Current rates/)
  await selectPublished(page, /Proposed rates/)
  await fillScenario(page.getByRole('group', { name: 'Scenario 1' }), false)
  await button(page, 'Add scenario').click()
  await fillScenario(page.getByRole('group', { name: 'Scenario 2' }), true)
  const saved = page.waitForResponse('**/api/formulas/simulations')
  await button(page, 'Run and save comparison').click()
  const response = await saved
  expect(response.status()).toBe(201)
  const { batch } = await response.json()
  expect(batch.currentFormulaVersionId).toBe(current)
  expect(batch.proposedFormulaVersionId).toBe(proposed)
  await verifyComparison(page, batch.batchId)

  step('reopen the saved comparison after reload')
  await page.reload()
  await selectPublished(page, /Product version/)
  await button(page, 'View comparison').click()
  await verifyComparison(page, batch.batchId)
  step('submit the simulated formula with its effective date')
  await page.reload()
  await selectPublished(page, /Product version/)
  const card = page.getByRole('article', { name: /^FRM-/ }).filter({ hasText: '£10.00' }).first()
  await card.getByLabel('Effective from').fill('2031-01-01')
  const submitted = page.waitForResponse((r) => r.url().endsWith('/api/formula-publications') && r.request().method() === 'POST')
  await button(card, 'Submit for approval').click()
  expect((await submitted).status()).toBe(204)
  await expect(card.getByText('Pending', { exact: true })).toBeVisible()
  await page.goto('/approvals?queue=formulas')
  await expect(page.getByText('Pending', { exact: true })).toBeVisible()
  await expect(button(page, 'Approve')).toHaveCount(0)
  await signOut(page)

  step('approve the formula independently and verify publication survives reload')
  await signIn(page, 'admin', 200)
  await page.goto('/approvals?queue=formulas')
  await expect(page.getByText('£10.00', { exact: true }).first()).toBeVisible()
  await button(page, 'Approve').click()
  const published = page.waitForResponse('**/api/formula-publications/*/approve')
  await button(page, 'Confirm approval').click()
  expect((await published).status()).toBe(204)
  await page.reload()
  await expect(page.getByText('Published', { exact: true })).toBeVisible()
  await signOut(page)
}
