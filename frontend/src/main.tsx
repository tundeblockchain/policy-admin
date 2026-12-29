import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router'
import '@fontsource-variable/inter/index.css'
import { App } from './App'

// PAS-18 will supply the Firebase-backed session. Never trust local storage or URL flags.
createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <App session={{ status: 'signedOut' }} />
    </BrowserRouter>
  </StrictMode>,
)
