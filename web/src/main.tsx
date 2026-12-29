// Browser entry point.
// Vite loads this module from index.html.
// Named imports in braces select exports from libraries.
// App is the default export of our local App.tsx module.
import { StrictMode } from 'react'                                                     // Extra development checks.
import { createRoot } from 'react-dom/client'                                          // Mount React inside the root DOM element.
import { QueryCache, QueryClient, QueryClientProvider } from '@tanstack/react-query'   // Track requests and cached server data.
import { toast } from 'sonner'                                                         // Display notifications across the dashboard.
import { BrowserRouter } from 'react-router'                                           // Read the URL and navigate between pages.
// This import has a side effect.
// It brings in the Tailwind styles used by className throughout the component tree.
import './index.css'          // Tailwind utilities for all pages.
import App from './App.tsx'   // Top-level route definitions.

// ------------------------------------------------------------
// STEP 1: Create one shared cache before mounting React.
// ------------------------------------------------------------

// Create one client at module load.
// Its cache holds HTTP results under keys such as ['equipment'].
// Keeping it outside React components preserves cached results across renders and page
// changes.
const queryClient = new QueryClient({
    queryCache: new QueryCache({
        // The cache calls this callback when a query fails.
        // A shared Sonner ID updates the same notification during several failures.
        // The text is generic, so even a server error can look like a connection problem here.
        onError: () => {              // Runs when a query ends in an error.
            toast.error('Cannot reach the API. Is it running?', { id: 'api-down' })
        },
    }),
})

// ------------------------------------------------------------
// STEP 2: Mount the router and query provider inside the root element.
// ------------------------------------------------------------

// Look up the existing HTML element by ID.
// The ! tells TypeScript we expect a match.
// If the element is missing at runtime, createRoot still fails. render asks React to manage
// the child nodes of this element.
createRoot(document.getElementById('root')!).render(
    // StrictMode adds development checks, including an extra setup and cleanup cycle for
    // effects.
    // The telemetry connection must tolerate being started and stopped again.
    <StrictMode>
        {/* The provider makes this client available to useQuery and useMutation below it.
            BrowserRouter listens to browser history so App can choose a page from the current
            URL. */}
        <QueryClientProvider client={queryClient}>
            {/* BrowserRouter supplies the current location. App chooses the matching route. */}
            <BrowserRouter>
                <App />
            </BrowserRouter>
        </QueryClientProvider>
    </StrictMode>,
)
