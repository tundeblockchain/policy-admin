import { expect, it } from 'vitest'
import { defaults } from '../test/productFixture'
import { initialForm, validCoverAmounts } from './productForm'

it.each(['minimumCoverGbp', 'maximumCoverGbp', 'minimumCriticalIllnessGbp', 'maximumCriticalIllnessGbp'])(
  'prevents silent rounding of %s',
  (field) => {
    const form = {
      ...initialForm(defaults),
      minimumCriticalIllnessGbp: '100.01',
      maximumCriticalIllnessGbp: '200.02',
    }
    expect(validCoverAmounts(form)).toBe(true)
    expect(validCoverAmounts({ ...form, [field]: '80000000000000.01' })).toBe(false)
  },
)
