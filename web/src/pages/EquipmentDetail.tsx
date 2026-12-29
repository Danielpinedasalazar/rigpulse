import { useState } from 'react'                             // Remember values between renders.
import { useQuery } from '@tanstack/react-query'             // Track requests and cached server data.
import { NavLink, useParams } from 'react-router'            // Read the URL and navigate between pages.
import { getEquipment, getRunKpis, getRuns } from '../api'   // HTTP functions that call the C# API.
import { RunCharts } from '../components/RunCharts'          // Build the five historical charts.
import { RunReport } from '../components/RunReport'          // Generate advice for the selected run.

// This page has two levels of selection.
// The URL identifies a machine.
// A local dropdown selects a run of that machine.
// The table, report and charts follow the resolved run.
export function EquipmentDetail() {

    // ------------------------------------------------------------
    // STEP 1: Read Equipment.id from the browser address.
    // ------------------------------------------------------------

    // For /equipment/2, useParams returns id as "2".
    // Without a parameter, ?? supplies 1.
    // Number converts the result to match Equipment.id.
    // A nonnumeric parameter would yield NaN.
    const { id } = useParams()
    const equipmentId = Number(id ?? 1)

    // ------------------------------------------------------------
    // STEP 2: Remember the chosen Run.id separately from the machine number.
    // ------------------------------------------------------------

    // Store the user's chosen Run.id as a GUID string.
    // The initial empty string means the user has not explicitly selected a session.
    const [selectedRunId, setSelectedRunId] = useState('')

    // ------------------------------------------------------------
    // STEP 3: Load the available machines and sessions.
    // ------------------------------------------------------------

    // Reuse the shared inventory cache.
    // The second query has a different key for each numeric equipmentId, keeping one machine's
    // sessions separate from another's.
    const { data: machines } = useQuery({ queryKey: ['equipment'], queryFn: getEquipment })

    const { data: runs } = useQuery({
        queryKey: ['runs', equipmentId],  // Example: ['runs', 2] represents Rig Bravo's sessions.
        // This callback captures the equipment ID for this render.
        // The API filters Run.EquipmentId and returns the newest sessions first.
        queryFn: () => getRuns(equipmentId),
    })

    // ------------------------------------------------------------
    // STEP 4: Resolve the dropdown selection against this machine’s runs.
    // ------------------------------------------------------------

    // Look for a Run whose id matches the saved selection.
    // If that run is absent after changing machines, take the first current result.
    // Optional indexing yields undefined while loading or when no runs exist.
    const run = runs?.find(r => r.id === selectedRunId) ?? runs?.[0]

    // ------------------------------------------------------------
    // STEP 5: Request statistics only after a session exists.
    // ------------------------------------------------------------

    // A dependent query needs the previous result.
    // The hook runs on every render in the same order, but enabled delays automatic fetching
    // until a run exists.
    const { data: kpis } = useQuery({
        queryKey: ['kpis', run?.id],  // A separate summary for each Run.id.
        // run! is a compile-time assertion.
        // The enabled condition below provides the runtime guard.
        // The interval requests an updated whole-run summary every ten seconds while active.
        queryFn: () => getRunKpis(run!.id),
        enabled: run !== undefined,   // Wait for a Run object before requesting its KPIs.
        refetchInterval: 10_000,      // 10_000 ms = 10 seconds.
    })

    // ------------------------------------------------------------
    // STEP 6: Render the machine and session selectors.
    // ------------------------------------------------------------

    return (
        <div>
            <h2 className="mb-4 text-xl font-semibold">Equipment</h2>

            <div className="mb-4 flex gap-2">
                {/* Skip mapping until equipment arrives. Each link embeds the numeric equipment
                    ID into the URL. Strict equality selects the active background color. */}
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

            {/* This controlled dropdown displays the resolved run ID. onChange reads the
                option's string value and schedules another render with the new selection. */}
            <select
                className="mb-4 rounded-lg border border-neutral-800 bg-neutral-900 p-2"
                value={run?.id ?? ''}         // Display the resolved GUID, or an empty selection.
                onChange={event => setSelectedRunId(event.target.value)}
            >
                {/* r represents one Run object returned by GET /api/runs.
                    Example: the user reads a local date while the option stores r.id. */}
                {runs?.map(r => (
                    <option key={r.id} value={r.id}>
                        Run started {new Date(r.startedAt).toLocaleString()}
                    </option>
                ))}
            </select>

            {/* A completed query can return []. While runs is undefined the comparison is
                false, avoiding an early empty-state message. */}
            {runs?.length === 0 && <p className="text-neutral-500">This machine has no runs yet</p>}

            {/* ------------------------------------------------------------
                STEP 7: Display one summary row per sensor.
                ------------------------------------------------------------ */}

            {/* Once the summary exists, the fragment groups the sample count and table. One
                table row represents a metric across the whole run. */}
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
                            {/* The loop variable represents one MetricKpi. Metric names are
                                unique within the summary. Display two decimals for measurements
                                and round elapsed seconds to whole seconds. AlarmCount counts
                                high samples. */}
                            {kpis.metrics.map(m => (
                                <tr key={m.metric} className="border-t border-neutral-800">
                                    <td className="py-2">{m.metric}</td>
                                    <td>{m.average.toFixed(2)}</td>
                                    <td>{m.max.toFixed(2)}</td>
                                    <td>{m.secondsAboveAlarm.toFixed(0)}</td>
                                    <td>{m.alarmCount}</td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </>
            )}

            {/* ------------------------------------------------------------
                STEP 8: Pass the resolved IDs to the report and charts.
                ------------------------------------------------------------ */}

            {/* Changing key makes React mount a fresh RunReport, clearing the old mutation
                result. runId is supplied separately because React reserves key for component
                identity. */}
            {run && <RunReport key={run.id} runId={run.id} />}
            {/* The history endpoint takes the run GUID. The alert endpoint filters by machine
                number. RunCharts needs both IDs to overlay relevant alerts on those readings. */}
            {run && <RunCharts runId={run.id} equipmentId={equipmentId} />}
        </div>
    )
}
