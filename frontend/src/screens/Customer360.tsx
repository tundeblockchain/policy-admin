import { useCallback, useId, useState } from 'react'
import { Box, Paper, Stack, Tab, Tabs, Typography } from '@mui/material'
import type { Customer } from '../api/customer'
import type { CustomerClient } from '../api/customerClient'
import { CustomerOverview, date } from '../components/CustomerOverview'
import { CustomerRead } from '../components/CustomerRead'
import { CustomerRelationships } from '../components/CustomerRelationships'
import { focusHeading } from '../utils/focusHeading'
import { gradients } from '../styles/theme'

const sections = ['Overview', 'Relationships', 'Linked records', 'Notes', 'Attachments'] as const
type Section = (typeof sections)[number]
type Props = { customer: Customer; client: CustomerClient; change?: () => void }

export function Customer360({ customer, client, change }: Props) {
  const {
    reference,
    details: { personal },
    checks,
  } = customer
  const [active, setActive] = useState<Section>('Overview')
  const prefix = useId()
  const read = useCallback(
    (signal: AbortSignal) => client.relationships(reference, signal),
    [reference, client],
  )
  const id = (section: Section) => prefix + section.replaceAll(' ', '-')
  function panel(section: Section) {
    if (section === 'Overview') return <CustomerOverview customer={customer} change={change} />
    if (section === 'Relationships')
      return (
        <CustomerRead read={read} subject="relationships">
          {(rows) => <CustomerRelationships rows={rows} />}
        </CustomerRead>
      )
    return (
      <Stack component={Paper} spacing={1} sx={{ p: 3 }}>
        <Typography variant="h2" component="h3">
          {section}
        </Typography>
        <Typography role="status">No {section.toLowerCase()} to show.</Typography>
        {section === 'Linked records' && (
          <Typography color="text.secondary">
            Quotes, applications, policies, payments, claims and documents will appear here when available.
          </Typography>
        )}
      </Stack>
    )
  }
  return (
    <Stack spacing={2} sx={{ minWidth: 0 }}>
      <Stack
        spacing={1}
        component={Paper}
        sx={{ p: 3, background: gradients.welcome, color: 'common.white' }}
      >
        <Typography fontWeight={600}>Customer 360° · {reference}</Typography>
        <Typography component="h2" variant="h5" ref={focusHeading} tabIndex={-1}>
          {personal.givenNames} {personal.surname}
        </Typography>
        <Stack direction={{ xs: 'column', md: 'row' }} spacing={{ xs: 1, md: 3 }}>
          <Typography>Born {date(personal.dateOfBirth)}</Typography>
          <Typography>Identity: {checks.identityStatus}</Typography>
          <Typography>Screening: {checks.screeningStatus}</Typography>
        </Stack>
      </Stack>
      <Paper sx={{ minWidth: 0 }}>
        <Tabs
          aria-label="Customer 360°"
          variant="scrollable"
          allowScrollButtonsMobile
          value={active}
          onChange={(_, value: Section) => setActive(value)}
        >
          {sections.map((section) => (
            <Tab
              key={section}
              value={section}
              label={section}
              id={id(section)}
              aria-controls={id(section) + '-panel'}
            />
          ))}
        </Tabs>
      </Paper>
      {sections.map((section) => (
        <Box
          key={section}
          role="tabpanel"
          aria-labelledby={id(section)}
          id={id(section) + '-panel'}
          hidden={section !== active}
          tabIndex={0}
          sx={{ '&:focus-visible': { outline: 'solid', outlineColor: 'primary.main' } }}
        >
          {section === active && panel(section)}
        </Box>
      ))}
    </Stack>
  )
}
