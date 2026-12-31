import { Chip, Stack } from '@mui/material'
import type { QuestionnairePublication } from '../api/publications'
import { reference } from '../utils/questionnaireReferences'

export function QuestionnaireReferences({ row }: { row: QuestionnairePublication }) {
  const { questionnaire, ruleVersion } = row
  return (
    <Stack direction="row" flexWrap="wrap" useFlexGap spacing={1}>
      <Chip size="small" label={'Product · ' + reference('PRD', questionnaire.productVersionId)} />
      <Chip
        size="small"
        label={'Questionnaire · ' + reference('QST', questionnaire.questionnaireVersionId)}
      />
      <Chip size="small" label={'Rules · ' + reference('RUL', ruleVersion.ruleVersionId)} />
    </Stack>
  )
}
