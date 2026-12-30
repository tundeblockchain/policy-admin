import { Alert, Box, Button } from '@mui/material'
import { type ReactNode, useCallback, useState } from 'react'
import { CustomerError } from '../api/customerClient'

type Props<T> = { read: (signal: AbortSignal) => Promise<T>; children: (data: T) => ReactNode }
export function CustomerRead<T>({ read, children }: Props<T>) {
  const [data, setData] = useState<T>()
  const [status, setStatus] = useState<number>()
  const [attempt, setAttempt] = useState(0)
  const load = useCallback(() => {
    const request = new AbortController()
    void read(request.signal).then(
      (result) => {
        if (!request.signal.aborted) setData(result)
      },
      (error: unknown) => {
        if (!request.signal.aborted) setStatus(error instanceof CustomerError ? error.status : 500)
      },
    )
    return () => request.abort()
  }, [read])
  function retry() {
    setStatus(undefined)
    setAttempt(attempt + 1)
  }
  return (
    <Box ref={load} key={attempt}>
      {status === 403 ? (
        <Alert severity="error">Access denied.</Alert>
      ) : status === 404 ? (
        <Alert severity="warning">Customer not found.</Alert>
      ) : status ? (
        <Alert severity="error" action={<Button onClick={retry}>Try again</Button>}>
          Unable to load customers.
        </Alert>
      ) : data === undefined ? (
        <p role="status">Loading customers…</p>
      ) : (
        children(data)
      )}
    </Box>
  )
}
