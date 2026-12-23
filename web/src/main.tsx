import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
// QueryClient = the memory where TanStack Query keeps the answers from the API.
// QueryClientProvider = makes that memory available to every component inside it.
// QueryCache = the list of all the queries. It lets us react to any error in one place.
import { QueryCache, QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { toast } from 'sonner'
import { BrowserRouter } from 'react-router'
import './index.css'
import App from './App.tsx'

// Created once, outside any component, so it's never reset by a redraw.
const queryClient = new QueryClient({
    queryCache: new QueryCache({
        // Runs when any useQuery fails, after it has already retried 3 times.
        onError: () => {
            // The fixed id means one pop-up, not one for every failed query.
            toast.error('Cannot reach the API. Is it running?', { id: 'api-down' })
        },
    }),
})

createRoot(document.getElementById('root')!).render(
    <StrictMode>
        <QueryClientProvider client={queryClient}>
            <BrowserRouter>
                <App />
            </BrowserRouter>
        </QueryClientProvider>
    </StrictMode>,
)