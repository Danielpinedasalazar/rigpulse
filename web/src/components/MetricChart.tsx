import { Line, LineChart, ReferenceDot, ReferenceLine, ResponsiveContainer, XAxis, YAxis } from 'recharts'  // Chart primitives and axes.
import type { Alert } from '../types'                 // TypeScript shapes for API data.

// ------------------------------------------------------------
// STEP 1: Describe the data required to draw one sensor.
// ------------------------------------------------------------

// RunCharts prepares one sensor's points and alerts.
// A point has a numeric timestamp and a measurement.
// It carries no Reading.id, which limits how precisely alerts can be placed.
type Props = {
    title: string                               // Name displayed above the chart.
    points: { time: number; value: number }[]   // Horizontal and vertical coordinates.
    alarmMax: number                            // Threshold from the METRICS array.
    alerts: Alert[]                             // Alerts for this session and metric.
}

// This reusable component receives a title and data through props.
// Recharts draws the line, threshold and markers in the same coordinate system.
export function MetricChart({ title, points, alarmMax, alerts }: Props) {

    // ------------------------------------------------------------
    // STEP 2: Plot the series and the threshold.
    // ------------------------------------------------------------

    return (
        <div className="rounded-xl border border-neutral-800 bg-neutral-900 p-4">
            <p className="mb-2 text-sm text-neutral-400">{title}</p>

            {/* The chart follows the parent's width and has a fixed height. LineChart supplies
                the points array to the axes and line. */}
            <ResponsiveContainer width="100%" height={200}>
                <LineChart data={points}>
                    {/* Use time as a numeric position between the earliest and latest samples.
                        The formatter converts only the displayed labels into local clock times. */}
                    <XAxis
                        dataKey="time"                    // Read point.time for horizontal position.
                        type="number"                     // Keep unequal time gaps proportional.
                        domain={['dataMin', 'dataMax']}   // Use the first and last times as bounds.
                        tickFormatter={(time: number) => new Date(time).toLocaleTimeString()}
                    />
                    <YAxis />

                    {/* Draw the alarm level with alternating four-unit strokes and gaps.
                        extendDomain lets the y-axis grow to include it even if all samples are
                        lower. */}
                    <ReferenceLine y={alarmMax} stroke="#ef4444" strokeDasharray="4 4" ifOverflow="extendDomain" />

                    {/* The blue line uses point.value. Disable the default dot per sample so
                        the colored alert markers stand out. */}
                    <Line dataKey="value" stroke="#60a5fa" dot={false} isAnimationActive={false} />

                    {/* ------------------------------------------------------------
                        STEP 3: Locate each alert in the plotted data.
                        ------------------------------------------------------------ */}

                    {/* Return a ReferenceDot for each matched alert. The block body after =>
                        needs an explicit return because it also contains lookup and branching
                        logic. */}
                    {alerts.map(alert => {
                        // p represents one plotted point with time and value. alert is a stored detection.
                        // find returns the first point whose numeric value equals alert.value.
                        // Example: readings 501 and 503 both have vibration 3.9. Even an alert for 503
                        // will match 501 first because these points have no reading ID.
                        const point = points.find(p => p.value === alert.value)

                        // No matching value means no element for this alert.
                        // Returning null skips just this marker.
                        if (!point) return null

                        return (
                            // Alert.id is the React key.
                            // The point supplies x and y coordinates.
                            // A radius of 4 sets the marker size and the conditional fill encodes severity.
                            <ReferenceDot
                                key={alert.id}    // Identity of this marker across renders.
                                x={point.time}    // Time of the first matching value.
                                y={point.value}   // Sensor measurement.
                                r={4}             // Circle radius in pixels.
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
