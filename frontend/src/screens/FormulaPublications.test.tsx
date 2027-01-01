import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { App } from '../app/App'
import { formulaPublicationClient } from '../api/formulaPublicationClient'
import { ConfigurationFailure } from '../api/configurationRequest'
import { formula, product } from '../test/formulaFixture'
import { FormulaHistory } from '../components/FormulaHistory'

const id = '8ad16040-b15e-415c-91ee-b5968e8693a4'
const candidate = { ...formula, formulaVersionId: id }
const pending = {
  id: 'request',
  kind: 'Formula',
  maker: 'maker',
  checker: null,
  status: 'Pending',
  revision: 1,
  versionId: id,
  productVersionId: product.productVersionId,
  formula: {
    ...candidate,
    benefits: candidate.benefits.map((term) => ({
      ...term,
      rateMultiplier: '1.0000000000000001',
      medicalLoadingPercent: '0.0000000000000001',
      occupationalLoadingPercent: '5.1',
    })),
  },
  effectiveFrom: product.effectiveFrom,
  effectiveTo: null,
  reason: null,
  canApprove: true,
  canReject: true,
  canRefer: true,
  canWithdraw: false,
  canResubmit: false,
}
const button = (name: string) => screen.getByRole('button', { name })

function library(evidence = [id], status = 'Published') {
  const request = vi.fn().mockResolvedValueOnce([]).mockResolvedValueOnce(evidence)
  const user = userEvent.setup()
  render(
    <MemoryRouter>
      <FormulaHistory
        product={{ ...product, status }}
        formulas={[candidate]}
        batches={[]}
        busy={false}
        open={vi.fn()}
        approvals={formulaPublicationClient(request)}
        canSubmit
      />
    </MemoryRouter>,
  )
  return { user, request }
}

it('requires evidence for this particular formula', async () => {
  library(['different'])
  expect(await screen.findByText(/Save a successful/)).toBeVisible()
  expect(screen.queryByRole('button', { name: 'Submit for approval' })).toBeNull()
})
it('requires a published product', async () => {
  library([id], 'Draft')
  expect(await screen.findByText(/Publish the product/)).toBeVisible()
})
it('validates dates, preserves input on conflict, and sends the full formula ID', async () => {
  const { user, request } = library()
  const from = await screen.findByLabelText(/Effective from/)
  const to = screen.getByLabelText(/Effective to/)
  const submit = button('Submit for approval')
  await user.click(submit)
  expect(from).toHaveFocus()
  await user.type(from, product.effectiveFrom)
  await user.type(to, product.effectiveFrom)
  await user.click(submit)
  expect(to).toHaveFocus()
  await user.clear(to)
  request.mockRejectedValueOnce(new ConfigurationFailure(409, 'Changed'))
  await user.click(submit)
  expect(await screen.findByRole('alert')).toHaveTextContent('Refresh')
  expect(from).toHaveValue(product.effectiveFrom)
  request.mockResolvedValueOnce(undefined).mockResolvedValueOnce([pending]).mockResolvedValueOnce([id])
  await user.click(submit)
  expect(await screen.findByText('Pending')).toBeVisible()
  expect(request).toHaveBeenCalledWith(
    'formula-publications',
    expect.any(AbortSignal),
    JSON.stringify({ formulaVersionId: id, effectiveFrom: product.effectiveFrom, effectiveTo: null }),
  )
  expect(screen.queryByRole('button', { name: 'Submit for approval' })).toBeNull()
})
function openReview(brokerageId: string | null = null) {
  const user = userEvent.setup()
  const request = vi.fn().mockResolvedValueOnce([pending])
  render(
    <MemoryRouter initialEntries={['/approvals?queue=formulas']}>
      <App
        session={{
          status: 'ready',
          permissions: ['approvals.fetch', 'approvals.approve'],
          roles: [],
          displayName: 'Checker',
          brokerageId,
          formulaPublications: formulaPublicationClient(request),
          signOut: vi.fn(),
        }}
      />
    </MemoryRouter>,
  )
  return { request, user }
}
it('keeps broker sessions out of the internal queue', () => {
  const { request } = openReview('broker')
  expect(request).not.toHaveBeenCalled()
  expect(screen.getByRole('heading', { name: 'Access denied' })).toBeVisible()
})
it('reviews the submitted formula and confirms the selected revision', async () => {
  const { user, request } = openReview()
  expect(await screen.findByText('Life cover')).toBeVisible()
  expect(screen.getByText('Half away from zero')).toBeVisible()
  expect(screen.getByText('× 1.0000000000000001')).toBeVisible()
  expect(screen.getByText('0.0000000000000001%')).toBeVisible()
  expect(screen.getByRole('article')).not.toHaveTextContent(id)
  await user.click(button('Approve'))
  expect(screen.getByRole('dialog')).not.toHaveTextContent(id)
  request.mockResolvedValueOnce(undefined).mockResolvedValueOnce([{ ...pending, status: 'Published' }])
  await user.click(button('Confirm approval'))
  expect(await screen.findByText('Published')).toBeVisible()
  expect(request).toHaveBeenCalledWith(
    'formula-publications/request/approve',
    expect.any(AbortSignal),
    JSON.stringify({ revision: 1, reason: null }),
  )
  expect(screen.queryByRole('button', { name: 'Approve' })).toBeNull()
})
it('rejects a formula snapshot for another product', async () => {
  const client = formulaPublicationClient(
    vi.fn().mockResolvedValue([{ ...pending, productVersionId: 'other' }]),
  )
  await expect(client.list(new AbortController().signal)).rejects.toThrow()
})
