import { useQuery } from '@tanstack/react-query'     // Track requests and cached server data.
import { getAlerts, getRunReadings } from '../api'   // HTTP functions that call the C# API.
import { MetricChart } from './MetricChart'          // Plot a single sensor and its alerts.

// ------------------------------------------------------------
// STEP 1: Match TypeScript property names to the API sensor names.
// ------------------------------------------------------------

// Each entry links a camel-case Reading property to a C# metric name and its alarm line.
// These numbers duplicate Core/Limits.cs. as const preserves literal key types so the
// compiler can check reading[metricKey].
const METRICS = [
    { key: 'rpm', metric: 'Rpm', alarmMax: 180 },
    { key: 'torque', metric: 'Torque', alarmMax: 35 },
    { key: 'weightOnBit', metric: 'WeightOnBit', alarmMax: 160 },
    { key: 'vibration', metric: 'Vibration', alarmMax: 3 },
    { key: 'temperature', metric: 'Temperature', alarmMax: 100 },
] as const

// The parent supplies the selected Run.id as a string and Equipment.id as a number.
// Two HTTP queries feed five charts.
// Neither uses the Overview's SignalR buffer.
export function RunCharts({ runId, equipmentId }: { runId: string; equipmentId: number }) {

    // ------------------------------------------------------------
    // STEP 2: Request the selected run’s most recent measurements.
    // ------------------------------------------------------------

    // Rename data to readings and default to an empty array while loading.
    // A different runId selects a different cache entry.
    // Poll the latest 600 samples every five seconds while active.
    const { data: readings = [] } = useQuery({
        queryKey: ['readings', runId],  // Run.id identifies the session whose readings we need.
        queryFn: () => getRunReadings(runId),
        refetchInterval: 5000,        // Refresh samples every five seconds.
    })

    // ------------------------------------------------------------
    // STEP 3: Get alerts for the whole machine.
    // ------------------------------------------------------------

    // Request all severities and dates for this machine.
    // String converts the ID to the same form used by the Alerts dropdown so equivalent filters
    // can share a query key.
    const { data: alerts = [] } = useQuery({
        queryKey: ['alerts', '', String(equipmentId), ''],
        queryFn: () => getAlerts('', String(equipmentId), ''),
        refetchInterval: 5000,        // Refresh alerts on the same interval.
    })

    // ------------------------------------------------------------
    // STEP 4: Create one chart per sensor configuration.
    // ------------------------------------------------------------

    return (
        <div className="mt-4 grid gap-4 md:grid-cols-2">
            {/* The outer map visits five configurations. Each one produces a MetricChart with
                its own threshold and series. The grid switches to two columns at the md
                breakpoint. */}
            {METRICS.map(m => (
                <MetricChart
                    key={m.key}             // m is the current configuration object.
                    title={m.metric}        // Example: "Vibration".
                    alarmMax={m.alarmMax}   // Example: 3 for vibration.
                    // The inner map turns each Reading into one point.
                    // When the config key is "weightOnBit", bracket access reads reading.weightOnBit. getTime
                    // produces the numeric x coordinate.
                    points={readings.map(reading => ({
                        time: new Date(reading.timestamp).getTime(),   // Numeric x coordinate.
                        value: reading[m.key],                         // Numeric y coordinate.
                    }))}
                    // An equipment query can include several runs.
                    // Keep an alert only when both its run GUID and case-sensitive metric name match this chart.
                    alerts={alerts.filter(a => a.runId === runId && a.metric === m.metric)}
                />
            ))}
        </div>
    )
}
