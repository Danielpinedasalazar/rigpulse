import { useState } from 'react'
// useQuery = "get this data, and tell me if it's loading or failed".
// useMutation = for actions that change data. 
// useQueryClient = access to the remembered answers.
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { acknowledgeAlert, getAlerts, getEquipment } from '../api'
import type { Severity } from '../types'
import { Skeleton } from '../components/Skeleton'

export function Alerts() {
    // What is chosen in each of the 3 dropdowns. '' = "All".
    const [severity, setSeverity] = useState<Severity | ''>('')
    const [equipmentId, setEquipmentId] = useState('')
    const [hours, setHours] = useState('')

    // The machines, to show "Rig Alpha" instead of the number 1.
    // data: machines = take "data" and call it "machines".
    const { data: machines } = useQuery({
        queryKey: ['equipment'],        // the name under which the answer is remembered
        queryFn: getEquipment,          // the function that fetches it
    })

    // isPending = no data yet. isError = the request failed.
    const { data: alerts, isPending, isError } = useQuery({
        // The filters are part of the name: change one and it fetches again by itself.
        queryKey: ['alerts', severity, equipmentId, hours],
        // () => ... = a function to be called later, with the current filters.
        queryFn: () => getAlerts(severity, equipmentId, hours),
        // Ask again every 5 seconds, so new alerts appear.
        refetchInterval: 5000,
    })

    // The same QueryClient you created in main.tsx
    const queryClient = useQueryClient()

    const acknowledge = useMutation({
        // The function to run. It receives whatever you pass to acknowledge.mutate(...)
        mutationFn: acknowledgeAlert,
        // Runs only if it worked
        // invlaidateQueries = "this data is old now, fetch again"
        // ['alerts'] matches every key that starts with 'alerts', with any filters
        onSuccess: () => queryClient.invalidateQueries({ queryKey: ['alerts']}),
    })

    return (
        <div>
            <h2 className="mb-4 text-xl font-semibold">Alerts</h2>

            <div className="mb-4 flex gap-3">
                {/* value = what is shown. onChange = runs when the user picks another. */}
                <select
                    className="rounded-lg border border-neutral-800 bg-neutral-900 p-2"
                    value={severity}
                    // event.target.value is any text; "as" tells TypeScript which ones it can be.
                    onChange={event => setSeverity(event.target.value as Severity | '')}
                >
                    <option value="">All severities</option>
                    <option value="Warning">Warning</option>
                    <option value="Critical">Critical</option>
                </select>

                <select
                    className="rounded-lg border border-neutral-800 bg-neutral-900 p-2"
                    value={equipmentId}
                    onChange={event => setEquipmentId(event.target.value)}
                >
                    <option value="">All machines</option>
                    {/* machines?. = nothing to loop over until they arrive. */}
                    {machines?.map(machine => (
                        <option key={machine.id} value={machine.id}>{machine.name}</option>
                    ))}
                </select>

                <select
                    className="rounded-lg border border-neutral-800 bg-neutral-900 p-2"
                    value={hours}
                    onChange={event => setHours(event.target.value)}
                >
                    <option value="">Any time</option>
                    <option value="1">Last hour</option>
                    <option value="24">Last 24 hours</option>
                </select>
            </div>

            {/* condition && something = show "something" only if the condition is true. */}
            {isPending && <Skeleton className="h-64" />}
            {isError && <p className="text-red-500">Could not load the alerts. Is the API running?</p>}
            {acknowledge.isError && <p className="text-red-500">Could not acknowledge the alert.</p>}
            {alerts?.length === 0 && <p className="text-neutral-500">No alerts in this period</p>}

            {/* The table only appears when there is at least one alert. */}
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
                        {/* One row per alert. key = Alert.id, so React can tell rows apart. */}
                        {alerts.map(alert => (
                            <tr key={alert.id} className="border-t border-neutral-800">
                                {/* The text date -> a Date -> your local format. */}
                                <td className="py-2">{new Date(alert.createdAt).toLocaleString()}</td>
                                {/* find = the first machine whose id matches (C#: FirstOrDefault). */}
                                <td>{machines?.find(m => m.id === alert.equipmentId)?.name}</td>
                                <td>{alert.metric}</td>
                                <td>{alert.value.toFixed(2)}</td>
                                <td className={alert.severity === 'Critical' ? 'text-red-500' : 'text-amber-500'}>
                                    {alert.severity}
                                </td>
                                <td>
                                    {/* Already acknowledged: show text. Otherwise: show the button. */}
                                    {alert.acknowledged ? (
                                        <span className="text-neutral-500">Acknowledged</span>
                                    ) : (
                                        <button
                                            className="rounded-lg border border-neutral-700 px-2 py-1 hover:bg-neutral-800"
                                            // () => ... so it runs on click, not while drawing the table.
                                            // alert.id = the Alert's own id, not runId or readingId.
                                            onClick={() => acknowledge.mutate(alert.id)}
                                            // isPending = a request is on its way, so block double clicks.
                                            disabled={acknowledge.isPending}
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