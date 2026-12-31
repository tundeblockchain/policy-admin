import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi, it, expect } from 'vitest'
import { CustomerMerges } from './CustomerMerges'
import { CustomerError } from '../api/customerClient'
import { readDetails } from '../utils/customerForm'
import type { MergeClient } from '../api/mergeClient'
import type { Comparison, MergeReview } from '../api/customerMerge'

function person(reference: string, email: string) {
  const form = new FormData()
  form.set('dateOfBirth', '1990-10-01')
  form.set('email', email)
  return {
    reference,
    details: readDetails(form),
    checks: { identityStatus: 'Pending', screeningStatus: 'Pending' },
    addresses: [],
  }
}
const pair = { survivor: 'CUS-000001', duplicate: 'CUS-000002' }
const revisions = { survivorRevision: '41', duplicateRevision: '52' }
const comparison: Comparison = {
  ...revisions,
  survivor: person(pair.survivor, 'one@example.test'),
  duplicate: person(pair.duplicate, 'two@example.test'),
  fields: ['contact.email'],
}
const review: MergeReview = {
  id: 'request',
  revision: '17',
  makerName: 'Example maker',
  choices: { 'contact.email': 'duplicate' },
  canDecide: true,
  comparison,
}

function setup(mode: 'propose' | 'review', item = review) {
  const client = {
    propose: mode === 'propose',
    decide: mode === 'review',
    compare: vi.fn<MergeClient['compare']>().mockResolvedValue(comparison),
    list: vi.fn<MergeClient['list']>().mockResolvedValue([item]),
    submit: vi.fn<MergeClient['submit']>().mockResolvedValue(undefined),
    act: vi.fn<MergeClient['act']>().mockResolvedValue(undefined),
  }
  render(<CustomerMerges client={client} mode={mode} back={vi.fn()} />)
  return { user: userEvent.setup(), client }
}
const button = (name: string) => screen.getByRole('button', { name })

it('requires an explicit survivor and a choice for each conflict before preview and submission', async () => {
  const { user, client } = setup('propose')
  await user.click(button('Compare customers'))
  expect(screen.getByLabelText('Surviving reference')).toHaveFocus()
  await user.paste(pair.survivor)
  await user.click(screen.getByLabelText('Duplicate reference'))
  await user.paste(pair.duplicate)
  await user.click(button('Compare customers'))
  expect(await screen.findByRole('button', { name: 'Preview merge' })).toBeDisabled()
  expect(client.compare).toHaveBeenCalledWith(pair, expect.any(AbortSignal))
  await user.click(screen.getByRole('radio', { name: /Use duplicate/ }))
  await user.click(button('Preview merge'))
  expect(screen.getByText(/Selected from CUS-000002/)).toHaveTextContent('two@example.test')
  expect(client.submit).not.toHaveBeenCalled()
  await user.click(button('Submit for approval'))
  expect(client.submit).toHaveBeenCalledWith({ ...pair, ...revisions, choices: review.choices })
  expect(await screen.findByRole('status')).toHaveTextContent('independent approval')
})
it('requires a rejection reason and preserves it on stale review without resubmitting', async () => {
  const { client, user } = setup('review')
  client.act.mockRejectedValue(new CustomerError(409))
  await user.click(await screen.findByRole('button', { name: 'Reject merge' }))
  const reason = screen.getByLabelText('Rejection reason')
  expect(reason).toHaveFocus()
  expect(client.act).not.toHaveBeenCalled()
  await user.paste('Different people')
  expect(button('Approve merge')).toBeDisabled()
  await user.click(button('Reject merge'))
  expect(client.act).toHaveBeenCalledWith({
    id: 'request',
    revision: '17',
    action: 'reject',
    reason: 'Different people',
  })
  expect(await screen.findByRole('alert')).toHaveTextContent(/changed/)
  expect(reason).toHaveValue('Different people')
  expect(button('Reject merge')).toBeDisabled()
})
it('allows an independent reviewer to approve the revision once', async () => {
  const { client, user } = setup('review')
  await user.click(await screen.findByRole('button', { name: 'Approve merge' }))
  expect(client.act).toHaveBeenCalledWith({ id: 'request', revision: '17', action: 'approve' })
  expect(await screen.findByRole('status')).toHaveTextContent('Merge approved.')
})
it.each([review.comparison, null])('hides actions when the reviewer cannot decide', async (current) => {
  setup('review', { ...review, canDecide: false, comparison: current })
  await screen.findByRole('heading', { name: 'Merge #request · Proposed by Example maker' })
  expect(screen.queryByRole('button', { name: 'Approve merge' })).toBeNull()
  expect(screen.queryByRole('button', { name: 'Reject merge' })).toBeNull()
})
