import { expect } from '@playwright/test'
import { signIn, signOut } from './journeys.mjs'

const button = (root, name) => root.getByRole('button', { name, exact: true })
const queue = '/approvals?queue=questionnaires'
const path = '**/api/questionnaire-publications'

async function submit(page) {
  const response = page.waitForResponse((r) =>
    r.request().method() === 'POST' && new URL(r.url()).pathname === '/api/questionnaire-publications')
  await button(page, 'Submit for approval').click()
  expect((await response).status()).toBe(204)
  await page.getByRole('link', { name: 'View questionnaire approvals' }).click()
  await expect(page.getByText('Pending', { exact: true })).toBeVisible()
  await expect(button(page, 'Approve')).toHaveCount(0)
}

async function check(page, rules, reject) {
  await signOut(page)
  await signIn(page, 'admin', 200)
  await page.goto(queue)
  const card = page.getByRole('article').filter({ hasText: rules }).filter({ hasText: 'Pending' })
  await expect(card).toContainText('Extended stay')
  await expect(card).toContainText('Synthetic rule longstay')
  await button(card, reject ? 'Reject' : 'Approve').click()
  const dialog = page.getByRole('dialog')
  if (reject) await dialog.getByLabel(/Reason/).fill('Review synthetic travel conditions')
  const response = page.waitForResponse(path + '/*/' + (reject ? 'reject' : 'approve'))
  await button(dialog, reject ? 'Confirm rejection' : 'Confirm approval').click()
  expect((await response).status()).toBe(204)
  await expect(dialog).toHaveCount(0)
}

export async function reviewQuestionnaire(page, step, product, version, rules) {
  const label = await page.getByRole('combobox', { name: 'Rule version' }).locator('option:checked').innerText()
  expect(label).toMatch(/^RUL-[A-Z0-9]+$/)
  step('submit linked versions and reject as an independent reviewer')
  await submit(page)
  await check(page, label, true)
  await expect(page.getByText('Rejected', { exact: true })).toBeVisible()

  step('return to the rejected pair and submit a new attempt')
  await signOut(page)
  await signIn(page, 'staff', 200)
  await page.goto('/questionnaires')
  for (const [name, value] of [['Product version', product], ['Questionnaire version', version], ['Rule version', rules]]) {
    await page.getByRole('combobox', { name }).selectOption(value)
  }
  await submit(page)

  step('publish independently and preserve the earlier rejection on reload')
  await check(page, label, false)
  await page.reload()
  await expect(page.getByText('Published', { exact: true })).toBeVisible()
  await expect(page.getByText('Rejected', { exact: true })).toBeVisible()
}
