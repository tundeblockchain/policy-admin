import { expect } from '@playwright/test'
import { signIn, signOut } from './journeys.mjs'

export async function authority(page) {
  await page.goto('/login')
  await signIn(page, 'admin', 200)
  await page.getByRole('link', { name: 'Users', exact: true }).click()
  const edit = page.getByRole('button', { name: 'Authority limits for Sam Taylor' })
  await edit.click()
  const claims = page.getByLabel('Claims limit (£)')
  const save = page.getByRole('button', { name: 'Save limits' })
  await expect(save).toBeDisabled()
  await claims.fill('100001.001')
  await expect(save).toBeDisabled()
  await claims.fill('100001.25')
  await save.click()
  await expect(page.getByText('Claims £100,001.25')).toBeVisible()
  await page.reload()
  await edit.click()
  await expect(claims).toHaveValue('100001.25')
  await expect(page.getByLabel('Underwriting limit (£)')).toHaveValue('500000')
  await page.getByRole('button', { name: 'Cancel' }).click()
  await signOut(page)
}
