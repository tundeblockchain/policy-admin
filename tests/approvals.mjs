import { expect } from '@playwright/test'
import { signIn, signOut } from './journeys.mjs'

const description = 'Synthetic payment review'
const button = (page, name) => page.getByRole('button', { name, exact: true })

export async function approvals(page, step) {
  step('submit a synthetic payment for independent review')
  await page.goto('/login')
  await signIn(page, 'admin', 200)
  await page.getByRole('link', { name: 'Approvals' }).click()
  await page.getByRole('combobox', { name: /Transaction/ }).selectOption('ClaimPayment')
  await page.getByLabel(/Description/).fill(description)
  await page.getByLabel(/Amount/).fill('1250.50')
  await button(page, 'Submit request').click()
  await expect(page.getByText('Request submitted.')).toBeVisible()
  await page.reload()
  await expect(page.getByText(description, { exact: true })).toBeVisible()
  const approve = button(page, 'Approve ' + description)
  await expect(approve).toHaveCount(0)
  await signOut(page)

  step('approve as a different authorised user and verify persisted status')
  await signIn(page, 'staff', 200)
  await page.getByRole('link', { name: 'Approvals' }).click()
  await approve.click()
  await button(page, 'Confirm approval').click()
  await expect(page.getByText('Request approved.')).toBeVisible()
  await page.reload()
  await expect(page.getByText(description, { exact: true })).toBeVisible()
  await expect(page.getByText('Approved', { exact: true }).first()).toBeVisible()
  await expect(approve).toHaveCount(0)
  await signOut(page)

  step('deny broker navigation')
  await signIn(page, 'broker', 200)
  await expect(page.getByRole('heading', { name: 'Dashboard', exact: true })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Approvals' })).toHaveCount(0)
  await page.goto('/approvals')
  await expect(page.getByRole('heading', { name: 'Access denied' })).toBeVisible()
  await expect(page.getByText(description)).toHaveCount(0)
}
