import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'
import { questionnaireClient } from '../api/questionnaireClient'
import type { Field, Questionnaire } from '../api/questionnaires'
import { QuestionPreview } from './QuestionPreview'

const group: Field = {
  code: 'trip',
  position: 1,
  label: 'Trips',
  kind: 'RepeatableGroup',
  required: true,
  options: [],
  parentCode: null,
  visibleWhenCode: null,
  visibleWhenValue: null,
}
const form: Questionnaire = {
  productVersionId: 'p',
  questionnaireVersionId: 'q',
  fields: [group, { ...group, position: 2, kind: 'Text', parentCode: 'trip', code: 'city', label: 'City' }],
  changedBy: 'tester',
  dateModified: '2030-01-01',
}
const root = { fieldCode: 'trip', occurrence: 0 }
const child = { fieldCode: 'city', occurrence: 1 }
const count = { ...root, values: ['1'] }
const answers = [count, { ...child, values: ['Leeds'] }]
const update = () => screen.getByRole('button', { name: 'Update preview' })
const timeout = 20000

it('previews numbered groups and submits only server-validated answers', { timeout }, async () => {
  const user = userEvent.setup()
  const save = vi.fn()
  const request = vi
    .fn()
    .mockResolvedValueOnce({
      visible: [root],
      answers: [],
      issues: [{ kind: 'Required', code: 'trip', occurrence: 0 }],
    })
    .mockResolvedValueOnce({
      visible: [root, child],
      answers: [count],
      issues: [{ kind: 'Required', code: 'city', occurrence: 1 }],
    })
    .mockResolvedValueOnce({ visible: [root, child], answers, issues: [] })
  render(
    <QuestionPreview
      client={questionnaireClient(request)}
      product="p"
      questionnaire={form}
      rules="r"
      save={save}
    />,
  )
  await user.type(await screen.findByLabelText(/Trips/), '1')
  await user.click(update())
  await user.type(await screen.findByLabelText(/City · 1/), 'Leeds')
  const trips = screen.getByLabelText(/Trips/)
  await user.clear(trips)
  await user.type(trips, '1')
  expect(screen.getByLabelText(/City · 1/)).toHaveValue('Leeds')
  await user.type(screen.getByLabelText(/Scenario name/), 'Travel')
  const run = screen.getByRole('button', { name: 'Run simulation' })
  expect(run).toBeDisabled()
  await user.click(update())
  await user.click(run)
  expect(save).toHaveBeenCalledWith({
    questionnaireVersionId: 'q',
    ruleVersionId: 'r',
    scenario: 'Travel',
    answers,
  })
})
