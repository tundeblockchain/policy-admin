import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { Relationships } from './Relationships'
import { CustomerError, type CustomerClient } from '../api/customerClient'
import type { PersonalRelationship } from '../api/personalRelationship'

const reference = 'CUS-000001'
const link: PersonalRelationship = {
  id: 'a94e7345-2357-4871-8991-ac6d90b59327',
  revision: '15',
  relatedReference: 'CUS-000002',
  displayName: 'Jamie Shaw',
  type: 'Parent',
  effectiveFrom: '2025-01-01',
  effectiveUntilExclusive: null,
}
const button = (name: string) => screen.findByRole('button', { name })
function setup(initial: PersonalRelationship[] = [], editable = true) {
  const client = {
    get: vi.fn(),
    register: vi.fn(),
    matches: vi.fn(),
    move: vi.fn(),
    search: vi.fn<CustomerClient['search']>().mockResolvedValue([
      { reference, givenNames: 'Self', surname: 'Shaw' },
      { reference: link.relatedReference, givenNames: 'Jamie', surname: 'Shaw' },
    ]),
    relationships: vi.fn<CustomerClient['relationships']>().mockResolvedValue([]),
    fetchPersonalRelationships: vi
      .fn<CustomerClient['fetchPersonalRelationships']>()
      .mockResolvedValue(initial),
    savePersonalRelationship: vi
      .fn<CustomerClient['savePersonalRelationship']>()
      .mockResolvedValue(undefined),
  }
  render(
    <MemoryRouter>
      <Relationships reference={reference} editable={editable} client={client} />
    </MemoryRouter>,
  )
  return { client, user: userEvent.setup() }
}

it('excludes the current customer from search and refreshes after saving a relationship', async () => {
  const { client, user } = setup()
  await user.click(await button('Add relationship'))
  await user.type(screen.getByLabelText(/Find a customer/), 'Shaw{Enter}')
  const select = await button('Select Jamie Shaw · CUS-000002')
  expect(screen.queryByText(/Self Shaw/)).toBeNull()
  await user.click(select)
  await user.selectOptions(screen.getByLabelText(/Relationship type/), 'Parent')
  await user.type(screen.getByLabelText(/Effective from/), link.effectiveFrom)
  client.fetchPersonalRelationships.mockResolvedValueOnce([link])
  await user.click(await button('Save relationship'))
  expect(await screen.findByText('Relationship saved.')).toBeVisible()
  expect(client.savePersonalRelationship).toHaveBeenCalledWith(
    reference,
    {
      relatedReference: link.relatedReference,
      type: 'Parent',
      effectiveFrom: link.effectiveFrom,
      effectiveUntilExclusive: null,
    },
    undefined,
  )
  expect(await screen.findByRole('link', { name: /Jamie Shaw/ })).toHaveAttribute(
    'href',
    '/customers/' + link.relatedReference,
  )
})
it('requires a later exclusive end date and keeps ended links visible', async () => {
  const { client, user } = setup([link])
  await user.click(await button('End relationship with Jamie Shaw'))
  const end = screen.getByLabelText(/End date/)
  expect(end).toBeRequired()
  await user.type(end, link.effectiveFrom)
  await user.click(await button('Save relationship'))
  expect(end).toHaveFocus()
  expect(client.savePersonalRelationship).not.toHaveBeenCalled()
  await user.clear(end)
  const effectiveUntilExclusive = '2025-07-01'
  await user.type(end, effectiveUntilExclusive)
  client.fetchPersonalRelationships.mockResolvedValueOnce([{ ...link, effectiveUntilExclusive }])
  await user.click(await button('Save relationship'))
  expect(await screen.findByText(/Ends 1 July 2025/)).toBeVisible()
  expect(screen.queryByRole('button', { name: 'End relationship with Jamie Shaw' })).toBeNull()
  expect(client.savePersonalRelationship).toHaveBeenCalledWith(
    reference,
    expect.objectContaining({ effectiveUntilExclusive }),
    link,
  )
})
it('preserves a stale edit until reload and blocks replay', async () => {
  const { client, user } = setup([link])
  client.savePersonalRelationship.mockRejectedValueOnce(new CustomerError(409))
  await user.click(await button('Amend relationship with Jamie Shaw'))
  const type = screen.getByLabelText(/Relationship type/)
  await user.selectOptions(type, 'Partner')
  await user.click(await button('Save relationship'))
  expect(await screen.findByRole('alert')).toHaveTextContent(/records changed/)
  expect(type).toHaveValue('Partner')
  expect(await button('Save relationship')).toBeDisabled()
  await user.click(await button('Reload'))
  expect(await screen.findByText('Parent')).toBeVisible()
  expect(client.savePersonalRelationship).toHaveBeenCalledOnce()
})
it('shows reciprocal links without controls in read-only mode', async () => {
  setup([{ ...link, type: 'DependsOn' }], false)
  expect(await screen.findByText('Depends on')).toBeVisible()
  expect(screen.queryByRole('button')).toBeNull()
})
