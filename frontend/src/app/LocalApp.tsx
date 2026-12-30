import { useSyncExternalStore } from 'react'
import { initializeApp } from 'firebase/app'
import {
  browserSessionPersistence,
  connectAuthEmulator,
  initializeAuth,
  onAuthStateChanged,
  signInWithEmailAndPassword,
  signOut,
} from 'firebase/auth'
import { App } from './App'
import { createSessionStore } from '../state/sessionStore'

const firebase = initializeApp({ projectId: 'demo-policy-admin', apiKey: 'demo' })
const auth = initializeAuth(firebase, { persistence: browserSessionPersistence })
connectAuthEmulator(auth, 'http://127.0.0.1:9099')
const store = createSessionStore({
  observe: (receive) => onAuthStateChanged(auth, receive),
  signIn: async (email, password) => {
    await signInWithEmailAndPassword(auth, email, password)
  },
  signOut: () => signOut(auth),
})

if (import.meta.hot) import.meta.hot.dispose(() => store.dispose())

export function LocalApp() {
  const session = useSyncExternalStore(store.subscribe, store.getSnapshot)
  return <App session={session} />
}
