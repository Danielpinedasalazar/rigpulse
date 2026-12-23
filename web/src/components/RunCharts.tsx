import { useQuery } from '@tanstack/react-query'
import { getAlerts, getRunReadings } from '../api'
import { MetricChart } from './MetricChart'

// The 5 charts, as data. key = the property of Reading, metric = the name in Alert and Limits.cs.
// "as const" = these texts never change, so TypeScript knows "rpm" is a real property of Reading.
const METRICS = [
    { key: 'rpm', metric: 'Rpm', alarmMax: 180 },
    { key: 'torque', metric: 'Torque', alarmMax: 35 },
    { key: 'weightOnBit', metric: 'WeightOnBit', alarmMax: 160 },
    { key: 'vibration', metric: 'Vibration', alarmMax: 3 },
    { key: 'temperature', metric: 'Temperature', alarmMax: 100 },
] as const

export function RunCharts({ runId, equipmentId }: { runId: string; equipmentId: number }) {
    // = [] : an empty list while loading, so the code below never sees undefined.
    const { data: readings = [] } = useQuery({
        queryKey: ['readings', runId],
        queryFn: () => getRunReadings(runId),
        refetchInterval: 5000,
    })

    // All alerts of this machine. String() because getAlerts takes the id as text.
    const { data: alerts = [] } = useQuery({
        queryKey: ['alerts', '', String(equipmentId), ''],
        queryFn: () => getAlerts('', String(equipmentId), ''),
        refetchInterval: 5000,
    })

    return (
        <div className="mt-4 grid gap-4 md:grid-cols-2">
            {METRICS.map(m => (
                <MetricChart
                    key={m.key}
                    title={m.metric}
                    alarmMax={m.alarmMax}
                    // reading[m.key] = the property whose name is in m.key (reading.rpm, ...).
                    points={readings.map(reading => ({
                        time: new Date(reading.timestamp).getTime(),
                        value: reading[m.key],
                    }))}
                    // This run's alerts of this metric, not the whole machine's history.
                    alerts={alerts.filter(a => a.runId === runId && a.metric === m.metric)}
                />
            ))}
        </div>
    )
}