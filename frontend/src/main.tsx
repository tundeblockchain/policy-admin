import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router'
import '@fontsource-variable/inter/index.css'
import { App } from './App'

// PAS-18 will supply the Firebase-backed session. Never trust local storage or URL flags.
const root = document.getElementById('root')
if (!root) throw new Error('Missing root element')
createRoot(root).render(
  <StrictMode>
    <BrowserRouter>
      <App session={{ status: 'signedOut' }} />
    </BrowserRouter>
  </StrictMode>,
)
