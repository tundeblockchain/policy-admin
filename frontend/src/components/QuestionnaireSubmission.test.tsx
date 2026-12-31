import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { questionnairePublicationClient } from '../api/questionnairePublicationClient'
import { pending } from '../test/questionnairePublicationFixture'
import { QuestionnaireSubmission } from './QuestionnaireSubmission'

function setup(response: unknown, canSubmit = true) {
  const user = userEvent.setup()
  const request = vi.fn().mockResolvedValueOnce(response)
  const { unmount } = render(
    <MemoryRouter>
      <QuestionnaireSubmission
        rules={pending.ruleVersion}
        client={questionnairePublicationClient(request)}
        canSubmit={canSubmit}
      />
    </MemoryRouter>,
  )
  return { user, request, unmount }
}
const submit = { name: 'Submit for approval' }
it('submits only saved IDs and follows the newest attempt after rejection', async () => {
  const rejected = { ...pending, status: 'Rejected', reason: 'Check conditions' }
  const { user, request } = setup([rejected])
  request.mockResolvedValueOnce(undefined).mockResolvedValueOnce([{ ...pending, id: 'new' }, rejected])
  expect(await screen.findByText('Reason · Check conditions')).toBeVisible()
  await user.click(screen.getByRole('button', submit))
  expect(request).toHaveBeenCalledWith(
    'questionnaire-publications',
    expect.any(AbortSignal),
    JSON.stringify({ questionnaireVersionId: 'questions', ruleVersionId: 'rules' }),
  )
  expect(await screen.findByText('Pending')).toBeVisible()
  expect(screen.queryByRole('button', submit)).toBeNull()
  expect(screen.getByRole('link', { name: 'View questionnaire approvals' })).toHaveAttribute(
    'href',
    '/approvals?queue=questionnaires',
  )
})
it('does not submit without maker access', async () => {
  setup([], false)
  expect(await screen.findByText('Draft')).toBeVisible()
  expect(screen.queryByRole('button', submit)).toBeNull()
})
it('blocks mismatched snapshots and retries only the read', async () => {
  const { user, request } = setup([
    { ...pending, ruleVersion: { ...pending.ruleVersion, questionnaireVersionId: 'other' } },
  ])
  request.mockResolvedValueOnce([])
  expect(await screen.findByRole('alert')).toBeVisible()
  expect(screen.queryByRole('button', submit)).toBeNull()
  await user.click(screen.getByRole('button', { name: 'Refresh' }))
  expect(await screen.findByRole('button', submit)).toBeVisible()
  expect(request).toHaveBeenLastCalledWith('questionnaire-publications', expect.any(AbortSignal))
})
it('cancels obsolete reads when switching version', () => {
  const { unmount, request } = setup([])
  unmount()
  expect(request).toHaveBeenCalledWith(
    'questionnaire-publications',
    expect.objectContaining({ aborted: true }),
  )
})
