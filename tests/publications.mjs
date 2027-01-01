import { expect } from '@playwright/test'
import { signIn, signOut } from './journeys.mjs'

const button = (root, name) => root.getByRole('button', { name, exact: true })

async function approve(page) {
  await button(page, 'Approve').click()
  const response = page.waitForResponse('**/api/publications/*/approve')
  await button(page, 'Confirm approval').click()
  expect((await response).status()).toBe(204)
  await expect(page.getByRole('dialog')).toHaveCount(0)
}

export async function reviewDrafts(page, step, product) {
  step('submit the two drafts as staff')
  await button(page, 'Submit for approval').click()
  await expect(page.getByText('Pending · 5 rates')).toBeVisible()
  await page.getByRole('link', { name: 'Product versions', exact: true }).click()
  const target = page.getByRole('heading', { name: 'From 1 January 2031', exact: true })
  const card = target.locator('..')
  await expect(card.getByText(/Product version PRD-/)).toBeVisible()
  await expect(card.getByText(product, { exact: false })).toHaveCount(0)
  await button(card, 'Submit for approval').click()
  await expect(page.getByText('Product submitted for approval.')).toBeVisible()
  await page.goto('/approvals?queue=publications')
  await expect(page.getByText('Pending', { exact: true })).toHaveCount(2)
  await expect(button(page, 'Approve')).toHaveCount(0)
  await signOut(page)

  step('grant independent review to the synthetic administrator')
  await signIn(page, 'admin', 200)
  await page.getByRole('link', { name: 'Roles', exact: true }).click()
  await button(page, 'Edit System Administrator').click()
  await page.getByRole('checkbox', { name: 'approvals.approve', exact: true }).check()
  await button(page, 'Save changes').click()
  await expect(page.getByRole('dialog')).toHaveCount(0)
  await page.goto('/approvals?queue=publications')
  await expect(page.getByText('Publish the product version before approving its rates.')).toBeVisible()
  await approve(page)
  await expect(page.getByText('Published', { exact: true })).toHaveCount(1)

  step('review the mixed grid and download a filtered CSV')
  await button(page, 'Review rates').click()
  const dialog = page.getByRole('dialog', { name: 'Review rates' })
  await expect(dialog.getByRole('row')).toHaveCount(6)
  await dialog.getByLabel('Age', { exact: true }).fill('36')
  await button(dialog, 'Apply filters').click()
  await expect(dialog.getByText('No matching rates.')).toBeVisible()
  await dialog.getByLabel('Age', { exact: true }).fill('35')
  await button(dialog, 'Apply filters').click()
  await expect(dialog.getByRole('row')).toHaveCount(6)
  const download = page.waitForEvent('download')
  await button(dialog, 'Download CSV').click()
  const file = await download
  expect(await file.failure()).toBeNull()
  expect(file.suggestedFilename()).toMatch(/\.csv$/)
  await button(dialog, 'Close').click()

  step('publish the rates and confirm both decisions survive reload')
  await approve(page)
  await page.reload()
  await expect(page.getByText('Published', { exact: true })).toHaveCount(2)
  await signOut(page)
}
