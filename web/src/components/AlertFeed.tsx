import type { Alert, Equipment } from '../types'      // TypeScript shapes for API data.

// ------------------------------------------------------------
// STEP 1: Receive the filtered alerts and inventory from Overview.
// ------------------------------------------------------------

// Overview supplies HTTP alerts ordered newest first by detection time and the equipment
// list needed to translate each numeric equipmentId into a name.
type Props = {
    alerts: Alert[]         // Newest first, ordered by Alert.createdAt.
    machines: Equipment[]   // Match Equipment.id with Alert.equipmentId.
}

// ------------------------------------------------------------
// STEP 2: Render a preview of the newest detections.
// ------------------------------------------------------------

// Destructure two arrays from props.
// This component only displays a preview.
// Acknowledgement lives on the Alerts page.
export function AlertFeed({ alerts, machines }: Props) {
    return (
        <div className="mt-4 rounded-xl border border-neutral-800 bg-neutral-900 p-4">
            <p className="mb-2 text-sm text-neutral-400">Latest alerts</p>

            {/* When the comparison is true, && returns the paragraph. Overview also passes an
                empty array while its history request is pending. */}
            {alerts.length === 0 && <p className="text-neutral-500">No alerts yet</p>}

            <ul>
                {/* slice includes index 0 and excludes 8. map converts up to eight alerts into
                    list items without altering the full array used by the count tile. Alert.id
                    identifies each sibling across updates. */}
                {alerts.slice(0, 8).map(alert => (
                    // alert represents one element of Alert[]. Use alert.id as the key,
                    // since multiple alerts can share a machine or even a reading.
                    <li key={alert.id} className="flex items-center gap-3 border-t border-neutral-800 py-2 text-sm">
                        {/* Interpolate conditional Tailwind classes into the badge. Critical
                            uses red and Warning uses amber. The /20 suffix sets background
                            opacity. */}
                        <span
                            className={`w-20 rounded-full px-2 py-0.5 text-center text-xs ${
                                alert.severity === 'Critical'
                                    ? 'bg-red-500/20 text-red-400'
                                    : 'bg-amber-500/20 text-amber-400'
                            }`}
                        >
                            {alert.severity}
                        </span>

                        {/* find returns the first Equipment whose id equals Alert.equipmentId.
                            If the list has no match, ?.name produces undefined and React leaves
                            that space empty. */}
                        <span>{machines.find(m => m.id === alert.equipmentId)?.name}</span>

                        {/* Format the measured value to two decimals. The following span uses
                            the browser's local time for Alert.createdAt and an automatic left
                            margin to push it right. */}
                        <span className="text-neutral-400">{alert.metric} {alert.value.toFixed(2)}</span>

                        <span className="ml-auto text-neutral-500">
                            {new Date(alert.createdAt).toLocaleTimeString()}
                        </span>
                    </li>
                ))}
            </ul>
        </div>
    )
}
