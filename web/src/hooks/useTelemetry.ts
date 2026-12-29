// This custom hook connects React state to an external SignalR connection.
// The browser receives events independently of the HTTP requests in api.ts.
import { useEffect, useState } from 'react'                 // React hooks for component state and effects.
import { HubConnectionBuilder } from '@microsoft/signalr'   // Build the live telemetry connection.
import { toast } from 'sonner'                              // Display notifications across the dashboard.

import type { Alert, LiveReading } from '../types'    // TypeScript shapes for API data.

// Keep at most 300 arrivals per machine.
// At one sample per second this is about five minutes, though arrival gaps and changes in
// sample rate affect the duration.
const MAX_POINTS = 300

// Layout calls this hook on each render.
// React retains the three state values for that mounted layout.
// A full browser reload starts again with empty collections.
export function useTelemetry() {

    // ------------------------------------------------------------
    // STEP 1: Remember the latest data for this mounted Layout.
    // ------------------------------------------------------------

    // useState returns a pair. readings is the snapshot for this render and setReadings
    // schedules an update.
    // Record<number, LiveReading[]> describes an object indexed by equipment ID.
    // It starts empty, so some keys will be missing.
    const [readings, setReadings] = useState<Record<number, LiveReading[]>>({})

    // The explicit Alert[] type describes the elements that will enter this initially empty
    // array.
    // This live buffer is separate from the history fetched by the Alerts and Overview pages.
    const [alerts, setAlerts] = useState<Alert[]>([])

    // TypeScript infers boolean from false.
    // Layout uses this state for its connection indicator.
    const [connected, setConnected] = useState(false)

    // ------------------------------------------------------------
    // STEP 2: Configure the connection after React mounts the layout.
    // ------------------------------------------------------------

    // React runs this setup after mounting.
    // The empty dependency array at the end keeps ordinary state changes from creating new
    // connections.
    // The returned cleanup handles unmounting and development checks.
    useEffect(() => {

        // The server and browser must agree on the hub URL.
        // Automatic reconnection applies after a successful connection drops.
        const connection = new HubConnectionBuilder()
            .withUrl('/hubs/telemetry')   // Matches app.MapHub in Program.cs.
            .withAutomaticReconnect()     // Retry after a previously open connection drops.
            .build()                      // Create the connection without opening it yet.

        // ------------------------------------------------------------
        // STEP 3: Receive one batch from the C# reading endpoint.
        // ------------------------------------------------------------

        // Register the handler before starting.
        // C# broadcasts a list of LiveReadingDto objects after saving a batch.
        // The event name must match SendAsync exactly.
        connection.on('readings', (batch: LiveReading[]) => {

            // Pass an updater function so each queued batch works from the latest pending state.
            // This avoids discarding an earlier batch that arrived before React rendered.
            setReadings(previous => {

                // Object spread copies the outer dictionary.
                // Arrays for unchanged machines are still shared, so replace a changed array instead of
                // calling push on the previous one.
                const next = { ...previous }  // A new outer object for this update.

                // r represents one LiveReading from the current SignalR batch.
                // r.equipmentId is Equipment.id. r.runId is a session GUID.
                // Two runs on machine 2 both contribute to next[2].
                for (const r of batch) {

                    // Example using only vibration values: machine 2 already has [1.2, 1.3].
                    // The incoming sample has vibration 3.9. The new array ends with [1.2, 1.3, 3.9].
                    // Use next here so a second reading in this batch sees the first one.
                    next[r.equipmentId] = [
                        ...(next[r.equipmentId] ?? []),   // ?? [] handles the first sample. Spread copies older readings.
                        r                                 // Append the incoming LiveReading object.
                    ].slice(-MAX_POINTS)                  // Keep the last 300 samples of this machine.
                }

                // Return the new dictionary reference once for the whole batch.
                // React can now render Layout and pass the updated readings through Outlet.
                return next
            })
        })

        // ------------------------------------------------------------
        // STEP 4: Show critical notifications and retain recent alerts.
        // ------------------------------------------------------------

        // AlertPublisher sends fresh alerts in ascending ID order.
        // A critical alert triggers a notification even when the current page is not the alert
        // history.
        connection.on('alerts', (fresh: Alert[]) => {

            for (const alert of fresh) {
                if (alert.severity === 'Critical') {
                    // The template string inserts metric and machine ID.
                    // The toast ID is Alert.id so another notification for that alert can update the same toast.
                    toast.error(`Critical ${alert.metric} on machine ${alert.equipmentId}`, {
                        id: alert.id,                 // Use Alert.id to identify the notification.
                    })
                }
            }

            // reverse mutates its receiver, so copy fresh first.
            // Put the highest incoming IDs first, append the previous list and keep 50.
            // For [8, 9] arriving after [7, 6], the result starts [9, 8, 7, 6].
            setAlerts(previous =>
                [...fresh].reverse().concat(previous).slice(0, 50)
            )
        })

        // ------------------------------------------------------------
        // STEP 5: Respond to connection changes and start listening.
        // ------------------------------------------------------------

        // These handlers change the indicator while reconnecting, after recovery and after closing.
        // Reconnecting alone does not replay readings missed during a gap.
        connection.onreconnecting(() => setConnected(false))

        connection.onreconnected(() => setConnected(true))

        connection.onclose(() => setConnected(false))

        // The promise resolves on successful startup. then marks the connection live. catch logs an
        // initial failure.
        // This code schedules no initial retry.
        connection
            .start()
            .then(() => setConnected(true))         // Startup succeeded. Update the header.
            .catch(error => console.error(error))   // Initial startup failed. Log the error.

        // ------------------------------------------------------------
        // STEP 6: Stop this connection when React releases the effect.
        // ------------------------------------------------------------

        // React invokes this cleanup when it releases the effect.
        // Stop this specific connection so an obsolete layout does not keep receiving batches.
        return () => {
            connection.stop()
        }

    }, [])

    // ------------------------------------------------------------
    // STEP 7: Expose the current state to Layout.
    // ------------------------------------------------------------

    // Object shorthand uses each local variable's name as a property name.
    // Layout consumes connected and Overview reads readings from the returned object.
    return { readings, alerts, connected }
}
