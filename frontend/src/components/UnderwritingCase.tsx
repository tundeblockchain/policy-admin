import { Button, Chip, Paper, Stack, Typography } from '@mui/material'
import { WorkAction as Action, type WorkSummary } from '../api/underwriting'
import { categories, decisions, outcomes, type SelectWork } from '../state/underwritingLabels'
import { formatDate } from '../utils/productForm'
import { ActionDetails } from './UnderwritingHistory'

type Props = { data: WorkSummary; select: SelectWork }
export function UnderwritingCase({ data, select }: Props) {
  return (
    <>
      <Stack direction="row" alignItems="center" flexWrap="wrap" useFlexGap spacing={1}>
        {data.decision && <Chip color="primary" label={decisions[data.decision]} />}
        <Typography>{data.assignedTo ? 'Assigned to ' + data.assignedTo : 'Unassigned'}</Typography>
        {data.canClaim && (
          <Button variant="outlined" onClick={() => select({ action: Action.Claim })}>
            Claim case
          </Button>
        )}
        {data.canReassign && (
          <Button variant="outlined" onClick={() => select({ action: Action.Reassign })}>
            Reassign case
          </Button>
        )}
      </Stack>
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
        {data.lives.map(({ life, outcome, manualReview, pendingApproval, canApprove }) => {
          const blocked = data.evidence.some((item) => item.life === life)
          const pending = data.history.find(
            (h) => h.revision === pendingApproval && h.kind === Action.PendingDecision,
          )
          return (
            <Stack
              component={Paper}
              variant="outlined"
              key={life}
              spacing={1}
              sx={{ p: 2, flex: 1, minWidth: 0 }}
            >
              <Typography variant="h3">
                Life {life} · {outcomes[outcome]}
              </Typography>
              {pendingApproval ? (
                <Typography color="warning.main">Awaiting independent approval</Typography>
              ) : (
                manualReview && <Typography>Manual review required</Typography>
              )}
              {pending && <ActionDetails item={pending} />}
              {blocked && <Typography>Resolve this life’s evidence before deciding or approving.</Typography>}
              {pending && data.canApprove && canApprove && !blocked && (
                <Button onClick={() => select({ action: Action.Approve, relatedRevision: pending.revision })}>
                  Approve decision for life {life}
                </Button>
              )}
              {data.canWork && !pendingApproval && (
                <>
                  <Button variant="outlined" onClick={() => select({ action: Action.Request, life })}>
                    Request evidence for life {life}
                  </Button>
                  {data.canDecide && !blocked && (
                    <Button onClick={() => select({ action: Action.Decide, life })}>
                      Record decision for life {life}
                    </Button>
                  )}
                </>
              )}
            </Stack>
          )
        })}
      </Stack>
      {data.evidence.length > 0 && <Typography variant="h3">Outstanding evidence</Typography>}
      {data.evidence.map((item) => {
        const relatedRevision = item.revision
        return (
          <Stack component={Paper} variant="outlined" key={relatedRevision} spacing={1} sx={{ p: 2 }}>
            <Typography fontWeight={700}>
              Life {item.life} · {categories[item.category]}
            </Typography>
            <Typography>{item.reason}</Typography>
            <Typography>
              Due {formatDate(item.dueDate)} · Reminders recorded {item.reminders}
            </Typography>
            {item.needsReview && (
              <Typography color="warning.main">Review after amended disclosures</Typography>
            )}
            {data.canWork && (
              <Stack direction="row" flexWrap="wrap" useFlexGap spacing={1}>
                {item.needsReview ? (
                  <Button onClick={() => select({ action: Action.Review, relatedRevision })}>
                    Review request
                  </Button>
                ) : (
                  <>
                    <Button onClick={() => select({ action: Action.Attach, relatedRevision })}>
                      Attach evidence
                    </Button>
                    <Button onClick={() => select({ action: Action.Receive, relatedRevision })}>
                      Record receipt
                    </Button>
                    <Button onClick={() => select({ action: Action.Remind, relatedRevision })}>
                      Record reminder
                    </Button>
                  </>
                )}
              </Stack>
            )}
          </Stack>
        )
      })}
    </>
  )
}
