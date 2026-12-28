import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
// useParams = reads the changing parts of the address, like the 2 in /equipment/2.
import { NavLink, useParams } from 'react-router'
import { getEquipment, getRunKpis, getRuns } from '../api'
import { RunCharts } from '../components/RunCharts'
import { RunReport } from '../components/RunReport'

export function EquipmentDetail() {
    // id comes from the route "/equipment/:id". It's text, or undefined on "/equipment".
    const { id } = useParams()
    // ?? 1 = no id in the address: show machine 1. Number() turns "2" into 2.
    const equipmentId = Number(id ?? 1)

    // The run picked in the dropdown. '' = nothing picked yet.
    const [selectedRunId, setSelectedRunId] = useState('')

    const { data: machines } = useQuery({ queryKey: ['equipment'], queryFn: getEquipment })

    // The runs of this machine. equipmentId in the key = a new fetch when you change machine.
    const { data: runs } = useQuery({
        queryKey: ['runs', equipmentId],
        queryFn: () => getRuns(equipmentId),
    })

    // The picked run. If there is none (or it belongs to another machine),
    // ?? takes the first one, which is the newest.
    const run = runs?.find(r => r.id === selectedRunId) ?? runs?.[0]

    const { data: kpis } = useQuery({
        queryKey: ['kpis', run?.id],
        // run! = "it's not undefined here": enabled below guarantees it.
        queryFn: () => getRunKpis(run!.id),
        // enabled = don't fetch until we know which run.
        enabled: run !== undefined,
        refetchInterval: 10_000,
    })

    return (
        <div>
            <h2 className="mb-4 text-xl font-semibold">Equipment</h2>

            {/* One tab per machine. Each is a link that changes the id in the address. */}
            <div className="mb-4 flex gap-2">
                {machines?.map(machine => (
                    <NavLink
                        key={machine.id}
                        to={`/equipment/${machine.id}`}
                        className={`rounded-lg px-3 py-2 ${
                            machine.id === equipmentId ? 'bg-neutral-800' : 'text-neutral-400'
                        }`}
                    >
                        {machine.name}
                    </NavLink>
                ))}
            </div>

            {/* The run selector. value = the id of the run being shown. */}
            <select
                className="mb-4 rounded-lg border border-neutral-800 bg-neutral-900 p-2"
                value={run?.id ?? ''}
                onChange={event => setSelectedRunId(event.target.value)}
            >
                {runs?.map(r => (
                    <option key={r.id} value={r.id}>
                        Run started {new Date(r.startedAt).toLocaleString()}
                    </option>
                ))}
            </select>

            {runs?.length === 0 && <p className="text-neutral-500">This machine has no runs yet</p>}

            {/* The table appears when the KPIs have arrived. */}
            {kpis && (
                <>
                    <p className="mb-2 text-sm text-neutral-400">{kpis.readingCount} readings</p>

                    <table className="w-full text-left text-sm">
                        <thead className="text-neutral-400">
                            <tr>
                                <th className="py-2">Metric</th>
                                <th>Average</th>
                                <th>Max</th>
                                <th>Seconds above alarm</th>
                                <th>Readings above alarm</th>
                            </tr>
                        </thead>
                        <tbody>
                            {/* m.metric is unique in this list, so it works as the key. */}
                            {kpis.metrics.map(m => (
                                <tr key={m.metric} className="border-t border-neutral-800">
                                    <td className="py-2">{m.metric}</td>
                                    <td>{m.average.toFixed(2)}</td>
                                    <td>{m.max.toFixed(2)}</td>
                                    {/* toFixed(0) = no decimals. */}
                                    <td>{m.secondsAboveAlarm.toFixed(0)}</td>
                                    <td>{m.alarmCount}</td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </>
            )}
            {/* key: when you pick another run, React makes a new RunReport,
            so the old run's report doesn't stay on screen. */}
            {run && <RunReport key={run.id} runId={run.id} />}
            {/* Only when there is a run to draw. */}
            {run && <RunCharts runId={run.id} equipmentId={equipmentId} />}
        </div>
    )
}