import { Button, Chip, Paper, Stack, Typography } from '@mui/material'
import { useId } from 'react'
import { labels } from '../api/approvalActions'
import { availableActions, type Command, type QuestionnairePublication } from '../api/publications'

type Props = { row: QuestionnairePublication; open: (action: Command) => void }
export function QuestionnaireReviewCard({ row, open }: Props) {
  const { questionnaire, ruleVersion } = row
  const title = useId()
  // Review the submitted snapshots, even if an administrator has since saved another version.
  return (
    <Paper
      component="article"
      aria-labelledby={title}
      sx={{ p: { xs: 2, md: 3 }, overflowWrap: 'anywhere', whiteSpace: 'pre-wrap' }}
    >
      <Stack spacing={2}>
        <Stack direction="row" alignItems="center" spacing={1} flexWrap="wrap" useFlexGap>
          <Typography id={title} component="h3" variant="subtitle1" fontWeight={700}>
            {questionnaire.fields[0]?.label}
          </Typography>
          <Chip
            label={row.status}
            color={row.status === 'Published' ? 'success' : 'primary'}
            variant="outlined"
          />
        </Stack>
        <Stack spacing={0.5}>
          <Typography>
            Submitted by {row.maker}
            {row.checker ? ' · Reviewed by ' + row.checker : ''}
          </Typography>
          {row.reason && <Typography>Reason · {row.reason}</Typography>}
          <Typography variant="body2" color="text.secondary">
            Product version {questionnaire.productVersionId}
          </Typography>
          <Typography variant="body2" color="text.secondary">
            Questionnaire version {questionnaire.questionnaireVersionId}
          </Typography>
          <Typography variant="body2" color="text.secondary">
            Rule version {ruleVersion.ruleVersionId}
          </Typography>
        </Stack>
        <Stack spacing={1.5} sx={{ bgcolor: 'background.default', p: 2, borderRadius: 1 }}>
          <Typography variant="subtitle2" component="h4" color="primary.main">
            Questions
          </Typography>
          {questionnaire.fields.map((field) => (
            <Stack key={field.code}>
              <Typography fontWeight={600}>
                {field.position}. {field.label} · {field.code}
              </Typography>
              <Typography variant="body2">
                {field.kind} · {field.required ? 'Required' : 'Optional'}
              </Typography>
              {/* Exact matches distinguish whitespace and separators inside a single option. */}
              {!!field.options.length && (
                <Typography component="ul" variant="body2" aria-label={'Options for ' + field.code}>
                  {field.options.map((option) => (
                    <li key={option}>{option}</li>
                  ))}
                </Typography>
              )}
              {field.parentCode && <Typography variant="body2">Group · {field.parentCode}</Typography>}
              {field.visibleWhenCode && (
                <Typography variant="body2">
                  Show when {field.visibleWhenCode} equals {JSON.stringify(field.visibleWhenValue)}
                </Typography>
              )}
            </Stack>
          ))}
        </Stack>
        <Typography variant="subtitle2" component="h4" color="primary.main">
          Underwriting rules
        </Typography>
        {!ruleVersion.rules.length && (
          <Typography>No rules configured. All cases refer for review.</Typography>
        )}
        {ruleVersion.rules.map((rule) => (
          <Stack key={rule.code}>
            <Typography fontWeight={600}>
              {rule.position}. {rule.code} · {rule.outcome}
            </Typography>
            <Typography variant="body2">
              {rule.fieldCode} {rule.operator} {JSON.stringify(rule.operand)}
            </Typography>
            <Typography variant="body2">{rule.reason}</Typography>
          </Stack>
        ))}
        <Stack direction="row" flexWrap="wrap" useFlexGap spacing={1}>
          {availableActions(row).map((action) => (
            <Button
              key={action}
              variant={action === 'approve' ? 'contained' : 'outlined'}
              onClick={() => open(action)}
            >
              {labels[action].button}
            </Button>
          ))}
        </Stack>
      </Stack>
    </Paper>
  )
}
