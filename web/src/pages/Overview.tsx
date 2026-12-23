import { useEffect, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useOutletContext } from 'react-router'
import { getAlerts, getEquipment } from '../api'
import { KpiTile } from '../components/KpiTile'
import type { Telemetry } from '../components/Layout'
import { MachineCard } from '../components/MachineCard'
import { VibrationChart } from '../components/VibrationChart'
import { AlertFeed } from '../components/AlertFeed'
import { Skeleton } from '../components/Skeleton'

// A machine is "online" if its newest reading is younger than this (in milliseconds).
const ONLINE_LIMIT = 15_000

export function Overview() {
    // The live readings, coming from Layout.
    const { readings } = useOutletContext<Telemetry>()

    // The machines. useQuery replaces the useState + useEffect + fetch you had.
    // Same queryKey as in Alerts, so both pages share one remembered answer.
    // data: machines = [] : call "data" machines, and use an empty list until it arrives.
    const { data: machines = [], isPending } = useQuery({
        queryKey: ['equipment'],
        queryFn: getEquipment,
    })

    // Every alert of the last 24 hours: no severity, no machine, hours = '24'.
    const { data: dayAlerts } = useQuery({
        queryKey: ['alerts', '', '', '24'],
        queryFn: () => getAlerts('', '', '24'),
        refetchInterval: 5000,
    })

    // The current time, kept in state. If a machine stops sending, no new reading
    // redraws the page, so this clock does it and the machine turns "offline".
    // () => Date.now() = only calculate the first value once.
    const [now, setNow] = useState(() => Date.now())

    useEffect(() => {
        // setInterval = run this function again and again, here every 1000 ms.
        const timer = setInterval(() => setNow(Date.now()), 1000)

        // Cleanup: stop the clock when you leave the page.
        return () => clearInterval(timer)
    }, [])

    // The newest reading of each online machine. Everything below is calculated
    // from this list, in the browser's memory.
    const online = machines
        // map: machine -> its newest reading (undefined if it has none).
        .map(machine => readings[machine.id]?.at(-1))
        // filter (C#: Where): keep the ones that exist AND are recent.
        .filter(reading =>
            reading !== undefined &&
            // text date -> milliseconds, then "how long ago was it?".
            now - new Date(reading.timestamp).getTime() < ONLINE_LIMIT
        )

    // Math.max wants separate numbers, so "..." spreads the array into them.
    // With no machines online there is nothing to compare, so show "-".
    const highestVibration = online.length > 0
        ? Math.max(...online.map(reading => reading!.vibration)).toFixed(2)
        : '-'

    // reduce (C#: Sum/Aggregate): starts at 0 and adds each temperature to "sum".
    // The ! after reading tells TypeScript "it is not undefined, I filtered it".
    const averageTemperature = online.length > 0
        ? (online.reduce((sum, reading) => sum + reading!.temperature, 0) / online.length).toFixed(1)
        : '-'

    return (
        // <> </> = a wrapper that draws nothing. A component must return one element.
        <>
            <div className="mb-4 grid gap-4 md:grid-cols-4">
                <KpiTile title="Machines online" value={`${online.length} / ${machines.length}`} />
                {/* ?? '-' : show "-" while the alerts are still loading. */}
                <KpiTile title="Alerts (24 h)" value={dayAlerts?.length ?? '-'} />
                <KpiTile title="Highest vibration now" value={highestVibration} />
                <KpiTile title="Average temperature" value={averageTemperature} />
            </div>

            <div className="grid gap-4 md:grid-cols-3">
                {/* 3 grey cards while loading. Then the real ones take their place. */}
                {isPending && [1, 2, 3].map(n => <Skeleton key={n} className="h-48" />)}
                
                {/* One card per machine, with its newest reading. */}
                {machines.map(machine => (
                    <MachineCard
                        key={machine.id}
                        name={machine.name}
                        type={machine.type}
                        latest={readings[machine.id]?.at(-1)}
                    />
                ))}
            </div>

            <VibrationChart machines={machines} readings={readings} />
             {/* The same 24 h list used by the KPI tile. ?? [] = empty while loading. */}
            <AlertFeed alerts={dayAlerts ?? []} machines={machines} />
        </>
    )
}