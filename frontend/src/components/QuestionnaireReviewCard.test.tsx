import { render, screen } from '@testing-library/react'
import { expect, it, vi } from 'vitest'
import { pending } from '../test/questionnairePublicationFixture'
import { QuestionnaireReviewCard } from './QuestionnaireReviewCard'

it('shows separate choices and quotes exact values including repeated spaces', () => {
  const { questionnaire, ruleVersion } = pending
  const [source, followUp] = questionnaire.fields
  const options = ['UK · Ireland', 'High risk', 'High  risk']
  const fields = [
    { ...source, kind: 'SingleChoice' as const, options },
    { ...followUp, visibleWhenValue: 'High  risk' },
  ]
  const rules = [{ ...ruleVersion.rules[0], operand: 'High  risk' }]
  render(
    <QuestionnaireReviewCard
      row={{
        ...pending,
        kind: 'Questionnaire',
        questionnaire: { ...questionnaire, fields },
        ruleVersion: { ...ruleVersion, rules },
      }}
      open={vi.fn()}
    />,
  )
  expect(screen.getAllByRole('listitem').map((item) => item.textContent)).toEqual(options)
  expect(screen.getByRole('article')).toHaveStyle({ whiteSpace: 'pre-wrap' })
  expect(screen.getByRole('article')).toHaveTextContent('Show when travel equals "High  risk"', {
    normalizeWhitespace: false,
  })
  expect(screen.getByRole('article')).toHaveTextContent('travel Equal "High  risk"', {
    normalizeWhitespace: false,
  })
})
