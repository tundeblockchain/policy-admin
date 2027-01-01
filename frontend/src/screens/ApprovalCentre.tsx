import { useId } from 'react'
import { Alert, Box, Stack, Tab, Tabs } from '@mui/material'
import { useSearchParams } from 'react-router'
import type { ApprovalQueues } from '../state/approvalQueues'
import { Approvals } from './Approvals'
import { Publications } from './Publications'
import { MergeReviews } from './MergeReviews'

type Props = { queues: ApprovalQueues; permissions: string[] }
export function ApprovalCentre({
  queues: { requests, reviews, publications, rateReview, questionnaires, formulas },
  permissions,
}: Props) {
  const [params, setParams] = useSearchParams()
  const prefix = useId()
  const available = [
    ...(requests ? [{ value: 'requests', label: 'Requests' }] : []),
    ...(reviews ? [{ value: 'merges', label: 'Customer merges' }] : []),
    ...(publications ? [{ value: 'publications', label: 'Publications' }] : []),
    ...(questionnaires ? [{ value: 'questionnaires', label: 'Questionnaires' }] : []),
    ...(formulas ? [{ value: 'formulas', label: 'Formulas' }] : []),
  ]
  const selected = params.get('queue') ?? available[0]?.value
  const allowed = available.some(({ value }) => value === selected)
  return (
    <Stack spacing={2} sx={{ mt: 2, minWidth: 0 }}>
      <Tabs
        aria-label="Approval queues"
        value={allowed ? selected : false}
        variant="scrollable"
        scrollButtons="auto"
        onChange={(_, queue: string) => setParams({ queue })}
      >
        {available.map(({ value, label }) => (
          <Tab
            key={value}
            id={prefix + value}
            value={value}
            label={label}
            aria-controls={prefix + value + '-panel'}
          />
        ))}
      </Tabs>
      {!allowed && (
        <Alert severity="error">This approval queue is unavailable. Select a permitted queue.</Alert>
      )}
      {available.map(({ value }) => (
        <Box
          key={value}
          role="tabpanel"
          id={prefix + value + '-panel'}
          aria-labelledby={prefix + value}
          hidden={value !== selected}
        >
          {value === selected && value === 'requests' && requests && (
            <Approvals client={requests} permissions={permissions} />
          )}
          {value === selected && value === 'merges' && reviews && <MergeReviews client={reviews} />}
          {value === selected && value === 'publications' && publications && (
            <Publications client={publications} rateReview={rateReview} />
          )}
          {value === selected && value === 'questionnaires' && questionnaires && (
            <Publications client={questionnaires} title="Questionnaires and underwriting rules" />
          )}
          {value === selected && value === 'formulas' && formulas && (
            <Publications client={formulas} title="Premium formula approvals" />
          )}
        </Box>
      ))}
    </Stack>
  )
}
