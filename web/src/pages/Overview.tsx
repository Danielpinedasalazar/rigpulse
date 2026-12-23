import { useEffect, useState } from 'react'
// useOutletContext = receive what Layout put in <Outlet context={...} />.
import { useOutletContext } from 'react-router'
import type { Telemetry } from '../components/Layout'
import { MachineCard } from '../components/MachineCard'
import type { Equipment } from '../types'

export function Overview() {
    // The live readings, coming from Layout.
    const { readings } = useOutletContext<Telemetry>()

    // The list of machines. Empty until the API answers.
    const [machines, setMachines] = useState<Equipment[]>([])

    // Once, when this page appears: GET the machines.
    useEffect(() => {
        fetch('/api/equipment')
            .then(response => response.json())          // text -> objects
            .then((data: Equipment[]) => setMachines(data))
            .catch(error => console.error(error))
    }, [])

    return (
        <div className="grid gap-4 md:grid-cols-3">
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
    )
}