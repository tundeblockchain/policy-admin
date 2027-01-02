import { questionnaireClient } from '../api/questionnaireClient'
import { questionnairePublicationClient } from '../api/questionnairePublicationClient'
import { publicationClient } from '../api/publicationClient'
import { rateReviewClient } from '../api/rateReviewClient'
import { rateClient } from '../api/rateClient'
import { formulaClient } from '../api/formulaClient'
import { formulaPublicationClient } from '../api/formulaPublicationClient'
import { productClient } from '../api/productClient'
import { configurationRequest } from '../api/configurationRequest'
import { mergeClient } from '../api/mergeClient'
import { customerClient } from '../api/customerClient'
import { quoteClient } from '../api/quoteClient'
import { applicationClient } from '../api/applicationClient'
import { approvalClient } from '../api/approvalClient'
import type { Session, SignIn } from './session'
import { adminClient } from '../api/adminClient'
import { readProfile, type Identity } from '../api/profile'

export type AuthClient = {
  signIn: SignIn
  signOut: () => Promise<void>
  observe: (receive: (user: Identity | null) => void) => () => void
}

export function createSessionStore(client: AuthClient, read = readProfile) {
  let snapshot: Session = { status: 'loading' }
  let active: AbortController | undefined
  const listeners = new Set<() => void>()

  function publish(session: Session) {
    snapshot = session
    listeners.forEach((notify) => notify())
  }

  function signOut() {
    active?.abort()
    const request = new AbortController()
    active = request
    publish({ status: 'loading' })
    void client.signOut().then(
      () => {
        if (!request.signal.aborted) load(null)
      },
      () => {
        if (!request.signal.aborted) publish({ status: 'error', retry: signOut })
      },
    )
  }

  function load(identity: Identity | null) {
    active?.abort()
    if (!identity) {
      publish({ status: 'signedOut', signIn: client.signIn })
      return
    }

    const request = new AbortController()
    active = request
    publish({ status: 'loading' })
    void read(identity, request.signal).then(
      (profile) => {
        if (request.signal.aborted) return
        if (profile === 'expired') return signOut()
        if (profile === 'denied') return publish({ status: 'denied', signOut })
        const approvals = approvalClient(identity, request.signal, signOut, () => load(identity))
        const requestConfiguration = configurationRequest(identity, request.signal, signOut, () =>
          load(identity),
        )
        const admin = adminClient(identity, request.signal, () => load(identity), signOut)
        publish({
          status: 'ready',
          ...profile,
          signOut,
          admin,
          products: productClient(requestConfiguration),
          questionnaires: questionnaireClient(requestConfiguration),
          questionnairePublications: questionnairePublicationClient(requestConfiguration),
          rates: rateClient(requestConfiguration),
          quotes: quoteClient(requestConfiguration),
          applications: applicationClient(
            requestConfiguration,
            profile.brokerageId === null && profile.permissions.includes('medical.fetch'),
            profile.permissions,
          ),
          formulas: formulaClient(requestConfiguration),
          formulaPublications: formulaPublicationClient(requestConfiguration),
          publications: publicationClient(requestConfiguration),
          rateReview: rateReviewClient(requestConfiguration),
          approvals,
          merges: mergeClient(identity, profile, request.signal, signOut, () => load(identity)),
          customers: customerClient(identity, request.signal, signOut, () => load(identity)),
        })
      },
      () => {
        if (!request.signal.aborted) publish({ status: 'error', retry: () => load(identity), signOut })
      },
    )
  }

  const unsubscribe = client.observe(load)
  return {
    getSnapshot: () => snapshot,
    subscribe: (listener: () => void) => {
      listeners.add(listener)
      return () => listeners.delete(listener)
    },
    dispose() {
      active?.abort()
      unsubscribe()
      listeners.clear()
    },
  }
}
