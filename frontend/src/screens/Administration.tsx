import { useCallback, useState } from 'react'
import { Alert, Button, Paper, Stack, Typography } from '@mui/material'
import {
  AdminFailure,
  type AdminClient,
  type Area,
  type Directory,
  type Role,
  type User,
} from '../api/adminClient'
import { AccessEditor } from '../components/AccessEditor'

import { AuthorityEditor } from '../components/AuthorityEditor'
type Props = { manageLimits?: boolean; area: Area; client: AdminClient; editable: boolean }
export function Administration({ area, client, editable, manageLimits }: Props) {
  const [data, setData] = useState<Directory>()
  const [failure, setFailure] = useState<number>()
  const [retry, setRetry] = useState(0)
  const [target, setTarget] = useState<User | Role>()
  const load = useCallback(() => {
    const request = new AbortController()
    void client.read(area, editable, request.signal, manageLimits).then(
      (result) => {
        if (!request.signal.aborted) setData(result)
      },
      (error: unknown) => {
        if (!request.signal.aborted) setFailure(error instanceof AdminFailure ? error.status : 500)
      },
    )
    return () => request.abort()
  }, [client, area, editable, manageLimits])
  return (
    <Stack spacing={2} sx={{ mt: 3 }} key={retry} ref={load}>
      {failure === 403 ? (
        <Alert severity="error">Access denied.</Alert>
      ) : failure ? (
        <Alert
          severity="error"
          action={
            <Button
              onClick={() => {
                setFailure(undefined)
                setRetry(retry + 1)
              }}
            >
              Try again
            </Button>
          }
        >
          Unable to load {area}.
        </Alert>
      ) : !data ? (
        <p role="status">Loading {area}…</p>
      ) : (
        <>
          {area === 'roles' && editable && (
            <Button
              variant="contained"
              sx={{ alignSelf: 'start' }}
              onClick={() => setTarget({ name: '', permissions: [] })}
            >
              Create role
            </Button>
          )}
          {!data[area].length && <Typography>No {area} found.</Typography>}
          {data[area].map((item) => {
            const user = 'uid' in item
            const limit = user && manageLimits ? data.limits?.find((row) => row.uid === item.uid) : undefined
            const name = user ? item.displayName : item.name
            return (
              <Stack
                component={Paper}
                key={user ? item.uid : item.name}
                direction={{ xs: 'column', sm: 'row' }}
                spacing={2}
                sx={{ p: 3, alignItems: 'start' }}
              >
                <Stack spacing={1} sx={{ flex: 1, minWidth: 0 }}>
                  <Typography variant="h2">{name}</Typography>
                  {user && (
                    <Typography>
                      {item.username || 'Username required'} · {item.brokerageId ?? 'Internal'} ·{' '}
                      {item.active ? 'Active' : 'Inactive'}
                    </Typography>
                  )}
                  <Typography color="text.secondary">
                    {user
                      ? item.roles.join(', ') || 'No roles'
                      : item.permissions.join(', ') || 'No permissions'}
                  </Typography>
                </Stack>
                {limit && <AuthorityEditor key={limit.revision} limit={limit} name={name} client={client} />}
                {editable && (
                  <Button variant="outlined" aria-label={'Edit ' + name} onClick={() => setTarget(item)}>
                    Edit
                  </Button>
                )}
              </Stack>
            )
          })}
          {editable && target && (
            <AccessEditor target={target} data={data} client={client} close={() => setTarget(undefined)} />
          )}
        </>
      )}
    </Stack>
  )
}
