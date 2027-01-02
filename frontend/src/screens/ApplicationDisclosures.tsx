import { Alert, Button, Paper, Stack, Typography } from '@mui/material'
import { DisclosureOperation as Operation } from '../api/disclosures'
import { DisclosureQuestions } from '../components/DisclosureQuestions'
import { DisclosureHistory } from '../components/DisclosureHistory'
import { startDisclosure } from '../state/disclosureForm'
import { useDisclosures, type Props } from '../state/useDisclosures'
import { focusHeading } from '../utils/focusHeading'
export function ApplicationDisclosures(props: Props) {
  const { summary } = props
  const {
    mount,
    retry,
    data,
    failure,
    reload,
    busy,
    draft,
    edit,
    current,
    notice,
    needsCheck,
    change,
    begin,
    perform,
  } = useDisclosures(props)
  const readOnly = data?.readOnly || Date.parse(summary.expiresAt) <= Date.now()
  return (
    <Stack spacing={2} ref={mount} key={retry} sx={{ mt: 2 }}>
      <Typography variant="h3" ref={focusHeading} tabIndex={-1}>
        Disclosures
      </Typography>
      {failure && (
        <Alert
          severity="error"
          ref={focusHeading}
          tabIndex={-1}
          action={!data && <Button onClick={reload}>Retry</Button>}
        >
          {failure}
        </Alert>
      )}
      {notice && (
        <Alert role="status" severity="success">
          {notice}
        </Alert>
      )}
      {((!data && !failure) || busy) && <Typography role="status">Checking disclosures…</Typography>}
      {data && (
        <>
          {readOnly && <Alert severity="info">Disclosures are read-only.</Alert>}
          {!data.canViewAnswers && !readOnly && (
            <Alert severity="info">
              Saved answers are restricted. Replacing a life requires all its answers again.
            </Alert>
          )}
          {draft && current ? (
            <Stack component="fieldset" disabled={busy} spacing={2} sx={{ border: 0, p: 0, minWidth: 0 }}>
              <Typography component="legend" fontWeight={700} ref={focusHeading} tabIndex={-1}>
                Life {current.life} · {summary.customerReferences[current.life - 1]}
              </Typography>
              <DisclosureQuestions
                fields={data.fields}
                input={draft}
                preview={current}
                needsCheck={needsCheck}
                change={change}
                confirm={edit}
              />
              <Stack direction="row" flexWrap="wrap" useFlexGap spacing={1}>
                <Button onClick={() => perform(Operation.Preview, draft)}>Update preview</Button>
                <Button
                  variant="contained"
                  disabled={needsCheck || current.issues.some((i) => i.kind !== 'Required')}
                  onClick={() => perform(Operation.Save, draft)}
                >
                  Save disclosures
                </Button>
                <Button
                  onClick={() => {
                    begin()
                    reload()
                  }}
                >
                  Discard edits
                </Button>
              </Stack>
            </Stack>
          ) : (
            <>
              {data.lives.map((life) => (
                <Stack component={Paper} variant="outlined" key={life.life} spacing={1} sx={{ p: 2 }}>
                  <Typography fontWeight={700}>
                    Life {life.life} · {summary.customerReferences[life.life - 1]}
                  </Typography>
                  <Typography>
                    {life.saved ? 'Saved' : 'Not started'} ·{' '}
                    {life.declared ? 'Declared' : 'Declaration required'} ·{' '}
                    {life.consented ? 'Consented' : 'Consent required'}
                  </Typography>
                  {life.saved && data.canViewAnswers && life.issues.length > 0 && (
                    <Typography color="warning.main">
                      Complete the required answers before submitting.
                    </Typography>
                  )}
                  {!readOnly && (
                    <Button variant="outlined" disabled={busy} onClick={() => begin(startDisclosure(life))}>
                      {life.saved ? (data.canViewAnswers ? 'Amend' : 'Replace') : 'Enter'} life {life.life}{' '}
                      disclosures
                    </Button>
                  )}
                </Stack>
              ))}
              {!readOnly && (
                <Button
                  variant="contained"
                  disabled={busy || !data.canSubmit}
                  onClick={() => perform(Operation.Submit)}
                >
                  {data.submissions.length ? 'Submit amendment' : 'Submit application'}
                </Button>
              )}
            </>
          )}
          <DisclosureHistory rows={data.submissions} />
        </>
      )}
    </Stack>
  )
}
