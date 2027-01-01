import { useState } from 'react'
import type { RateReviewClient } from '../api/rateReviewClient'
import { Alert, Button, Stack, Typography } from '@mui/material'
import type { PublicationClient } from '../api/publicationClient'
import type { Review, Command } from '../api/publications'
import type { QuestionnairePublicationClient } from '../api/questionnairePublicationClient'
import { QuestionnaireReviewCard } from '../components/QuestionnaireReviewCard'
import { labels } from '../api/approvalActions'
import { useConfiguration } from '../state/useConfiguration'
import { PublicationDecision } from '../components/PublicationDecision'
import { PublicationCard } from '../components/PublicationCard'
import { FormulaReviewCard } from '../components/FormulaReviewCard'
import type { FormulaPublicationClient } from '../api/formulaPublicationClient'
import { focusHeading } from '../utils/focusHeading'

type Selection = { row: Review; action: Command }
export function Publications({
  client,
  rateReview,
  title = 'Product and rate versions',
}: {
  client: PublicationClient | QuestionnairePublicationClient | FormulaPublicationClient
  title?: string
  rateReview?: RateReviewClient
}) {
  const { mount, retry, data, failure, setFailure, reload, busy, run } = useConfiguration<Review[]>(
    client.list,
  )
  const [selected, select] = useState<Selection>()
  const [message, announce] = useState('')
  function open(row: Review, action: Command) {
    announce('')
    setFailure(undefined)
    select({ row, action })
  }
  return (
    <Stack spacing={2} key={retry} ref={mount}>
      <Stack direction="row" alignItems="center" justifyContent="space-between">
        <Typography variant="h2">{title}</Typography>
        <Button
          disabled={busy}
          onClick={() => {
            announce('')
            reload()
          }}
        >
          Refresh
        </Button>
      </Stack>
      {message && (
        <Alert severity="success" role="status" ref={focusHeading} tabIndex={-1}>
          {message}
        </Alert>
      )}
      {!data ? (
        failure ? (
          <Alert severity="error" action={<Button onClick={reload}>Retry</Button>}>
            {failure}
          </Alert>
        ) : (
          <p role="status">Loading publication requests…</p>
        )
      ) : (
        <>
          {!data.length && <Typography>No publication requests yet.</Typography>}
          {data.map((row) =>
            row.kind === 'Formula' ? (
              <FormulaReviewCard key={row.id} row={row} open={(action) => open(row, action)} />
            ) : row.kind === 'Questionnaire' ? (
              <QuestionnaireReviewCard key={row.id} row={row} open={(action) => open(row, action)} />
            ) : (
              <PublicationCard
                key={row.id}
                row={row}
                rateReview={rateReview}
                open={(action) => open(row, action)}
              />
            ),
          )}
          {selected && (
            <PublicationDecision
              {...selected}
              busy={busy}
              failure={failure}
              cancel={() => {
                select(undefined)
                setFailure(undefined)
              }}
              save={(decision) =>
                void run(
                  (signal) => client.decide(decision, signal),
                  () => {
                    announce(
                      decision.action === 'approve' ? 'Version published.' : labels[decision.action].success,
                    )
                    select(undefined)
                    reload()
                  },
                )
              }
            />
          )}
        </>
      )}
    </Stack>
  )
}
