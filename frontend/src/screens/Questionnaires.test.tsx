import { screen, render } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi, expect, it } from 'vitest'
import { MemoryRouter } from 'react-router'
import { App } from '../app/App'
import { defaults, version } from '../test/productFixture'
import { Questionnaires } from './Questionnaires'
import { questionnaireClient } from '../api/questionnaireClient'

const product = version.productVersionId
const empty = { questionnaires: [], rules: [], simulations: [] }
const field = {
  code: 'travel',
  label: 'Travel',
  kind: 'YesNo',
  position: 1,
  required: true,
  options: [],
  parentCode: null,
  visibleWhenCode: null,
  visibleWhenValue: null,
}
const item = { fieldCode: 'travel', occurrence: 0 }
const questionnaire = {
  productVersionId: product,
  questionnaireVersionId: 'q',
  fields: [
    field,
    {
      ...field,
      kind: 'Text',
      label: 'Destination',
      code: 'dest',
      position: 2,
      visibleWhenCode: 'travel',
      visibleWhenValue: 'Yes',
    },
  ],
  changedBy: 'tester',
  dateModified: version.dateModified,
}
const config = { defaults, versions: [version] }
const button = (name: string) => screen.getByRole('button', { name })
const testTimeout = 20000
it('denies brokers even if the client is available', () => {
  const request = vi.fn()
  render(
    <MemoryRouter initialEntries={['/questionnaires']}>
      <App
        session={{
          status: 'ready',
          roles: [],
          permissions: ['products.manage'],
          displayName: 'Demo',
          brokerageId: 'B',
          signOut: vi.fn(),
          questionnaires: questionnaireClient(request),
        }}
      />
    </MemoryRouter>,
  )
  expect(screen.getByRole('heading', { name: 'Access denied' })).toBeVisible()
  expect(request).not.toHaveBeenCalled()
})
it('preserves field values on failed save and permits a retry', { timeout: testTimeout }, async () => {
  const user = userEvent.setup()
  const request = vi
    .fn()
    .mockResolvedValueOnce(config)
    .mockResolvedValueOnce(empty)
    .mockRejectedValueOnce(new Error())
    .mockResolvedValueOnce({ ...empty, questionnaires: [questionnaire] })
    .mockResolvedValue({ visible: [item], answers: [], issues: [] })
  render(<Questionnaires client={questionnaireClient(request)} />)
  await user.selectOptions(await screen.findByLabelText('Product version'), product)
  await user.click(await screen.findByRole('button', { name: 'New questionnaire' }))
  await user.type(screen.getByLabelText(/Question code/), 'travel')
  await user.type(screen.getByLabelText(/Question label/), 'Travel')
  await user.click(screen.getByRole('checkbox', { name: 'Required' }))
  await user.click(button('Save questionnaire'))
  expect(await screen.findByRole('alert')).toBeVisible()
  expect(screen.getByLabelText(/Question label/)).toHaveValue('Travel')
  await user.click(button('Save questionnaire'))
  expect(await screen.findByText('Questionnaire saved.')).toBeVisible()
  expect(request).toHaveBeenCalledWith(
    'questionnaires/' + product,
    expect.any(AbortSignal),
    JSON.stringify({ fields: [field] }),
  )
})
it('reveals and hides follow-ups from the server preview', { timeout: testTimeout }, async () => {
  const user = userEvent.setup()
  const preview = { visible: [item], answers: [], issues: [] }
  const request = vi
    .fn()
    .mockResolvedValueOnce(config)
    .mockResolvedValueOnce({ ...empty, questionnaires: [questionnaire] })
    .mockResolvedValueOnce(preview)
    .mockResolvedValueOnce({ ...preview, visible: [item, { fieldCode: 'dest', occurrence: 0 }] })
    .mockResolvedValue(preview)
  render(<Questionnaires client={questionnaireClient(request)} />)
  await user.selectOptions(await screen.findByLabelText('Product version'), product)
  await user.selectOptions(await screen.findByLabelText('Questionnaire version'), 'q')
  await user.selectOptions(await screen.findByLabelText(/Travel/), 'Yes')
  expect(await screen.findByLabelText(/Destination/)).toBeVisible()
  await user.selectOptions(screen.getByLabelText(/Travel/), 'No')
  expect(screen.queryByLabelText(/Destination/)).not.toBeInTheDocument()
})
