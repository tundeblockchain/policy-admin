import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'
import { customerClient } from '../api/customerClient'
import { QuoteLife } from './QuoteLife'

it.each(['First', 'Second'] as const)(
  'clears the %s life smoking status on customer replacement',
  async (label) => {
    const user = userEvent.setup()
    const client = customerClient({ getIdToken: vi.fn() }, new AbortController().signal, vi.fn(), vi.fn())
    const row = { reference: 'CUS-000002', givenNames: 'Sid', surname: 'Lee' }
    const search = vi.fn().mockResolvedValue([row])
    const change = vi.fn()
    const value = {
      birth: '',
      smoking: 'yes',
      customer: { relatedReference: 'CUS-000001', displayName: 'Sam Taylor' },
    }
    render(<QuoteLife label={label} customers={{ ...client, search }} value={value} change={change} />)
    await user.click(screen.getByRole('button', { name: /Change/ }))
    await user.type(screen.getByLabelText(/Find a customer/), 'Sid')
    await user.click(screen.getByRole('button', { name: 'Search' }))
    await user.click(await screen.findByRole('button', { name: /Select Sid/ }))
    expect(change).toHaveBeenCalledWith({
      birth: '',
      smoking: '',
      customer: { displayName: 'Sid Lee', relatedReference: row.reference },
    })
  },
)
