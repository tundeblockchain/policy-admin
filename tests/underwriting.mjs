import { expect } from '@playwright/test'

export async function verifyUnderwriting(page, step, basis) {
  const button = name => page.getByRole('button', { name, exact: true })
  const confirm = async (name, action) => {
    const response = page.waitForResponse('**/underwriting/' + action)
    await button('Confirm ' + name).click()
    expect((await response).status()).toBe(200)
  }

  step(basis + ' claim the submitted application')
  await button('Underwriting').click()
  await button('Claim case').click()
  await confirm('claim case', 'claim')
  await expect(button('Create offer')).toBeVisible()

  step(basis + ' block the offer until outstanding evidence is received')
  await button('Request evidence for life 1').click()
  await page.getByLabel(/Evidence category/).selectOption({ label: 'Identity document' })
  await page.getByLabel(/Due date/).fill('2031-01-01')
  await page.getByLabel(/Reason/).fill('Synthetic identity check')
  await confirm('request evidence', 'request')
  await expect(button('Record receipt')).toBeVisible()
  await expect(button('Create offer')).toHaveCount(0)
  step(basis + ' attach and download synthetic evidence')
  const file = 'Synthetic.png'
  const buffer = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=', 'base64')
  await button('Attach evidence').click()
  await page.getByLabel(/Evidence file/).setInputFiles({ name: file, mimeType: 'image/png', buffer })
  await confirm('attach evidence', 'attach')
  const download = page.waitForEvent('download')
  await button('Download ' + file).click()
  const result = await download
  expect(result.suggestedFilename()).toBe(file)
  const parts = []
  for await (const part of await result.createReadStream()) parts.push(part)
  expect(Buffer.concat(parts).equals(buffer)).toBe(true)
  await result.delete()
  await expect(button('Create offer')).toHaveCount(0)
  await button('Record receipt').click()
  await page.getByLabel(/Reason/).fill('Synthetic document received')
  await confirm('record receipt', 'receive')

  step(basis + ' present terms and record explicit applicant consent')
  await button('Create offer').click()
  await confirm('create offer', 'offer')
  await button('Record acceptance').click()
  await page.getByLabel(/All applicants have agreed/).check()
  await confirm('record acceptance', 'accept')
  await expect(page.getByText(/^Offer accepted ·/)).toBeVisible()
  await button('Review disclosures').click()
  await expect(page.getByText(/Life 1 · Standard/)).toBeVisible()
  await expect(button('Amend life 1 disclosures')).toHaveCount(0)
}
