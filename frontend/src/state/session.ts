import type { QuestionnaireClient } from '../api/questionnaireClient'
import type { QuestionnairePublicationClient } from '../api/questionnairePublicationClient'
import type { PublicationClient } from '../api/publicationClient'
import type { RateReviewClient } from '../api/rateReviewClient'
import type { RateClient } from '../api/rateClient'
import type { FormulaClient } from '../api/formulaClient'
import type { FormulaPublicationClient } from '../api/formulaPublicationClient'
import type { ProductClient } from '../api/productClient'
import type { MergeClient } from '../api/mergeClient'
import type { CustomerClient } from '../api/customerClient'
import type { ApprovalClient } from '../api/approvalClient'
import type { AdminClient } from '../api/adminClient'
import type { Profile } from '../api/profile'
import type { QuoteClient } from '../api/quoteClient'
import type { ApplicationClient } from '../api/applicationClient'

export type SignIn = (email: string, password: string) => Promise<void>
export type Session =
  | { status: 'signedOut'; signIn?: SignIn }
  | { status: 'loading' }
  | { status: 'denied'; signOut: () => void }
  | { status: 'error'; retry: () => void; signOut?: () => void }
  | ({
      status: 'ready'
      signOut: () => void
      admin?: AdminClient
      products?: ProductClient
      questionnaires?: QuestionnaireClient
      questionnairePublications?: QuestionnairePublicationClient
      rates?: RateClient
      formulas?: FormulaClient
      formulaPublications?: FormulaPublicationClient
      publications?: PublicationClient
      rateReview?: RateReviewClient
      approvals?: ApprovalClient
      customers?: CustomerClient
      quotes?: QuoteClient
      applications?: ApplicationClient
      merges?: MergeClient
    } & Profile)
