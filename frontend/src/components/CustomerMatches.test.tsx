import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { it, expect, vi } from 'vitest'
import { CustomerMatches } from './CustomerMatches'

const customer = { reference: 'CUS-000123', givenNames: 'Morgan', surname: 'Example' }

it('does not create a separate customer when choosing a match', async () => {
  const user = userEvent.setup()
  const open = vi.fn()
  const create = vi.fn()
  render(
    <CustomerMatches matches={[customer]} open={open} cancel={vi.fn()} pending={false} create={create} />,
  )
  expect(screen.getByRole('dialog')).toHaveAccessibleName('Possible existing customers')
  await user.click(screen.getByRole('button', { name: /Open Morgan Example/ }))
  expect(open).toHaveBeenCalledWith(customer.reference)
  expect(create).not.toHaveBeenCalled()
})

it('requires an explicit choice and blocks further clicks while saving', async () => {
  const user = userEvent.setup()
  const props = { matches: [customer], open: vi.fn(), cancel: vi.fn(), create: vi.fn() }
  const { rerender } = render(<CustomerMatches {...props} pending={false} />)
  expect(props.create).not.toHaveBeenCalled()
  await user.click(screen.getByRole('button', { name: 'Create separate customer' }))
  expect(props.create).toHaveBeenCalledOnce()
  rerender(<CustomerMatches {...props} pending />)
  expect(screen.getByRole('button', { name: 'Create separate customer' })).toBeDisabled()
  await user.keyboard('{Escape}')
  expect(props.cancel).not.toHaveBeenCalled()
})
