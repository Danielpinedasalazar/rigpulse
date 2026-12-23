import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
// BrowserRouter watches the address bar and tells React which page to show.
import { BrowserRouter } from 'react-router'
import './index.css'
import App from './App.tsx'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    {/* Everything inside the BrowserRouter can use routes and links */}
    <BrowserRouter>
      <App />
    </BrowserRouter>
  </StrictMode>
)