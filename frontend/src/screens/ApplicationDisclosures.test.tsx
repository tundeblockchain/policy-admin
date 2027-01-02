import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { it, expect, vi } from 'vitest'
import { ConfigurationFailure, type ConfigurationRequest } from '../api/configurationRequest'
import { disclosureClient } from '../api/disclosureClient'
import { ApplicationDisclosures } from './ApplicationDisclosures'

import { summary } from '../test/underwritingFixture'
const first = { fieldCode: 'A', occurrence: 0 }
const second = { fieldCode: 'B', occurrence: 0 }
const field = {
  code: 'A',
  label: 'Further details?',
  kind: 'YesNo',
  options: [],
  position: 1,
  required: true,
}
const life = {
  life: 1,
  answers: [],
  visible: [first],
  issues: [],
  saved: false,
  declared: false,
  consented: false,
}
const draft = {
  revision: 0,
  readOnly: false,
  canViewAnswers: true,
  canSubmit: false,
  submissions: [],
  lives: [life],
  fields: [
    field,
    {
      ...field,
      code: 'B',
      label: 'Details',
      kind: 'Text',
      position: 2,
      visibleWhenCode: 'A',
      visibleWhenValue: 'Yes',
    },
  ],
}
const answers = [
  { ...first, values: ['Yes'] },
  { ...second, values: ['Example'] },
]
const preview = { ...life, visible: [first, second] }
const saved = {
  ...draft,
  revision: 1,
  canSubmit: true,
  lives: [{ ...preview, answers, declared: true, consented: true, saved: true }],
}
const submitted = {
  ...saved,
  revision: 2,
  canSubmit: false,
  submissions: [
    {
      number: 1,
      submittedAt: '2030-01-01T10:00:00Z',
      assessments: [{ life: 1, outcome: 'Declined', manualReview: true }],
    },
  ],
}
function setup(request: ConfigurationRequest, medical = true) {
  const user = userEvent.setup()
  const lock = vi.fn()
  render(<ApplicationDisclosures client={disclosureClient(request, medical)} summary={summary} lock={lock} />)
  const click = async (name: string) => user.click(await screen.findByRole('button', { name }))
  return { user, click, lock }
}

it('previews a conditional question, saves, submits once and resets confirmations on amendment', async () => {
  const request = vi
    .fn<ConfigurationRequest>()
    .mockResolvedValueOnce(draft)
    .mockResolvedValueOnce({ ...draft, lives: [preview] })
    .mockResolvedValueOnce({ ...draft, lives: [{ ...preview, answers }] })
    .mockResolvedValueOnce(saved)
    .mockResolvedValueOnce(submitted)
  const { click, user } = setup(request)
  await click('Enter life 1 disclosures')
  expect(screen.queryByRole('textbox')).toBeNull()
  await user.selectOptions(screen.getByRole('combobox'), 'Yes')
  await user.type(await screen.findByRole('textbox'), 'Example')
  expect(screen.getByRole('button', { name: 'Save disclosures' })).toBeDisabled()
  await click('Update preview')
  for (const box of screen.getAllByRole('checkbox')) await user.click(box)
  await click('Save disclosures')
  expect(request).toHaveBeenLastCalledWith(
    'applications/APP-000001/disclosures/save',
    expect.any(AbortSignal),
    JSON.stringify({ revision: 0, life: 1, answers, declared: true, consented: true }),
  )
  await click('Submit application')
  expect(request).toHaveBeenLastCalledWith(
    'applications/APP-000001/disclosures/submit',
    expect.any(AbortSignal),
    '{"revision":1}',
  )
  expect(await screen.findByText(/Manual review required/)).toBeVisible()
  expect(screen.getByRole('button', { name: 'Submit amendment' })).toBeDisabled()
  await click('Amend life 1 disclosures')
  expect(screen.getByRole('textbox')).toHaveValue('Example')
  for (const box of screen.getAllByRole('checkbox')) expect(box).not.toBeChecked()
})

it('hides edits after acceptance even before application expiry', async () => {
  setup(vi.fn<ConfigurationRequest>().mockResolvedValue({ ...submitted, readOnly: true }))
  expect(await screen.findByText('Disclosures are read-only.')).toBeVisible()
  expect(screen.queryByRole('button', { name: /Amend|Submit/ })).toBeNull()
})
it('does not display stored answers or assessments without medical access', async () => {
  const { click } = setup(vi.fn<ConfigurationRequest>().mockResolvedValue(submitted), false)
  await click('Replace life 1 disclosures')
  for (const box of screen.getAllByRole('checkbox')) expect(box).toBeDisabled()
  expect(screen.queryByText(/Manual review required/)).toBeNull()
  expect(screen.getByRole('combobox')).toHaveValue('')
  expect(screen.queryByRole('textbox')).toBeNull()
})

it.each([403, 404, 200])('drops medical data when preview loses permission (%i)', async (status) => {
  const request = vi.fn<ConfigurationRequest>().mockResolvedValueOnce(submitted)
  if (status === 200) request.mockResolvedValueOnce({ ...submitted, canViewAnswers: false })
  else request.mockRejectedValueOnce(new ConfigurationFailure(status, 'Denied'))
  const { click, lock } = setup(request)
  await click('Amend life 1 disclosures')
  expect(screen.getByRole('textbox')).toHaveValue('Example')
  await click('Update preview')
  expect(await screen.findByRole('button', { name: 'Retry' })).toBeVisible()
  expect(screen.queryByRole('textbox')).toBeNull()
  expect(screen.queryByText(/Manual review required/)).toBeNull()
  expect(lock).toHaveBeenLastCalledWith(false)
})
