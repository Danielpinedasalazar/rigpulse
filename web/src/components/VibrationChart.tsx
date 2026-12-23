// Each part of the chart is a component: the lines, the two axes, the legend.
import { Legend, Line, LineChart, ResponsiveContainer, XAxis, YAxis } from 'recharts'
import type { Equipment, LiveReading } from '../types'

// One color per machine. Not amber or red: those mean Warning and Critical.
const COLORS = ['#60a5fa', '#a78bfa', '#34d399']

// The props this component receives from Overview.
type Props = {
    machines: Equipment[]                       // for the names of the lines
    readings: Record<number, LiveReading[]>     // equipmentId -> its readings
}

// Turns milliseconds into a readable time, like "3:45:10 PM".
function formatTime(time: number) {
    return new Date(time).toLocaleTimeString()
}

export function VibrationChart({ machines, readings }: Props) {
    return (
        <div className="mt-4 rounded-xl border border-neutral-800 bg-neutral-900 p-4">
            <p className="mb-2 text-sm text-neutral-400">Vibration, last few minutes</p>

            {/* ResponsiveContainer = the chart takes the width of its box. */}
            <ResponsiveContainer width="100%" height={260}>
                <LineChart>
                    {/* The horizontal axis: time. */}
                    <XAxis
                        dataKey="time"                    // which property of each point to use
                        type="number"                     // treat it as a number, not as a label
                        domain={['dataMin', 'dataMax']}   // from the oldest point to the newest
                        tickFormatter={formatTime}        // how to write each mark on the axis
                    />

                    {/* The vertical axis: vibration. */}
                    <YAxis dataKey="vibration" />

                    {/* The box that says which color is which machine. */}
                    <Legend />

                    {/* One Line per machine. index = 0, 1, 2: used to pick the color. */}
                    {machines.map((machine, index) => (
                        <Line
                            key={machine.id}
                            name={machine.name}
                            // This line's points: each reading becomes { time, vibration }.
                            // ({ ... }) = the lambda returns a new object.
                            // ?? [] = empty line while there are no readings.
                            data={(readings[machine.id] ?? []).map(reading => ({
                                time: new Date(reading.timestamp).getTime(),
                                vibration: reading.vibration,
                            }))}
                            dataKey="vibration"           // the value this line draws
                            stroke={COLORS[index]}        // line color
                            dot={false}                   // no circle on every point
                            isAnimationActive={false}     // live data: don't re-animate each time
                        />
                    ))}
                </LineChart>
            </ResponsiveContainer>
        </div>
    )
}