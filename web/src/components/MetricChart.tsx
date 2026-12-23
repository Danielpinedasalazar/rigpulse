// ReferenceLine = a fixed line across the chart. ReferenceDot = one circle at a given spot.
import { Line, LineChart, ReferenceDot, ReferenceLine, ResponsiveContainer, XAxis, YAxis } from 'recharts'
import type { Alert } from '../types'

type Props = {
    title: string
    points: { time: number; value: number }[]   // the line: one object per reading
    alarmMax: number                            // where the alarm line goes
    alerts: Alert[]                             // only the alerts of this metric
}

export function MetricChart({ title, points, alarmMax, alerts }: Props) {
    return (
        <div className="rounded-xl border border-neutral-800 bg-neutral-900 p-4">
            <p className="mb-2 text-sm text-neutral-400">{title}</p>

            <ResponsiveContainer width="100%" height={200}>
                <LineChart data={points}>
                    <XAxis
                        dataKey="time"
                        type="number"
                        domain={['dataMin', 'dataMax']}
                        // A lambda that turns milliseconds into a time text.
                        tickFormatter={(time: number) => new Date(time).toLocaleTimeString()}
                    />
                    <YAxis />

                    {/* The alarm limit. extendDomain = grow the axis so the line is visible. */}
                    <ReferenceLine y={alarmMax} stroke="#ef4444" strokeDasharray="4 4" ifOverflow="extendDomain" />

                    <Line dataKey="value" stroke="#60a5fa" dot={false} isAnimationActive={false} />

                    {/* One dot for each alert that is inside the readings on screen. */}
                    {alerts.map(alert => {
                        // An alert stores exactly the value of its reading, so we find it by value.
                        const point = points.find(p => p.value === alert.value)

                        // Older than the 600 readings: draw nothing.
                        if (!point) return null

                        return (
                            <ReferenceDot
                                key={alert.id}
                                x={point.time}
                                y={point.value}
                                r={4}       // radius in pixels
                                fill={alert.severity === 'Critical' ? '#ef4444' : '#f59e0b'}
                                stroke="none"
                            />
                        )
                    })}
                </LineChart>
            </ResponsiveContainer>
        </div>
    )
}