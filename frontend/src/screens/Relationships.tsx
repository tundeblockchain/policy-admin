import { useCallback, useState } from 'react'
import { Alert, Button, Paper, Stack, Typography } from '@mui/material'
import { Link } from 'react-router'
import type { CustomerClient } from '../api/customerClient'
import { typeLabels } from '../api/personalRelationship'
import { CustomerRead } from '../components/CustomerRead'
import { date } from '../components/CustomerOverview'
import { CustomerRelationships } from '../components/CustomerRelationships'
import { RelationshipEditor, type EditTarget } from '../components/RelationshipEditor'

type Props = { client: CustomerClient; reference: string; editable: boolean }

export function Relationships({ client, reference, editable }: Props) {
  const [target, setTarget] = useState<EditTarget>()
  const [revision, setRevision] = useState(0)
  const [saved, setSaved] = useState(false)
  const read = useCallback(
    (signal: AbortSignal) =>
      Promise.all([
        client.relationships(reference, signal),
        client.fetchPersonalRelationships(reference, signal),
      ]),
    [client, reference],
  )
  function open(next: EditTarget) {
    setSaved(false)
    setTarget(next)
  }
  function reload(success: boolean) {
    setTarget(undefined)
    setSaved(success)
    setRevision((value) => value + 1)
  }
  return (
    <Stack spacing={2}>
      {saved && (
        <Alert severity="success" role="status">
          Relationship saved.
        </Alert>
      )}
      <CustomerRead key={revision} read={read} subject="relationships">
        {([roles, personal]) => (
          <Stack spacing={2}>
            <Stack component={Paper} spacing={2} sx={{ p: 3 }}>
              <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" spacing={1}>
                <Typography component="h3" variant="h2">
                  Personal relationships
                </Typography>
                {editable && (
                  <Button variant="contained" onClick={() => open({ ending: false })}>
                    Add relationship
                  </Button>
                )}
              </Stack>
              {!personal.length && (
                <Typography role="status">
                  {roles.length ? 'No personal relationships to show.' : 'No relationships to show.'}
                </Typography>
              )}
              {personal.map((row) => (
                <Stack key={row.id} spacing={1} sx={{ alignItems: 'start', overflowWrap: 'anywhere' }}>
                  <Button
                    component={Link}
                    to={'/customers/' + row.relatedReference}
                    sx={{ p: 0, textAlign: 'left' }}
                  >
                    {row.displayName} · {row.relatedReference}
                  </Button>
                  <Typography>{typeLabels[row.type]}</Typography>
                  <Typography color="text.secondary">
                    From {date(row.effectiveFrom)}
                    {row.effectiveUntilExclusive && ' · Ends ' + date(row.effectiveUntilExclusive)}
                  </Typography>
                  {editable && (
                    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
                      <Button
                        aria-label={'Amend relationship with ' + row.displayName}
                        variant="outlined"
                        onClick={() => open({ current: row, ending: false })}
                      >
                        Amend relationship
                      </Button>
                      {!row.effectiveUntilExclusive && (
                        <Button
                          aria-label={'End relationship with ' + row.displayName}
                          onClick={() => open({ current: row, ending: true })}
                        >
                          End relationship
                        </Button>
                      )}
                    </Stack>
                  )}
                </Stack>
              ))}
            </Stack>
            {roles.length > 0 && <CustomerRelationships rows={roles} />}
          </Stack>
        )}
      </CustomerRead>
      {editable && target && (
        <RelationshipEditor
          target={target}
          client={client}
          reference={reference}
          close={() => setTarget(undefined)}
          reload={reload}
        />
      )}
    </Stack>
  )
}
