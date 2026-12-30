import { expect } from '@playwright/test'
import { signIn, signOut } from './journeys.mjs'

const role = 'Journey Reader'
const button = (page, name) => page.getByRole('button', { name, exact: true })
const link = (page, name) => page.getByRole('link', { name, exact: true })
const heading = (page, name) => page.getByRole('heading', { name, exact: true })

async function save(page, area, method) {
  const response = page.waitForResponse(
    (res) => new URL(res.url()).pathname === '/api/admin/' + area && res.request().method() === method,
  )
  await button(page, 'Save changes').click()
  expect((await response).status()).toBe(204)
  await expect(page.getByRole('dialog')).toHaveCount(0)
}

async function assign(page, granted) {
  await link(page, 'Users').click()
  await button(page, 'Edit Sam Taylor').click()
  const checkbox = page.getByRole('checkbox', { name: role, exact: true })
  await expect(checkbox).toBeChecked({ checked: !granted })
  await checkbox.setChecked(granted)
  await save(page, 'users', 'PUT')
  await expect(button(page, 'Edit Sam Taylor')).toBeVisible()
  await signOut(page)
}

async function denied(page) {
  await expect(link(page, 'Roles')).toHaveCount(0)
  await page.goto('/admin/roles')
  await expect(heading(page, 'Access denied')).toBeVisible()
  await expect(button(page, 'Create role')).toHaveCount(0)
  await expect(heading(page, role)).toHaveCount(0)
  await signOut(page)
}

export async function administration(page, step) {
  step('staff cannot browse roles before assignment')
  await page.goto('/login')
  await signIn(page, 'staff', 200)
  await expect(heading(page, 'Welcome, Sam Taylor')).toBeVisible()
  await denied(page)

  step('create a read-only role')
  await signIn(page, 'admin', 200)
  await link(page, 'Roles').click()
  await button(page, 'Create role').click()
  await page.getByLabel(/Role name/).fill(role)
  await page.getByRole('checkbox', { name: 'roles.fetch', exact: true }).check()
  await save(page, 'roles', 'POST')
  await expect(heading(page, role)).toBeVisible()

  step('grant role and verify read access without editing')
  await assign(page, true)
  await signIn(page, 'staff', 200)
  await link(page, 'Roles').click()
  await expect(heading(page, role)).toBeVisible()
  await expect(button(page, 'Create role')).toHaveCount(0)
  await expect(button(page, 'Edit ' + role)).toHaveCount(0)
  await signOut(page)

  step('revoke role and verify direct navigation is denied')
  await signIn(page, 'admin', 200)
  await assign(page, false)
  await signIn(page, 'staff', 200)
  await expect(heading(page, 'Welcome, Sam Taylor')).toBeVisible()
  await denied(page)

  step('second broker stays scoped and cannot open administration')
  await signIn(page, 'broker-b', 200)
  await expect(heading(page, 'Welcome, Robin Ellis')).toBeVisible()
  await expect(page.getByText('Assigned roles: Broker Read-Only', { exact: true })).toBeVisible()
  await expect(page.getByText('demo-brokerage-b', { exact: true })).toBeVisible()
  await expect(page.getByText('demo-brokerage-a')).toHaveCount(0)
  await expect(link(page, 'Users')).toHaveCount(0)
  await denied(page)
}
