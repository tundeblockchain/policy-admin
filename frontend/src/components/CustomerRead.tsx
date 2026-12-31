import { Alert, Box, Button } from '@mui/material'
import { type ReactNode, useCallback, useState } from 'react'
import { CustomerError } from '../api/customerClient'

type Props<T> = {
  subject?: string
  conflict?: string
  read: (signal: AbortSignal) => Promise<T>
  children: (data: T) => ReactNode
}
export function CustomerRead<T>({ read, children, conflict, subject = 'customers' }: Props<T>) {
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
      ) : status === 409 && conflict ? (
        <Alert severity="warning">{conflict}</Alert>
      ) : status ? (
        <Alert severity="error" action={<Button onClick={retry}>Try again</Button>}>
          Unable to load {subject}.
        </Alert>
      ) : data === undefined ? (
        <p role="status">Loading {subject}…</p>
      ) : (
        children(data)
      )}
    </Box>
  )
}
