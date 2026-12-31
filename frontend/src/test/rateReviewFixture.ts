import { pending, rate } from './publicationFixture'
import type { Publication } from '../api/publications'
import type { RateComparison, RatePage } from '../api/rateReview'
export const rateRequest: Publication = { ...pending, kind: 'Rate', rate, versionId: rate.rateVersionId }
export const item: RateComparison = {
  firstAge: 35,
  firstSmoker: false,
  secondAge: 37,
  secondSmoker: true,
  termYears: 20,
  benefitCode: 'Life',
  coverBand: 'A',
  annualRate: '1.2500000000000000000000000001',
  previousRate: '1',
  percentageChange: '25.00',
}
export const page: RatePage = {
  page: 1,
  pageSize: 1,
  totalCount: 2,
  rateVersionId: rate.rateVersionId,
  previousRateVersionId: 'previous',
  items: [item],
}
