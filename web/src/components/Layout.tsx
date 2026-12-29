// The shared layout owns the persistent parts of the screen.
// NavLink understands the current URL and Outlet is the space reserved for a child route.
import { NavLink, Outlet } from 'react-router'         // Read the URL and navigate between pages.
import { useTelemetry } from '../hooks/useTelemetry'   // Live readings, alerts and connection status.
import { Toaster } from 'sonner'                       // Display notifications across the dashboard.

// ------------------------------------------------------------
// STEP 1: Describe the data shared with child pages.
// ------------------------------------------------------------

// In a type expression, typeof useTelemetry describes the hook function.
// ReturnType extracts the shape it returns, keeping Overview's context type synchronized
// with the hook.
export type Telemetry = ReturnType<typeof useTelemetry>

// ------------------------------------------------------------
// STEP 2: Define the sidebar destinations.
// ------------------------------------------------------------

// Separate navigation data from the repeated markup.
// Each destination must match a route declared in App.tsx.
const LINKS = [
    { to: '/', label: 'Overview' },
    { to: '/equipment', label: 'Equipment' },
    { to: '/alerts', label: 'Alerts' },
    { to: '/ask', label: 'Ask AI' },
]

// React calls this function to describe the layout.
// Hooks retain state across renders of the same mounted component.
export function Layout() {

    // ------------------------------------------------------------
    // STEP 3: Subscribe to live events in the shared parent.
    // ------------------------------------------------------------

    // Call the custom hook once here so navigating between child routes can preserve the
    // connection and recent samples.
    // Calling it independently on each page would create separate state.
    const telemetry = useTelemetry()

    // ------------------------------------------------------------
    // STEP 4: Render navigation, connection status and the current page.
    // ------------------------------------------------------------

    return (
        <div className="flex min-h-screen bg-neutral-950 text-neutral-100">
            {/* The outer flex row places the fixed-width sidebar beside the flexible content.
                Tailwind's min-h-screen sets a minimum height of one viewport. */}
            <nav className="w-52 border-r border-neutral-800 p-4">
                <h1 className="mb-6 text-xl font-bold">RigPulse</h1>

                {/* map transforms each link object into a NavLink. A stable destination is the
                    React key for that sibling. The to prop changes browser history without a
                    full document reload. */}
                {LINKS.map(link => (
                    <NavLink
                        key={link.to}   // Stable React identity for this sidebar entry.
                        to={link.to}    // Destination passed to React Router.
                        // Only the root link receives true.
                        // Equipment remains active on nested URLs such as /equipment/2.
                        end={link.to === '/'}
                        // NavLink calls this function with route state.
                        // Destructure isActive and interpolate one of two sets of Tailwind classes into a string.
                        className={({ isActive }) =>
                            `block rounded-lg px-3 py-2 ${isActive ? 'bg-neutral-800' : 'text-neutral-400'}`
                        }
                    >
                        {link.label}
                    </NavLink>
                ))}
            </nav>

            <div className="flex-1">
                {/* The same connection flag chooses both the dot color and the label. It
                    describes SignalR connectivity. A machine can still have stale data while
                    this says Live. */}
                <header className="flex items-center justify-end gap-2 border-b border-neutral-800 px-8 py-3 text-sm">
                    <span className={`size-2 rounded-full ${telemetry.connected ? 'bg-green-500' : 'bg-red-500'}`} />
                    {telemetry.connected ? 'Live' : 'Disconnected'}
                </header>

                <main className="p-8">
                    {/* The matched page renders here. Passing the telemetry object as context
                        lets Overview read it with useOutletContext without opening another
                        connection. */}
                    <Outlet context={telemetry} />
                </main>
            </div>
            {/* Sonner mounts one notification area across routes for query errors and critical
                live alerts. */}
            <Toaster theme="dark" richColors />
        </div>
    )
}
