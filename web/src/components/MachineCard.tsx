import type { LiveReading } from '../types'

type MachineCardProps = {
    name: string,
    type: string,
    latest?: LiveReading    // ? = optional: there may not be readings yet
}

// { name, type, latest } take those values out of the props object
export function MachineCard({ name, type, latest }: MachineCardProps){
    return (
        <section className="rounded-xl border border-neutral-800 bg-neutral-900 p-5">
            {/* { } inside JSX = "put the value of this variable here" */}
            <h2 className="text-lg font-semibold">{name}</h2>
            <p className="text-sm text-neutral-400">{type}</p>

            {/* condition ? A : B. With a reading show numbers, without one show message*/}
            {latest ? (
                <dl className="mt-4 grid grid-cols-2 gap-2">
                    {/* toFixed(1) = show the number with 1 decimal, as text*/}
                    <dt>RPM</dt>
                    <dd>{latest.rpm.toFixed(1)}</dd>
                    <dt>Torque</dt>
                    <dd>{latest.torque.toFixed(1)}</dd>
                    <dt>Weight on bit</dt>
                    <dd>{latest.weightOnBit.toFixed(1)}</dd>
                    <dt>Vibration</dt>
                    <dd>{latest.vibration.toFixed(1)}</dd>
                    <dt>Temperature</dt>
                    <dd>{latest.temperature.toFixed(1)}</dd>
                </dl>
            ) : (
                <p className="mt-4 text-neutral-500">Waiting for data...</p>
            )}
        </section>
    )
}