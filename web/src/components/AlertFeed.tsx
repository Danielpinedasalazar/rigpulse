import type { Alert, Equipment } from '../types'

// The props this component receives from Overview.
type Props = {
    alerts: Alert[]             // newest first, as the API sends them
    machines: Equipment[]       // to show the name instead of the number
}

export function AlertFeed({ alerts, machines }: Props) {
    return (
        <div className="mt-4 rounded-xl border border-neutral-800 bg-neutral-900 p-4">
            <p className="mb-2 text-sm text-neutral-400">Latest alerts</p>

            {alerts.length === 0 && <p className="text-neutral-500">No alerts yet</p>}

            <ul>
                {/* slice(0, 8) = only the first 8 (C#: Take(8)). */}
                {alerts.slice(0, 8).map(alert => (
                    // key = Alert.id, so React can tell the rows apart.
                    <li key={alert.id} className="flex items-center gap-3 border-t border-neutral-800 py-2 text-sm">
                        {/* The badge: red for Critical, amber for Warning. */}
                        <span
                            className={`w-20 rounded-full px-2 py-0.5 text-center text-xs ${
                                alert.severity === 'Critical'
                                    ? 'bg-red-500/20 text-red-400'
                                    : 'bg-amber-500/20 text-amber-400'
                            }`}
                        >
                            {alert.severity}
                        </span>

                        {/* find = the machine whose id matches. ?. = nothing if not loaded yet. */}
                        <span>{machines.find(m => m.id === alert.equipmentId)?.name}</span>

                        {/* toFixed(2) = two decimals. */}
                        <span className="text-neutral-400">{alert.metric} {alert.value.toFixed(2)}</span>

                        {/* Only the time of day, pushed to the right. */}
                        <span className="ml-auto text-neutral-500">
                            {new Date(alert.createdAt).toLocaleTimeString()}
                        </span>
                    </li>
                ))}
            </ul>
        </div>
    )
}