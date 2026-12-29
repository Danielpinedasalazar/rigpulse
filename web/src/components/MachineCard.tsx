// MachineCard displays one equipment record and its most recently received sample.
// It performs no requests and has no local state.
import type { LiveReading } from '../types'           // TypeScript shapes for API data.

// ------------------------------------------------------------
// STEP 1: Describe the props supplied by Overview.
// ------------------------------------------------------------

type MachineCardProps = {
    name: string,   // Equipment.name, for example "Rig Alpha".
    type: string,   // Equipment.type, for example "Top drive".
    // An optional property can be undefined.
    // Equipment names can arrive over HTTP before SignalR has delivered the first batch.
    latest?: LiveReading   // Optional last sample from the SignalR buffer.
}

// ------------------------------------------------------------
// STEP 2: Show the current sample or the waiting message.
// ------------------------------------------------------------

// Destructuring pulls the three properties from the single props argument.
// Overview uses machine.id as a React key separately, so this component never needs to look
// up an ID.
export function MachineCard({ name, type, latest }: MachineCardProps){
    return (
        <section className="rounded-xl border border-neutral-800 bg-neutral-900 p-5">
            <h2 className="text-lg font-semibold">{name}</h2>
            <p className="text-sm text-neutral-400">{type}</p>

            {/* The ternary expression selects one of two JSX branches. Inside the first branch
                TypeScript knows latest exists. The fallback keeps the machine visible while
                waiting. */}
            {latest ? (
                <dl className="mt-4 grid grid-cols-2 gap-2">
                    {/* A description list pairs each term (dt) with a value (dd). The
                        two-column grid aligns them. toFixed(1) returns display text such as
                        "120.0" without changing the original number. */}
                    <dt>RPM</dt>
                    <dd>{latest.rpm.toFixed(1)}</dd>
                    <dt>Torque</dt>
                    <dd>{latest.torque.toFixed(1)}</dd>
                    <dt>Weight on bit</dt>
                    <dd>{latest.weightOnBit.toFixed(1)}</dd>
                    {/* latest.vibration comes from LiveReading. toFixed(1) produces display text.
                        For example, 1.26 appears as 1.3. The chart can still use the original 1.26. */}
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
