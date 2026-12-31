import type { RateClient } from '../api/rateClient'
import type { ProductClient } from '../api/productClient'
import type { MergeClient } from '../api/mergeClient'
import type { CustomerClient } from '../api/customerClient'
import type { ApprovalClient } from '../api/approvalClient'
import type { AdminClient } from '../api/adminClient'
import type { Profile } from '../api/profile'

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
      rates?: RateClient
      approvals?: ApprovalClient
      customers?: CustomerClient
      merges?: MergeClient
    } & Profile)
