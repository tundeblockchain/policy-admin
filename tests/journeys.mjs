import { expect } from '@playwright/test'

const button = (page, name) => page.getByRole('button', { name, exact: true })
const heading = (page, name) => page.getByRole('heading', { name, exact: true })
const text = (page, value) => page.getByText(value, { exact: true })

async function loggedOut(page) {
  await expect(page).toHaveURL(/\/login$/)
  await expect(heading(page, 'Welcome back')).toBeVisible()
  await expect(page.getByText(/^Assigned roles:/)).toHaveCount(0)
  await expect(page.getByText(/Sam Taylor|Alex Morgan|demo-brokerage-a/)).toHaveCount(0)
}

export async function signIn(page, who, status) {
  await page.getByLabel(/Work email/).fill(who + '@example.test')
  await page.getByLabel(/Password/).fill(process.env.PAS_TEST_PASSWORD)
  const profile = page.waitForResponse('**/api/me')
  await button(page, 'Sign in').click()
  expect((await profile).status()).toBe(status)
}

export async function signOut(page) {
  await button(page, 'Sign out').click()
  await loggedOut(page)
}

async function dashboard(page, staff) {
  await expect(heading(page, 'Dashboard')).toBeVisible()
  await expect(heading(page, staff ? 'Welcome, Sam Taylor' : 'Welcome, Alex Morgan')).toBeVisible()
  await expect(text(page, staff ? 'Internal workspace' : 'Broker workspace')).toBeVisible()
  await expect(text(page, staff ? 'Assigned roles: Staff' : 'Assigned roles: Broker')).toBeVisible()
  await expect(text(page, 'View dashboard')).toBeVisible()
  if (staff) {
    await expect(text(page, 'View internal information')).toBeVisible()
    await expect(text(page, 'demo-brokerage-a')).toHaveCount(0)
  } else {
    await expect(text(page, 'demo-brokerage-a')).toBeVisible()
    await expect(page.getByText(/Sam Taylor|Internal workspace|View internal information/)).toHaveCount(0)
  }
}

async function accountAndSignOut(page, staff) {
  await page.getByRole('link', { name: 'View account' }).click()
  await expect(heading(page, 'My account')).toBeVisible()
  await page.getByRole('link', { name: 'Back to dashboard' }).click()
  await dashboard(page, staff)
  await page.reload()
  await dashboard(page, staff)
  await signOut(page)
  await page.goBack()
  await loggedOut(page)
}

export async function accountSwitch(page, step) {
  step('direct anonymous navigation')
  await page.goto('/dashboard?role=Staff')
  await loggedOut(page)
  step('staff dashboard and reload')
  await signIn(page, 'staff', 200)
  await dashboard(page, true)
  step('staff account navigation, reload, sign-out and browser Back')
  await accountAndSignOut(page, true)
  await page.goto('/account')
  await loggedOut(page)
  step('broker dashboard and attempted scope override')
  await signIn(page, 'broker', 200)
  await dashboard(page, false)
  await page.goto('/dashboard?role=Staff&permissions=internal.view')
  await dashboard(page, false)
  step('broker account navigation, reload, sign-out and browser Back')
  await accountAndSignOut(page, false)
}

export async function denied(page, step) {
  step('unmapped user receives 403')
  await page.goto('/login')
  await signIn(page, 'unmapped', 403)
  await expect(heading(page, 'Access denied')).toBeVisible()
  step('direct navigation remains denied')
  await page.goto('/dashboard')
  await expect(page).toHaveURL(/\/access-denied$/)
  await expect(heading(page, 'Dashboard')).toHaveCount(0)
  await signOut(page)
}

export async function recovery(page, step) {
  step('broker sign-in')
  await page.goto('/login')
  await signIn(page, 'broker', 200)
  await dashboard(page, false)
  step('one lost profile response')
  await page.route('**/api/me', (route) => route.abort(), { times: 1 })
  await page.reload()
  await expect(button(page, 'Try again')).toBeVisible()
  await expect(page.getByText(/Alex Morgan|demo-brokerage-a/)).toHaveCount(0)
  step('retry against real API')
  await button(page, 'Try again').click()
  await dashboard(page, false)
  await signOut(page)
}
