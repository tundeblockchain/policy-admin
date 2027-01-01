import { Button, Chip, Paper, Stack, Typography } from '@mui/material'
import { availableActions, type Command } from '../api/publications'
import { labels } from '../api/approvalActions'
import type { FormulaPublication } from '../api/formulaPublicationClient'
import { reference } from '../utils/questionnaireReferences'
import { formatDate } from '../utils/productForm'
import { FormulaValues } from './FormulaValues'

export function FormulaReviewCard({
  row,
  open,
}: {
  row: FormulaPublication
  open: (action: Command) => void
}) {
  const title = 'Formula ' + reference('FRM', row.versionId)
  return (
    <Stack
      component={Paper}
      role="article"
      aria-label={title}
      spacing={2}
      sx={{ p: 2, overflowWrap: 'anywhere' }}
    >
      <Stack direction="row" flexWrap="wrap" useFlexGap spacing={1} alignItems="center">
        <Typography component="h3" variant="subtitle1" fontWeight={700}>
          {title}
        </Typography>
        <Chip
          size="small"
          label={row.status}
          color={row.status === 'Published' ? 'success' : 'primary'}
          variant="outlined"
        />
      </Stack>
      <Typography>
        Product {reference('PRD', row.productVersionId)} · From {formatDate(row.effectiveFrom)}
        {row.effectiveTo && ' until ' + formatDate(row.effectiveTo) + ' (exclusive)'}
      </Typography>
      {row.reason && <Typography>Reason · {row.reason}</Typography>}
      <FormulaValues formula={row.formula} />
      <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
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
  )
}
