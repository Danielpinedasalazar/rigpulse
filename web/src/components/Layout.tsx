// NavLink = a link that knows if it's the current page. Outlet = "draw the current page here".
import { NavLink, Outlet } from 'react-router'
import { useTelemetry } from '../hooks/useTelemetry'
// Toaster = the place on screen where the pop-ups appear.
import { Toaster } from 'sonner'

// The shape of what the pages receive: "whatever useTelemetry returns".
// ReturnType and typeof build that type for us, so we don't write it twice.
export type Telemetry = ReturnType<typeof useTelemetry>

// The sidebar entries, as data. to = the address, label = the visible text.
const LINKS = [
    { to: '/', label: 'Overview' },
    { to: '/equipment', label: 'Equipment' },
    { to: '/alerts', label: 'Alerts' },
    { to: '/ask', label: 'Ask AI' },
]

export function Layout() {
    // Called HERE and not in a page: Layout stays on screen when you change page,
    // so there is one connection and the readings are not lost.
    const telemetry = useTelemetry()

    return (
        <div className="flex min-h-screen bg-neutral-950 text-neutral-100">
            <nav className="w-52 border-r border-neutral-800 p-4">
                <h1 className="mb-6 text-xl font-bold">RigPulse</h1>

                {/* One NavLink for each entry of LINKS. */}
                {LINKS.map(link => (
                    <NavLink
                        key={link.to}
                        to={link.to}
                        // end: only mark "/" as current when the address is exactly "/".
                        end={link.to === '/'}
                        // NavLink calls this function and passes isActive (true on the current page).
                        className={({ isActive }) =>
                            `block rounded-lg px-3 py-2 ${isActive ? 'bg-neutral-800' : 'text-neutral-400'}`
                        }
                    >
                        {link.label}
                    </NavLink>
                ))}
            </nav>

            <div className="flex-1">
                {/* Top bar with the connection dot: green = live, red = disconnected. */}
                <header className="flex items-center justify-end gap-2 border-b border-neutral-800 px-8 py-3 text-sm">
                    <span className={`size-2 rounded-full ${telemetry.connected ? 'bg-green-500' : 'bg-red-500'}`} />
                    {telemetry.connected ? 'Live' : 'Disconnected'}
                </header>

                <main className="p-8">
                    {/* The current page goes here. context = data handed to that page. */}
                    <Outlet context={telemetry} />
                </main>
            </div>
            {/* Here in Layout, so pop-ups show on every page. */}
            <Toaster theme="dark" richColors />
        </div>
    )
}