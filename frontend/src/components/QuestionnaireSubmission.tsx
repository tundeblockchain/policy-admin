import { Alert, Button, Chip, Stack, Typography } from '@mui/material'
import { Link } from 'react-router'
import type { QuestionnairePublicationClient } from '../api/questionnairePublicationClient'
import type { RuleSet } from '../api/questionnaires'
import { questionnaireReviewPath } from '../state/approvalQueues'
import { useConfiguration } from '../state/useConfiguration'

type Props = { client: QuestionnairePublicationClient; rules: RuleSet; canSubmit?: boolean }

export function QuestionnaireSubmission({ client, rules, canSubmit }: Props) {
  const { mount, retry, data, failure, busy, run, reload } = useConfiguration(client.list)
  // The API orders attempts by submission time. Rejected attempts stay in history after a retry.
  const latest = data?.find(
    ({ ruleVersion }) =>
      ruleVersion.questionnaireVersionId === rules.questionnaireVersionId &&
      ruleVersion.ruleVersionId === rules.ruleVersionId,
  )
  const status = latest?.status ?? 'Draft'
  const eligible = canSubmit && ['Draft', 'Rejected', 'Withdrawn'].includes(status)
  return (
    <Stack ref={mount} key={retry} spacing={1} sx={{ bgcolor: 'background.default', p: 2, borderRadius: 1 }}>
      <Typography component="h3" variant="subtitle1" fontWeight={700}>
        Questionnaire and rule publication
      </Typography>
      {failure && (
        <Alert severity="error" action={<Button onClick={reload}>Refresh</Button>}>
          {failure}
        </Alert>
      )}
      {!data && !failure && <p role="status">Checking publication status…</p>}
      {data && (
        <>
          <Stack direction="row" alignItems="center" useFlexGap flexWrap="wrap" spacing={1}>
            <Chip
              role="status"
              label={status}
              color={status === 'Published' ? 'success' : 'primary'}
              variant="outlined"
            />
            {latest?.reason && <Typography>Reason · {latest.reason}</Typography>}
          </Stack>
          {eligible && (
            <Typography>
              Send both saved versions for independent review. Approval publishes them together.
            </Typography>
          )}
          {status === 'Referred' && (
            <Typography>Review the referral in Approvals before resubmitting.</Typography>
          )}
        </>
      )}
      <Stack direction="row" useFlexGap flexWrap="wrap" spacing={1}>
        {data && eligible && !failure && (
          <Button
            variant="outlined"
            disabled={busy}
            onClick={() => void run((signal) => client.submit(rules, signal), reload)}
          >
            {busy ? 'Submitting…' : 'Submit for approval'}
          </Button>
        )}
        <Button component={Link} to={questionnaireReviewPath}>
          View questionnaire approvals
        </Button>
      </Stack>
    </Stack>
  )
}
