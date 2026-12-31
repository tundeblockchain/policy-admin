import { Box, Button, Stack, Typography } from '@mui/material'
import { useState, type ReactNode } from 'react'
type Props<T> = {
  label: string
  blank: T
  render: (row: T, change: (next: T) => void, earlier: T[]) => ReactNode
  save: (rows: T[]) => void
}
export const editorGrid = {
  display: 'grid',
  gap: 2,
  gridTemplateColumns: { xs: '1fr', md: 'repeat(2,minmax(0,1fr))' },
}
export function OrderedEditor<T extends { code: string; position: number }>({
  label,
  blank,
  render,
  save,
}: Props<T>) {
  const [rows, setRows] = useState([{ id: 0, value: blank }])
  const [next, setNext] = useState(1)
  function move(index: number, to: number) {
    const items = [...rows]
    const [item] = items.splice(index, 1)
    items.splice(to, 0, item)
    setRows(items)
  }
  return (
    <form
      onSubmit={(e) => {
        e.preventDefault()
        save(rows.map(({ value }, index) => ({ ...value, position: index + 1 })))
      }}
    >
      <Stack spacing={2}>
        {rows.map(({ id, value }, index) => (
          <Stack key={id} spacing={2} sx={{ border: 1, borderColor: 'divider', borderRadius: 2, p: 2 }}>
            <Typography variant="h3">
              {label} {index + 1}
            </Typography>
            <Box sx={editorGrid}>
              {render(
                value,
                (updated) => setRows(rows.map((r) => (r.id === id ? { id, value: updated } : r))),
                rows.slice(0, index).map((r) => r.value),
              )}
            </Box>
            <Stack direction="row" useFlexGap flexWrap="wrap">
              <Button disabled={!index} onClick={() => move(index, index - 1)}>
                Move up
              </Button>
              <Button disabled={index === rows.length - 1} onClick={() => move(index, index + 1)}>
                Move down
              </Button>
              <Button disabled={rows.length === 1} onClick={() => setRows(rows.filter((r) => r.id !== id))}>
                Remove {label.toLowerCase()}
              </Button>
            </Stack>
          </Stack>
        ))}
        <Stack direction="row" flexWrap="wrap" useFlexGap spacing={2}>
          <Button
            onClick={() => {
              setRows([...rows, { id: next, value: blank }])
              setNext(next + 1)
            }}
          >
            Add {label.toLowerCase()}
          </Button>
          <Button type="submit" variant="contained">
            Save {label === 'Question' ? 'questionnaire' : 'rules'}
          </Button>
        </Stack>
      </Stack>
    </form>
  )
}
