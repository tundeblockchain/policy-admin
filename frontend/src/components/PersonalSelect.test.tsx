import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it } from 'vitest'
import { readDetails } from '../utils/customerForm'
import { PersonalSelect } from './PersonalSelect'

function setup() {
  const user = userEvent.setup()
  render(
    <form aria-label="Registration">
      <PersonalSelect name="title" label="Title" />
      <PersonalSelect name="countryOfBirth" label="Country of birth" />
      <PersonalSelect name="countryOfResidence" label="Country of residence" />
    </form>,
  )
  const form = screen.getByRole<HTMLFormElement>('form')
  const details = () => readDetails(new FormData(form)).personal
  return { user, details, form }
}

it('requires three explicit choices and submits separate country names', async () => {
  const { user, details, form } = setup()
  expect(form).toBeInvalid()
  for (const field of screen.getAllByRole('combobox')) {
    expect(field).toBeRequired()
    expect(field).toHaveValue('')
  }
  await user.tab()
  const title = screen.getByRole('combobox', { name: /Title/ })
  expect(title).toHaveFocus()
  await user.selectOptions(title, 'Dr')
  await user.selectOptions(screen.getByLabelText(/Country of birth/), 'Nigeria')
  await user.selectOptions(screen.getByLabelText(/Country of residence/), 'United Kingdom')
  expect(form).toBeValid()
  expect(details()).toMatchObject({
    title: 'Dr',
    countryOfBirth: 'Nigeria',
    countryOfResidence: 'United Kingdom',
  })
})

it('submits an unlisted title only while Other is selected', async () => {
  const { user, details } = setup()
  const title = screen.getByRole('combobox', { name: /Title/ })
  await user.selectOptions(title, 'Other')
  const custom = screen.getByLabelText(/Specify title/)
  await user.type(custom, '  ')
  expect(custom).toBeInvalid()
  await user.type(custom, 'Captain')
  expect(details().title).toBe('Captain')
  await user.selectOptions(title, 'Ms')
  expect(screen.queryByLabelText(/Specify title/)).toBeNull()
  expect(details().title).toBe('Ms')
})
