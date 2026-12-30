import { expect, it, vi } from 'vitest'
import { createSessionStore, type AuthClient } from './sessionStore'
import type { Identity, Profile, readProfile } from '../api/profile'

const user = { getIdToken: vi.fn() }
const staff = { displayName: 'Sam', roles: ['Staff'], permissions: ['internal.view'], brokerageId: null }
const broker = {
  displayName: 'Alex',
  roles: ['Broker'],
  permissions: ['dashboard.view'],
  brokerageId: 'demo-brokerage-a',
}

function setup() {
  let notify: (identity: Identity | null) => void = () => {}
  const client: AuthClient = {
    signIn: vi.fn(),
    signOut: vi.fn().mockResolvedValue(undefined),
    observe: (receive) => {
      notify = receive
      return vi.fn()
    },
  }
  const read = vi.fn<typeof readProfile>()
  const store = createSessionStore(client, read)
  return { notify, client, read, store }
}

it('cancels the first request and ignores its result after an account switch', async () => {
  const { notify, read, store } = setup()
  let resolve: (profile: Profile) => void = () => {}
  const first = new Promise<Profile>((done) => {
    resolve = done
  })
  read.mockReturnValueOnce(first).mockResolvedValueOnce(broker)
  notify(user)
  expect(store.getSnapshot().status).toBe('loading')
  notify({ getIdToken: vi.fn() })
  expect(read.mock.calls[0][1].aborted).toBe(true)
  await Promise.resolve()
  expect(store.getSnapshot()).toMatchObject(broker)
  resolve(staff)
  await first
  expect(store.getSnapshot()).toMatchObject(broker)
  notify(null)
  expect(store.getSnapshot().status).toBe('signedOut')
})

it('supports manual retry and clears the profile immediately on sign-out', async () => {
  const { notify, read, store, client } = setup()
  read.mockRejectedValueOnce(new Error()).mockResolvedValueOnce(staff)
  notify(user)
  await Promise.resolve()
  const error = store.getSnapshot()
  if (error.status !== 'error') throw new Error('Expected a recoverable error')
  error.retry()
  await Promise.resolve()
  const ready = store.getSnapshot()
  if (ready.status !== 'ready') throw new Error('Expected a profile')
  ready.signOut()
  expect(store.getSnapshot().status).toBe('loading')
  expect(client.signOut).toHaveBeenCalledOnce()
  await Promise.resolve()
  expect(store.getSnapshot().status).toBe('signedOut')
})

it('signs out expired credentials but leaves denied users able to sign out themselves', async () => {
  const { notify, read, store, client } = setup()
  read.mockResolvedValueOnce('denied').mockResolvedValueOnce('expired')
  notify(user)
  await Promise.resolve()
  expect(store.getSnapshot().status).toBe('denied')
  expect(client.signOut).not.toHaveBeenCalled()
  notify(user)
  await Promise.resolve()
  expect(client.signOut).toHaveBeenCalledOnce()
  await Promise.resolve()
  expect(store.getSnapshot().status).toBe('signedOut')
})
