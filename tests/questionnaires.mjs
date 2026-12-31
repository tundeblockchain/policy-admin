import { expect } from '@playwright/test'
import { signOut } from './journeys.mjs'
import { grantConfiguration, saveProduct } from './products.mjs'
import { reviewQuestionnaire } from './questionnaireReview.mjs'

const button = (page, name) => page.getByRole('button', { name, exact: true })
const select = (page, name) => page.getByRole('combobox', { name })

async function addQuestion(page, code, label) {
  await page.getByLabel(/Question code/).last().fill(code)
  await page.getByLabel(/Question label/).last().fill(label)
  await page.getByRole('checkbox', { name: 'Required' }).last().check()
}

async function addRule(page, code, question, answer, outcome) {
  await page.getByLabel(/Rule code/).last().fill(code)
  await select(page, /^Question\b/).last().selectOption(question)
  await select(page, /Compare with/).last().selectOption(answer)
  await select(page, /Outcome/).last().selectOption(outcome)
  await page.getByLabel(/Reason/).last().fill('Synthetic rule ' + code)
}

async function simulate(page, name, outcome) {
  await page.getByLabel(/Scenario name/).fill(name)
  await button(page, 'Run simulation').click()
  await expect(page.getByText('Simulation saved · ' + outcome, { exact: true })).toBeVisible()
}

export async function questionnaires(page, step) {
  step('deny broker access and open a separate product as staff')
  await grantConfiguration(page, 'products.manage', '/questionnaires', 'approvals.submit')
  const product = await saveProduct(page, '2032-01-01')
  await page.getByRole('link', { name: 'Questionnaires', exact: true }).click()
  await select(page, 'Product version').selectOption(product)

  step('save a conditional required follow-up')
  await button(page, 'New questionnaire').click()
  await addQuestion(page, 'travel', 'Travel planned')
  await button(page, 'Add question').click()
  await addQuestion(page, 'extended', 'Extended stay')
  await select(page, 'Show when').last().selectOption('travel')
  await select(page, /Answer equals/).selectOption('Yes')
  await button(page, 'Save questionnaire').click()
  await expect(page.getByText('Questionnaire saved.')).toBeVisible()
  const version = await select(page, 'Questionnaire version').inputValue()

  step('save independent rules for both answers')
  await button(page, 'New rule version').click()
  await addRule(page, 'standard', 'travel', 'No', 'Accept')
  await button(page, 'Add rule').click()
  await addRule(page, 'longstay', 'extended', 'Yes', 'Decline')
  await button(page, 'Save rules').click()
  await expect(page.getByText('Rules saved.')).toBeVisible()
  const rules = await select(page, 'Rule version').inputValue()

  step('block incomplete answers and simulate a matching follow-up')
  const travel = select(page, /Travel planned/)
  const extended = select(page, /Extended stay/)
  await travel.selectOption('Yes')
  await expect(extended).toBeVisible()
  await page.getByLabel(/Scenario name/).fill('Incomplete')
  await expect(button(page, 'Run simulation')).toBeDisabled()
  await extended.selectOption('Yes')
  await simulate(page, 'Long stay', 'Decline')

  step('discard hidden answers and refer unmatched answers')
  await travel.selectOption('No')
  await expect(extended).toHaveCount(0)
  await simulate(page, 'No travel', 'Accept')
  await travel.selectOption('Yes')
  await expect(extended).toHaveValue('')
  await extended.selectOption('No')
  await simulate(page, 'Short stay', 'Refer')

  step('reload the same versions and inspect persisted outcomes')
  await page.reload()
  await select(page, 'Product version').selectOption(product)
  await select(page, 'Questionnaire version').selectOption(version)
  await select(page, 'Rule version').selectOption(rules)
  const history = page.locator('details')
  await expect(history.filter({ hasText: /Decline.*Long stay/ })).toBeVisible()
  await expect(history.filter({ hasText: /Refer.*Short stay/ })).toBeVisible()
  const accepted = history.filter({ hasText: /Accept.*No travel/ })
  await accepted.locator('summary').click()
  await expect(accepted.getByText('Matched rules · standard')).toBeVisible()
  await expect(accepted.getByText(/extended/)).toHaveCount(0)
  await reviewQuestionnaire(page, step, product, version, rules)
  await signOut(page)
}
