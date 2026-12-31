import { useRef, useState } from 'react'
import { Button, Stack, TextField } from '@mui/material'
import type { Pair } from '../api/customerMerge'
import { validReference } from '../api/customer'

type Props = { pair?: Pair; setPair: (pair?: Pair) => void; busy: boolean }
export function MergePair({ pair, setPair, busy }: Props) {
  const first = useRef<HTMLInputElement>(null)
  const second = useRef<HTMLInputElement>(null)
  const [survivor, setSurvivor] = useState('')
  const [duplicate, setDuplicate] = useState('')
  const [tried, setTried] = useState(false)
  const same = survivor === duplicate
  const hint = 'Enter a customer reference such as CUS-000001.'
  const invalidSurvivor = !validReference(survivor)
  const invalidDuplicate = !validReference(duplicate) || same
  function compare() {
    setTried(true)
    if (invalidSurvivor) first.current?.focus()
    else if (invalidDuplicate) second.current?.focus()
    else setPair({ survivor, duplicate })
  }
  return (
    <Stack
      spacing={2}
      component="form"
      onSubmit={(e) => {
        e.preventDefault()
        if (!pair) compare()
      }}
    >
      <TextField
        inputRef={first}
        label="Surviving reference"
        value={survivor}
        disabled={!!pair}
        error={tried && invalidSurvivor}
        helperText={tried && invalidSurvivor ? hint : 'This reference will be kept.'}
        onChange={(e) => setSurvivor(e.target.value.trim().toUpperCase())}
      />
      <TextField
        inputRef={second}
        label="Duplicate reference"
        value={duplicate}
        disabled={!!pair}
        error={tried && invalidDuplicate}
        helperText={
          tried && invalidDuplicate
            ? same && duplicate
              ? 'Choose two different customers.'
              : hint
            : 'This record will be archived.'
        }
        onChange={(e) => setDuplicate(e.target.value.trim().toUpperCase())}
      />
      {pair ? (
        <Button disabled={busy} type="button" onClick={() => setPair()}>
          Change references
        </Button>
      ) : (
        <Button type="submit" variant="contained">
          Compare customers
        </Button>
      )}
    </Stack>
  )
}
