import { expect } from '@playwright/test'
import { signIn, signOut } from './journeys.mjs'

const button = (root, name) => root.getByRole('button', { name, exact: true })
const original = 'Synthetic referral'
const corrected = 'Synthetic amended amount'

async function open(page, user) {
  await signIn(page, user, 200)
  await page.getByRole('link', { name: 'Approvals', exact: true }).click()
}

async function submit(page, description) {
  await page.getByLabel(/Description/).fill(description)
  await page.getByLabel(/Amount/).fill('425')
  await button(page, 'Submit request').click()
  await expect(page.getByText(description, { exact: true })).toBeVisible()
}

export async function decisions(page, step) {
  step('withdraw a pending request as its maker')
  await page.goto('/login')
  await open(page, 'admin')
  const dialog = page.getByRole('dialog')
  await submit(page, 'Synthetic cancellation')
  await button(page, 'Withdraw Synthetic cancellation').click()
  await dialog.getByLabel(/Reason/).fill('No longer needed')
  await button(dialog, 'Confirm withdrawal').click()
  await expect(page.getByText('Request withdrawn.')).toBeVisible()
  await page.reload()
  await expect(page.getByText('Withdrawn', { exact: true })).toBeVisible()

  step('refer a separate request to its original maker')
  await submit(page, original)
  await signOut(page)
  await open(page, 'staff')
  await button(page, 'Refer back ' + original).click()
  await dialog.getByLabel(/Reason/).fill('Please revise amount')
  await button(dialog, 'Confirm referral').click()
  await expect(page.getByText('Request referred back.')).toBeVisible()
  await signOut(page)

  step('amend and resubmit as the maker')
  await open(page, 'admin')
  await button(page, 'Resubmit ' + original).click()
  await dialog.getByLabel(/Description/).fill(corrected)
  await dialog.getByLabel(/Amount/).fill('400')
  await button(dialog, 'Confirm resubmission').click()
  await expect(page.getByText('Request resubmitted.')).toBeVisible()
  await signOut(page)

  step('reject the revised request and verify persistence')
  await open(page, 'staff')
  await button(page, 'Reject ' + corrected).click()
  await dialog.getByLabel(/Reason/).fill('Duplicate request')
  await button(dialog, 'Confirm rejection').click()
  await expect(page.getByText('Request rejected.')).toBeVisible()
  await page.reload()
  await expect(page.getByText('Rejected', { exact: true })).toBeVisible()
  await expect(page.getByText(/Duplicate request/)).toBeVisible()
  await expect(button(page, 'Approve ' + corrected)).toHaveCount(0)
}
