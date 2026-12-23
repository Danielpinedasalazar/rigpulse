import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
// QueryClient = the memory where TanStack Query keeps the answers from the API.
// QueryClientProvider = makes that memory available to every component inside it.
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { BrowserRouter } from 'react-router'
import './index.css'
import App from './App.tsx'

// Created once, outside any component, so it's never reset by a redraw.
const queryClient = new QueryClient()

createRoot(document.getElementById('root')!).render(
    <StrictMode>
        <QueryClientProvider client={queryClient}>
            <BrowserRouter>
                <App />
            </BrowserRouter>
        </QueryClientProvider>
    </StrictMode>,
)