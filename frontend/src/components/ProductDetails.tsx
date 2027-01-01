import { Typography } from '@mui/material'
import type { Version } from '../api/products'
import { reference } from '../utils/questionnaireReferences'
const gbp = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' })

export function ProductDetails({ version: v }: { version: Version }) {
  return (
    <>
      <Typography>
        Entry age {v.minimumEntryAge}–{v.maximumEntryAge} · Term {v.minimumTermYears}–{v.maximumTermYears}{' '}
        years · Maximum expiry age {v.maximumExpiryAge}
      </Typography>
      <Typography>
        {[v.allowSingle && 'Single life', v.allowJointFirstDeath && 'Joint first death']
          .filter(Boolean)
          .join(' · ')}{' '}
        · {gbp.format(v.minimumCoverGbp)}–{gbp.format(v.maximumCoverGbp)}
      </Typography>
      {v.minimumCriticalIllnessGbp !== null && v.maximumCriticalIllnessGbp !== null && (
        <Typography>
          Critical illness ·{' '}
          {[v.allowAccelerated && 'Accelerated', v.allowAdditional && 'Additional']
            .filter(Boolean)
            .join(' · ')}{' '}
          · {gbp.format(v.minimumCriticalIllnessGbp)}–{gbp.format(v.maximumCriticalIllnessGbp)}
        </Typography>
      )}
      <Typography>
        Cover bands {v.coverBands.join(', ')} · {v.ratePrecision} decimal places · Zero rates{' '}
        {v.allowZeroRates ? 'allowed' : 'blocked'}
      </Typography>
      <Typography color="text.secondary" variant="body2">
        Product version {reference('PRD', v.productVersionId)}
      </Typography>
    </>
  )
}
