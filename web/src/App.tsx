import { useEffect, useState } from 'react'
import { MachineCard } from './components/MachineCard'
import { useTelemetry } from './hooks/useTelemetry'
import type { Equipment } from './types'


function App() {
  // Live data from our hook. It re-renders App every time something arrives
  const { readings, connected } = useTelemetry()

  // The list of machines. Empty until the API answers
  const [machines , setMachines] = useState<Equipment[]>([])

  // RUns once when the screen appears: asks the API for the 3 machines
  useEffect(() => {
    // fetch = make an HTTP GET. Vite forwards /api to port 8080
    fetch('/api/equipment')
      // turn the response text (JSON) into objects
      .then(response => response.json())
      // data = the array of machines. Saving it redraws the screen
      .then((data: Equipment[]) => setMachines(data))
      .catch(error => console.error(error))
  }, [])

  return (
    <main className="min-h-screen bg-neutral-950 p-8 text-neutral-100">
            <h1 className="text-2xl font-bold">RigPulse</h1>
            {/* shows one text or the other depending on the connection */}
            <p className="text-neutral-400">{connected ? 'Live' : 'Disconnected'}</p>

            <div className="mt-6 grid gap-4 md:grid-cols-3">
                {/* map = like Select in C#: one MachineCard for each machine */}
                {machines.map(machine => (
                    <MachineCard
                        // key: a unique id so React knows which card is which
                        key={machine.id}
                        name={machine.name}
                        type={machine.type}
                        // this machine's list, then at(-1) = its last item (the newest).
                        // ?. = if the list doesn't exist yet, give undefined instead of crashing
                        latest={readings[machine.id]?.at(-1)}
                    />
                ))}
            </div>
        </main>
  )
}

export default App