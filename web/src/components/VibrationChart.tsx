import { Legend, Line, LineChart, ResponsiveContainer, XAxis, YAxis } from 'recharts'  // Chart primitives and axes.
import type { Equipment, LiveReading } from '../types'  // TypeScript shapes for API data.

// ------------------------------------------------------------
// STEP 1: Define the colors and expected inputs.
// ------------------------------------------------------------

// One color per current machine position.
// The array index comes from map and is independent of the database ID.
const COLORS = ['#60a5fa', '#a78bfa', '#34d399']

// The machine list supplies labels.
// The readings object has a separate array per equipment ID, so each line can have a
// different set of timestamps.
type Props = {
    machines: Equipment[]                     // Equipment.id and Equipment.name from HTTP.
    readings: Record<number, LiveReading[]>   // The rolling SignalR buffers from Layout.
}

// ------------------------------------------------------------
// STEP 2: Convert numeric tick values into local clock labels.
// ------------------------------------------------------------

// Recharts passes a numeric tick position in epoch milliseconds.
// Turn that instant into a local clock label only for display.
function formatTime(time: number) {
    return new Date(time).toLocaleTimeString()
}

// ------------------------------------------------------------
// STEP 3: Render a separate series for each machine.
// ------------------------------------------------------------

// Overview supplies the hook's rolling history.
// Its limit is 300 points per machine, so the visible duration depends on sampling
// frequency.
export function VibrationChart({ machines, readings }: Props) {
    return (
        <div className="mt-4 rounded-xl border border-neutral-800 bg-neutral-900 p-4">
            <p className="mb-2 text-sm text-neutral-400">Vibration, last few minutes</p>

            {/* Fill the parent width and reserve 260 pixels in height. Recharts lays out the
                chart and its axes inside that area. */}
            <ResponsiveContainer width="100%" height={260}>
                <LineChart>
                    {/* Plot time numerically so a 5-second gap takes five times the space of a
                        1-second gap. dataMin and dataMax use the observed endpoints. Pass
                        formatTime as a callback for tick text. */}
                    <XAxis
                        dataKey="time"                // Each data point contains a time field.
                        type="number"
                        domain={['dataMin', 'dataMax']}
                        tickFormatter={formatTime}    // Pass a function, so each tick gets its own label.
                    />

                    {/* Read vibration for vertical positions. The legend uses each line's name
                        and color to identify its machine. */}
                    <YAxis dataKey="vibration" />

                    <Legend />

                    {/* map supplies the machine and its zero-based position. The stable key
                        identifies the series to React, while the index chooses a color. */}
                    {machines.map((machine, index) => (
                        <Line
                            key={machine.id}      // Stable Equipment.id from the API.
                            name={machine.name}   // Legend label for this series.
                            // Missing buckets fall back to [].
                            // The parenthesized object after => is the return value for each sample.
                            // Keep milliseconds for positioning and only the vibration measurement for this chart.
                            data={(readings[machine.id] ?? []).map(reading => ({
                                time: new Date(reading.timestamp).getTime(),
                                vibration: reading.vibration,
                            }))}
                            // Read the value from each point's vibration field.
                            // Hiding per-sample circles and disabling animation keep frequent updates from repeatedly
                            // redrawing animated markers.
                            dataKey="vibration"
                            stroke={COLORS[index]}      // index comes from the outer map.
                            dot={false}                 // Hide individual point circles.
                            isAnimationActive={false}   // Avoid restarting an animation on each batch.
                        />
                    ))}
                </LineChart>
            </ResponsiveContainer>
        </div>
    )
}
