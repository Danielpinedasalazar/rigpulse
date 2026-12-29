// This history page combines three pieces of local form state, two cached HTTP queries and
// one user-triggered write.
// Each hook is called in the same order on every render.
import { useState } from 'react'                                                // Remember values between renders.
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'   // Track requests and cached server data.
import { acknowledgeAlert, getAlerts, getEquipment } from '../api'              // HTTP functions that call the C# API.
import type { Severity } from '../types'                                        // TypeScript shapes for API data.
import { Skeleton } from '../components/Skeleton'                               // Placeholder while a query loads.

export function Alerts() {

    // ------------------------------------------------------------
    // STEP 1: Remember the three selected filters.
    // ------------------------------------------------------------

    // Each state pair contains the current selection and a setter.
    // Severity is a union of two allowed names.
    // Adding '' represents no restriction.
    // The other two selects also produce strings.
    const [severity, setSeverity] = useState<Severity | ''>('')
    const [equipmentId, setEquipmentId] = useState('')
    const [hours, setHours] = useState('')

    // ------------------------------------------------------------
    // STEP 2: Load the inventory and filtered alert rows.
    // ------------------------------------------------------------

    // Rename data to machines to describe its role.
    // The same inventory query supplies dropdown options and display names for numeric equipment
    // IDs on alert rows.
    const { data: machines } = useQuery({
        queryKey: ['equipment'],
        queryFn: getEquipment,
    })

    // Destructure the collection and request status together.
    // Unlike machines, these results depend on all three filters.
    const { data: alerts, isPending, isError } = useQuery({
        // Example key ['alerts', 'Critical', '2', '24'].
        // Changing hours selects a separate cache entry.
        // The arrow function captures this render's filters for the next fetch.
        // 5000 ms is five seconds.
        queryKey: ['alerts', severity, equipmentId, hours],
        queryFn: () => getAlerts(severity, equipmentId, hours),  // Run with the current filter values when the cache requests data.
        refetchInterval: 5000,
    })

    // ------------------------------------------------------------
    // STEP 3: Prepare the acknowledgement request.
    // ------------------------------------------------------------

    // Retrieve the shared client created in main.tsx.
    // We need it to refresh related lists because one alert can appear in multiple filter
    // combinations.
    const queryClient = useQueryClient()

    // Register the write without running it during rendering.
    // Clicking a row calls mutate with Alert.id, which becomes the argument of acknowledgeAlert
    // in api.ts.
    const acknowledge = useMutation({
        mutationFn: acknowledgeAlert,  // Receives the numeric Alert.id from the clicked row.
        // After HTTP success, invalidate every query whose key starts with 'alerts'.
        // Active matches refetch and inactive ones become stale.
        // The next server response supplies the updated flag.
        onSuccess: () => queryClient.invalidateQueries({ queryKey: ['alerts']}),
    })

    // ------------------------------------------------------------
    // STEP 4: Render the filters and results.
    // ------------------------------------------------------------

    return (
        <div>
            <h2 className="mb-4 text-xl font-semibold">Alerts</h2>

            <div className="mb-4 flex gap-3">
                {/* A controlled select gets its displayed value from React. onChange reads a
                    DOM string. The as assertion narrows its type to the known option values
                    without validating it at runtime. */}
                <select
                    className="rounded-lg border border-neutral-800 bg-neutral-900 p-2"
                    value={severity}              // The state value determines which option is visible.
                    onChange={event => setSeverity(event.target.value as Severity | '')}
                >
                    <option value="">All severities</option>
                    <option value="Warning">Warning</option>
                    <option value="Critical">Critical</option>
                </select>

                {/* The visible label is Equipment.name. The option value starts as
                    Equipment.id, but event.target.value returns text. Optional chaining skips
                    the list until equipment has loaded. */}
                <select
                    className="rounded-lg border border-neutral-800 bg-neutral-900 p-2"
                    value={equipmentId}           // The string "2" selects Rig Bravo.
                    onChange={event => setEquipmentId(event.target.value)}
                >
                    <option value="">All machines</option>
                    {machines?.map(machine => (
                        <option key={machine.id} value={machine.id}>{machine.name}</option>
                    ))}
                </select>

                {/* Selecting "24" stores a duration. getAlerts converts it to a UTC start time
                    on each request, so the window keeps moving as the page polls. */}
                <select
                    className="rounded-lg border border-neutral-800 bg-neutral-900 p-2"
                    value={hours}                 // An empty string means all times.
                    onChange={event => setHours(event.target.value)}
                >
                    <option value="">Any time</option>
                    <option value="1">Last hour</option>
                    <option value="24">Last 24 hours</option>
                </select>
            </div>

            {/* ------------------------------------------------------------
                STEP 5: Distinguish loading, request failures and empty history.
                ------------------------------------------------------------ */}

            {/* Each && renders its right-hand element only when the condition passes.
                Distinguish an initial load, a failed read, a failed write and a successful
                empty result. */}
            {isPending && <Skeleton className="h-64" />}
            {isError && <p className="text-red-500">Could not load the alerts. Is the API running?</p>}
            {acknowledge.isError && <p className="text-red-500">Could not acknowledge the alert.</p>}
            {alerts?.length === 0 && <p className="text-neutral-500">No alerts in this period</p>}

            {/* ------------------------------------------------------------
                STEP 6: Build one table row per alert.
                ------------------------------------------------------------ */}

            {/* Require an existing, nonempty array before rendering headers and rows. The
                explicit comparison avoids rendering the number 0 into the page. */}
            {alerts && alerts.length > 0 && (
                <table className="w-full text-left text-sm">
                    <thead className="text-neutral-400">
                        <tr>
                            <th className="py-2">Time</th>
                            <th>Machine</th>
                            <th>Metric</th>
                            <th>Value</th>
                            <th>Severity</th>
                            <th></th>
                        </tr>
                    </thead>
                    <tbody>
                        {/* Each Alert.id is a stable row key, even when a new detection shifts
                            other rows down. Display the local detection time and format the
                            reading value to two decimal places. */}
                        {alerts.map(alert => (
                            <tr key={alert.id} className="border-t border-neutral-800">
                                <td className="py-2">{new Date(alert.createdAt).toLocaleString()}</td>
                                {/* The first ?. skips a missing list. find matches
                                    Equipment.id to Alert.equipmentId in browser memory. The
                                    second ?. handles a missing machine without throwing. */}
                                <td>{machines?.find(m => m.id === alert.equipmentId)?.name}</td>
                                <td>{alert.metric}</td>
                                <td>{alert.value.toFixed(2)}</td>
                                {/* === compares the severity string exactly. The conditional operator chooses
                                    red for Critical or amber for Warning without changing the stored value. */}
                                <td className={alert.severity === 'Critical' ? 'text-red-500' : 'text-amber-500'}>
                                    {alert.severity}
                                </td>
                                <td>
                                    {/* The server flag decides between a label and an action.
                                        The click callback captures this row's Alert.id. All
                                        rows share one mutation, so pending disables every
                                        acknowledgement button. */}
                                    {alert.acknowledged ? (
                                        <span className="text-neutral-500">Acknowledged</span>
                                    ) : (
                                        <button
                                            className="rounded-lg border border-neutral-700 px-2 py-1 hover:bg-neutral-800"
                                            onClick={() => acknowledge.mutate(alert.id)}  // Send this Alert.id, never its Reading.id.
                                            disabled={acknowledge.isPending}  // Prevent another click during the write.
                                        >
                                            Acknowledge
                                        </button>
                                    )}
                                </td>

                            </tr>
                        ))}
                    </tbody>
                </table>
            )}
        </div>
    )
}
