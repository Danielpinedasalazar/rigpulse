// Overview combines three sources in the browser.
// Layout supplies live samples, HTTP supplies equipment and 24-hour alert history, and a
// local clock determines which samples are fresh.
import { useEffect, useState } from 'react'                     // React hooks for component state and effects.
import { useQuery } from '@tanstack/react-query'                // Track requests and cached server data.
import { useOutletContext } from 'react-router'                 // Read telemetry supplied by Layout.
import { getAlerts, getEquipment } from '../api'                // HTTP functions that call the C# API.
import { KpiTile } from '../components/KpiTile'                 // Display one summary value.
import type { Telemetry } from '../components/Layout'           // Return type of the shared telemetry hook.
import { MachineCard } from '../components/MachineCard'         // Display one machine and its latest sample.
import { VibrationChart } from '../components/VibrationChart'   // Compare live vibration by machine.
import { AlertFeed } from '../components/AlertFeed'             // Show the eight most recent alerts.
import { Skeleton } from '../components/Skeleton'               // Placeholder while a query loads.

// An underscore separates digits for readability.
// 15_000 means 15,000 milliseconds.
// The strict comparison below excludes a sample exactly 15 seconds old.
const ONLINE_LIMIT = 15_000

export function Overview() {

    // ------------------------------------------------------------
    // STEP 1: Read live samples from Layout.
    // ------------------------------------------------------------

    // Read the shared Outlet context and destructure only its readings property.
    // The Telemetry type comes from the hook's return type.
    // No new subscription to the hub is opened here.
    const { readings } = useOutletContext<Telemetry>()

    // ------------------------------------------------------------
    // STEP 2: Fetch the inventory and the last 24 hours of alerts.
    // ------------------------------------------------------------

    // Rename the query result's data field to machines.
    // Default to [] while it is undefined, so map and length are safe immediately. isPending
    // belongs to this equipment query alone.
    const { data: machines = [], isPending } = useQuery({
        // The key identifies a cache entry shared with EquipmentDetail and Alerts. queryFn receives
        // a function reference for TanStack Query to call when a fetch is needed.
        queryKey: ['equipment'],
        queryFn: getEquipment,        // Pass the function itself so the cache can call it later.
    })

    // Two empty filters mean every severity and machine.
    // The arrow function defers the call and supplies '24' when invoked.
    // Poll every five seconds while active.
    // This count includes history from before the browser connected.
    const { data: dayAlerts } = useQuery({
        queryKey: ['alerts', '', '', '24'],  // Key order: category, severity, machine, hours.
        queryFn: () => getAlerts('', '', '24'),
        refetchInterval: 5000,        // 5,000 milliseconds between scheduled refreshes.
    })

    // ------------------------------------------------------------
    // STEP 3: Keep the clock moving even if the machines stop sending data.
    // ------------------------------------------------------------

    // Passing an initializer function lets React compute the first time when initializing state.
    // Later renders read the stored millisecond value until setNow updates it.
    const [now, setNow] = useState(() => Date.now())

    // A silent machine sends no event to trigger a render.
    // Update the clock every second so old samples can age out.
    // [] avoids starting another timer on every tick.
    // Cleanup stops it when leaving Overview.
    useEffect(() => {
        const timer = setInterval(() => setNow(Date.now()), 1000)

        return () => clearInterval(timer)  // Cleanup prevents duplicate clocks.
    }, [])

    // ------------------------------------------------------------
    // STEP 4: Choose the newest sample from each online machine.
    // ------------------------------------------------------------

    // This derived array is recomputed during rendering.
    // It contains at most one LiveReading per machine, so a faster machine gets no extra weight
    // in the average.
    const online = machines
        // Use Equipment.id to look up the bucket populated with LiveReading.equipmentId.
        // Optional chaining skips missing buckets. at(-1) returns the last arrival or undefined for
        // an empty list.
        .map(machine => readings[machine.id]?.at(-1))
        // Keep a sample only if it exists AND is younger than the limit. && short-circuits, so
        // missing readings never reach the timestamp access. getTime converts the ISO date to
        // milliseconds for subtraction.
        .filter(reading =>
            reading !== undefined &&                                     // && skips the second check if the sample is missing.
            now - new Date(reading.timestamp).getTime() < ONLINE_LIMIT   // Keep ages under 15 seconds.
        )

    // ------------------------------------------------------------
    // STEP 5: Calculate the two live sensor statistics.
    // ------------------------------------------------------------

    // For values [1.2, 3.9], spread turns the array into Math.max(1.2, 3.9). toFixed returns the
    // string "3.90".
    // The empty branch avoids displaying negative infinity.
    const highestVibration = online.length > 0
        ? Math.max(...online.map(reading => reading!.vibration)).toFixed(2)
        : '-'

    // reading represents the latest sample for one online machine.
    // reduce starts sum at 0 and adds each temperature. For 72 and 76, sum becomes 148.
    // Divide by online.length to get 74. toFixed(1) returns the string "74.0".
    // The ! tells TypeScript the filter removed undefined entries. With no samples, show "-".
    const averageTemperature = online.length > 0
        ? (online.reduce((sum, reading) => sum + reading!.temperature, 0) / online.length).toFixed(1)
        : '-'

    // ------------------------------------------------------------
    // STEP 6: Pass the results to the cards, chart and alert feed.
    // ------------------------------------------------------------

    return (
        // The fragment groups sibling elements without adding a wrapper to the browser's DOM.
        <>
            {/* Tailwind uses a grid with gaps and switches to four columns at the md
                breakpoint. The first tile compares fresh machines with the entire equipment
                list. */}
            <div className="mb-4 grid gap-4 md:grid-cols-4">
                <KpiTile title="Machines online" value={`${online.length} / ${machines.length}`} />
                {/* Optional chaining yields undefined before the request completes. The ??
                    fallback displays a dash then, but preserves a genuine count of zero. */}
                <KpiTile title="Alerts (24 h)" value={dayAlerts?.length ?? '-'} />
                <KpiTile title="Highest vibration now" value={highestVibration} />
                <KpiTile title="Average temperature" value={averageTemperature} />
            </div>

            <div className="grid gap-4 md:grid-cols-3">
                {/* The && expression renders three loading placeholders while the inventory
                    request is pending. The numbers serve as stable keys for these fixed
                    positions. */}
                {isPending && [1, 2, 3].map(n => <Skeleton key={n} className="h-48" />)}

                {/* Render one card per machine. The card can show the last received sample even
                    after the online calculation has excluded it as stale. */}
                {machines.map(machine => (
                    <MachineCard
                        key={machine.id}                        // Stable identity for this card.
                        name={machine.name}                     // Equipment.name from HTTP.
                        type={machine.type}                     // Equipment.type from HTTP.
                        latest={readings[machine.id]?.at(-1)}   // Last arrival from SignalR, possibly undefined.
                    />
                ))}
            </div>

            {/* The chart receives the entire in-memory history for each machine. The feed
                receives the same HTTP list as the alert tile, defaulting to [] while data is
                unavailable. */}
            <VibrationChart machines={machines} readings={readings} />
            <AlertFeed alerts={dayAlerts ?? []} machines={machines} />
        </>
    )
}
