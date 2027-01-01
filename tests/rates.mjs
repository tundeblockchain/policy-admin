import { expect } from '@playwright/test'
import { reviewDrafts } from './publications.mjs'
import { grantConfiguration, saveProduct } from './products.mjs'

const button = (page, name) => page.getByRole('button', { name, exact: true })
const header = 'Cover,Age,Smoker,SecondAge,SecondSmoker,TermYears,BenefitCode,CoverBand,AnnualRate'
const single = ['Single,35,false,,,20,Life,A,1.25', 'Single,35,true,,,20,Life,A,1.56781234']
const joint = [
  'Joint,35,false,35,false,20,Life,A,2.75',
  'Joint,35,true,35,false,20,Life,A,3.25',
  'Joint,35,true,35,true,20,Life,A,3.75',
]

async function preview(page, rows) {
  await page.getByLabel('Rate file').setInputFiles({
    name: 'synthetic.csv',
    mimeType: 'text/csv',
    buffer: Buffer.from([header, ...rows].join('\n')),
  })
  const response = page.waitForResponse('**/api/rate-imports/preview')
  await button(page, 'Preview rates').click()
  expect((await response).status()).toBe(200)
}

export async function rates(page, step) {
  step('deny broker access and configure a small single and joint grid')
  await grantConfiguration(page, 'rates.manage', '/rates', 'products.manage', 'approvals.submit')
  const product = await saveProduct(page, '2031-01-01')
  await page.getByRole('link', { name: 'Rate imports', exact: true }).click()
  await page.getByLabel(/Product version/).selectOption(product)
  await expect(page.getByLabel(/Effective from/)).toHaveValue('2031-01-01')

  step('reject a file missing the joint rates')
  await preview(page, single)
  await expect(page.getByText(/Missing Rate/)).toHaveCount(joint.length)
  await expect(button(page, 'Save rate draft')).toHaveCount(0)

  step('preview the complete grid without creating a draft')
  await preview(page, [...single, ...joint])
  await expect(page.getByText('Preview passed · 5 rates')).toBeVisible()
  await expect(page.getByText('No rate versions yet.')).toBeVisible()

  step('save the draft and verify the product association after reload')
  const created = page.waitForResponse('**/api/rate-imports')
  await button(page, 'Save rate draft').click()
  const response = await created
  expect(response.status()).toBe(200)
  const { rateVersionId } = await response.json()
  await expect(page.getByText('Draft saved · 5 rates')).toBeVisible()
  await page.reload()
  await expect(page.getByText('Draft · 5 rates', { exact: true })).toBeVisible()
  await expect(page.getByText('Product version ' + product, { exact: true })).toBeVisible()
  await expect(page.getByText('Rate version ' + rateVersionId, { exact: true })).toBeVisible()
  await reviewDrafts(page, step, product)
  return product
}
