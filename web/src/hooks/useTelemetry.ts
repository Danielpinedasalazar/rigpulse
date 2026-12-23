import { useEffect, useState } from 'react'
import { HubConnectionBuilder } from '@microsoft/signalr'
// toast = a function that shows a pop-up.
import { toast } from 'sonner'

// import type: imports TypeScript types, not executable code.
import type { Alert, LiveReading } from '../types'

// Maximum number of readings stored in memory per machine.
const MAX_POINTS = 300

// Custom React hook that receives and manages live telemetry data.
export function useTelemetry() {

    // useState: stores data and triggers a re-render when it changes.
    // readings = current data, setReadings = function to update it.
    // Record<number, LiveReading[]> = dictionary: equipmentId -> readings.
    const [readings, setReadings] = useState<Record<number, LiveReading[]>>({})

    // Stores the received alerts. Initially an empty array.
    const [alerts, setAlerts] = useState<Alert[]>([])

    // Indicates whether SignalR is connected to the server.
    const [connected, setConnected] = useState(false)

    // useEffect: runs after the component is rendered.
    // The empty dependency array [] means it runs on mount.
    useEffect(() => {

        // Creates a SignalR connection to receive real-time data.
        const connection = new HubConnectionBuilder()
            .withUrl('/hubs/telemetry')  // Backend SignalR endpoint.
            .withAutomaticReconnect()   // Tries to reconnect if disconnected.
            .build()                    // Creates the connection without starting it.

        // Listens for the 'readings' event sent by the C# backend.
        // batch = array of LiveReading objects received from the server.
        connection.on('readings', (batch: LiveReading[]) => {

            // previous = latest readings state before this update.
            setReadings(previous => {

                // Spread operator (...): creates a shallow copy of the dictionary.
                // React state should not be modified directly.
                const next = { ...previous }

                // r represents one LiveReading object from the received batch.
                for (const r of batch) {

                    // r.equipmentId identifies the machine that generated the reading.
                    // next[r.equipmentId] accesses that machine's previous readings.
                    // ?? [] uses an empty array if the machine has no readings yet.
                    // ... copies the old readings, then r adds the new reading.
                    // slice(-MAX_POINTS) keeps only the last 300 readings.
                    next[r.equipmentId] = [
                        ...(next[r.equipmentId] ?? []),
                        r
                    ].slice(-MAX_POINTS)
                }

                // Returns the updated dictionary as the new React state.
                return next
            })
        })

        // Listens for the 'alerts' event sent by the C# backend.
        // fresh = new alerts received from the server.
        connection.on('alerts', (fresh: Alert[]) => {

            // One pop-up for each new Critical alert.
            // for...of = C#'s foreach.
            for (const alert of fresh) {
                if (alert.severity === 'Critical') {
                    // toast.error = the red style.
                    toast.error(`Critical ${alert.metric} on machine ${alert.equipmentId}`, {
                        // id = the same alert is never shown twice.
                        id: alert.id,
                    })
                }
            }

            // previous = alerts already stored in React state.
            // [...fresh] copies the new alerts without modifying the original.
            // reverse() reverses their order (newest first if sent oldest first).
            // concat(previous) adds the previously stored alerts.
            // slice(0, 50) keeps only the first 50 alerts.
            setAlerts(previous =>
                [...fresh].reverse().concat(previous).slice(0, 50)
            )
        })

        // Marks the connection as disconnected while trying to reconnect.
        connection.onreconnecting(() => setConnected(false))

        // Marks the connection as connected after a successful reconnection.
        connection.onreconnected(() => setConnected(true))

        // Marks the connection as disconnected when it closes.
        connection.onclose(() => setConnected(false))

        // start() opens the connection. It takes time, so it returns a Promise
        // (like a Task in C#): "I'll tell you when I'm done".
        connection
            .start()
            // then: runs if it connected.
            .then(() => setConnected(true))
            // catch: runs if it failed. Prints the error in the browser console.
            .catch(error => console.error(error))

        // Cleanup: React runs this when the component unmounts.
        // Stops the connection to avoid unnecessary background activity.
        return () => {
            connection.stop()
        }

    }, [])

    // Returns the current state so components can display the live data.
    return { readings, alerts, connected }
}