import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router'
import '@fontsource-variable/inter/index.css'
import { App } from './app/App'

// Development emulator access must never be enabled in a hosted build.
const local = import.meta.env.DEV && ['localhost', '127.0.0.1', '[::1]'].includes(location.hostname)
const LocalApp = local ? (await import('./app/LocalApp')).LocalApp : null
const root = document.getElementById('root')
if (!root) throw new Error('Missing root element')
createRoot(root).render(
  <StrictMode>
    <BrowserRouter>{LocalApp ? <LocalApp /> : <App session={{ status: 'signedOut' }} />}</BrowserRouter>
  </StrictMode>,
)
